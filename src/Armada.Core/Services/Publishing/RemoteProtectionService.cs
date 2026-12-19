namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing.GitHub;

    /// <summary>
    /// Reads what GitHub protects on a vessel's repository (AG-8.19): the release branch, through branch protection and rulesets,
    /// and the release tags, through rulesets. Reads only. What it cannot read is Unknown, and Unknown is never ready to publish.
    /// </summary>
    public sealed class RemoteProtectionService : IRemoteProtectionReader
    {
        #region Private-Members

        private const int _MaxRulesets = 30;
        private static readonly string[] _MoveRules = new[] { "pull_request", "update", "merge_queue" };
        private static readonly string[] _Samples = new[] { "1", "1.2.3", "10.20.30-rc.1", "x" };
        private readonly GitHubApi _Api;
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="api">GitHub.</param>
        /// <param name="database">Database, for the release settings of vessels.</param>
        /// <exception cref="ArgumentNullException">api is null.</exception>
        public RemoteProtectionService(GitHubApi api, DatabaseDriver database)
        {
            _Api = api ?? throw new ArgumentNullException(nameof(api));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RemoteProtection> ReadAsync(Vessel vessel, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            RemoteProtection read = new RemoteProtection
            {
                VesselId = vessel.Id,
                Branch = String.IsNullOrWhiteSpace(vessel.DefaultBranch) ? "main" : vessel.DefaultBranch,
                TagPattern = PatternOf(await _Database.VesselReleaseSettings.ReadAsync(vessel.Id, token).ConfigureAwait(false)),
                Publisher = vessel.ReleasePublisher
            };
            try
            {
                GitHubRepositoryAddress address = _Api.AddressOf(vessel);
                read.Repository = address.FullName;
                await ReadBranchAsync(address, read, token).ConfigureAwait(false);
                await ReadTagsAsync(address, read, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException e)
            {
                // Not on GitHub, no token, or a host this Admiral may not call. The text never holds the token.
                read.Findings.Add("The remote's protection could not be read: " + e.Message);
            }

            read.ReadyToPublish = read.BranchState == RemoteProtectionStateEnum.Protected && read.TagState == RemoteProtectionStateEnum.Protected
                && (read.Publisher != ReleasePublisherEnum.WorkflowOnTag || read.TagCreationState == RemoteProtectionStateEnum.Protected);
            return read;
        }

        /// <summary>
        /// The release tags of a vessel as GitHub writes a pattern: the tag pattern of its release settings with * for the version.
        /// </summary>
        /// <param name="settings">Release settings, or null for the default.</param>
        /// <returns>The pattern, such as v*.</returns>
        public static string PatternOf(VesselReleaseSettings? settings)
        {
            return (settings ?? new VesselReleaseSettings()).TagPattern.Replace("{version}", "*", StringComparison.Ordinal);
        }

        #endregion

        #region Internal-Methods

        // Whether a name matches a GitHub pattern: * and ? stop at a slash, ** does not.
        internal static bool Matches(string name, string pattern)
        {
            string expression = Regex.Escape(pattern).Replace("\\*\\*/", "(?:.*/)?").Replace("\\*\\*", ".*").Replace("\\*", "[^/]*").Replace("\\?", "[^/]");
            return Regex.IsMatch(name, "^" + expression + "$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));
        }

        #endregion

        #region Private-Methods

        private async Task ReadBranchAsync(GitHubRepositoryAddress address, RemoteProtection read, CancellationToken token)
        {
            string name = Uri.EscapeDataString(read.Branch);
            GitHubReply<GitHubBranch> branch = await _Api.GetAsync<GitHubBranch>(address, "/branches/" + name, token).ConfigureAwait(false);
            if (branch.Value == null)
            {
                read.Findings.Add("Branch " + read.Branch + " could not be read: " + branch.Message);
                return;
            }

            GitHubReply<List<GitHubRule>> rules = await _Api.GetAsync<List<GitHubRule>>(address, "/rules/branches/" + name + "?per_page=100", token).ConfigureAwait(false);
            if (rules.Value != null && rules.Value.Any(r => _MoveRules.Contains(r.Type)))
            {
                read.BranchState = RemoteProtectionStateEnum.Protected;
                return;
            }

            if (branch.Value.Protected)
            {
                GitHubReply<GitHubBranchProtection> classic = await _Api.GetAsync<GitHubBranchProtection>(address, "/branches/" + name + "/protection", token).ConfigureAwait(false);
                if (classic.Value?.RequiredPullRequestReviews != null || classic.Value?.Restrictions != null)
                {
                    read.BranchState = RemoteProtectionStateEnum.Protected;
                    return;
                }

                if (classic.Value == null && !classic.NotFound)
                {
                    read.Findings.Add("Branch " + read.Branch + " is protected, and the token may not read how (GitHub: " + classic.Message + "). Give it read access to administration, or protect the branch with a ruleset.");
                    return;
                }
            }

            if (rules.Value == null)
            {
                read.Findings.Add("The rules of branch " + read.Branch + " could not be read: " + rules.Message);
                return;
            }

            read.BranchState = RemoteProtectionStateEnum.Unprotected;
            read.Findings.Add("Anyone with push access can move branch " + read.Branch + ". On GitHub, require a pull request for it or restrict who can push.");
        }

        private async Task ReadTagsAsync(GitHubRepositoryAddress address, RemoteProtection read, CancellationToken token)
        {
            GitHubReply<List<GitHubRuleset>> list = await _Api.GetAsync<List<GitHubRuleset>>(address, "/rulesets?targets=tag&includes_parents=true&per_page=100", token).ConfigureAwait(false);
            if (list.Value == null)
            {
                read.Findings.Add("The tag rulesets could not be read: " + list.Message);
                return;
            }

            HashSet<string> rules = new HashSet<string>(StringComparer.Ordinal);
            bool unread = false;
            List<GitHubRuleset> tags = list.Value.Where(r => r.Target == "tag" && r.Enforcement == "active").ToList();
            foreach (GitHubRuleset row in tags.Take(_MaxRulesets))
            {
                GitHubReply<GitHubRuleset> ruleset = await _Api.GetAsync<GitHubRuleset>(address, "/rulesets/" + row.Id + "?includes_parents=true", token).ConfigureAwait(false);
                if (ruleset.Value == null)
                {
                    unread = true;
                    read.Findings.Add("Tag ruleset " + row.Name + " could not be read: " + ruleset.Message);
                    continue;
                }

                if (!Covers(ruleset.Value, read)) continue;
                foreach (GitHubRule rule in ruleset.Value.Rules ?? new List<GitHubRule>()) rules.Add(rule.Type);
                if (ruleset.Value.BypassActors?.Count > 0) read.Findings.Add("Tag ruleset " + ruleset.Value.Name + " lets " + String.Join(", ", ruleset.Value.BypassActors.Select(a => (a.ActorType ?? "someone") + (a.ActorId.HasValue ? " " + a.ActorId : "")).Distinct().Take(10)) + " pass it.");
            }

            if (tags.Count > _MaxRulesets) unread = true;
            read.TagState = StateOf(rules.Contains("update") && rules.Contains("deletion"), unread);
            read.TagCreationState = StateOf(rules.Contains("creation"), unread);
            if (read.TagState == RemoteProtectionStateEnum.Unprotected)
                read.Findings.Add("Anyone with push access can move or delete a tag that matches " + read.TagPattern + ". On GitHub, add a tag ruleset for it with Restrict updates and Restrict deletions.");
            if (read.TagCreationState == RemoteProtectionStateEnum.Unprotected && read.Publisher == ReleasePublisherEnum.WorkflowOnTag)
                read.Findings.Add("Anyone with push access can push a new tag that matches " + read.TagPattern + ", and that tag publishes. Add Restrict creations to the tag ruleset.");
        }

        private static RemoteProtectionStateEnum StateOf(bool restricted, bool unread)
        {
            if (restricted) return RemoteProtectionStateEnum.Protected;
            return unread ? RemoteProtectionStateEnum.Unknown : RemoteProtectionStateEnum.Unprotected;
        }

        // A ruleset counts only when it reaches every tag of the pattern. One that leaves some out may leave a release out.
        private static bool Covers(GitHubRuleset ruleset, RemoteProtection read)
        {
            GitHubRefNames? names = ruleset.Conditions?.RefName;
            if (names == null) return false;
            bool all = _Samples.All(sample =>
            {
                string tag = "refs/tags/" + read.TagPattern.Replace("**", sample).Replace("*", sample).Replace("?", "1");
                return names.Include.Any(i => i == "~ALL" || Matches(tag, i));
            });
            if (!all) return false;
            if (names.Exclude.Count == 0) return true;
            read.Findings.Add("Tag ruleset " + ruleset.Name + " leaves some tags out (" + String.Join(", ", names.Exclude.Take(10)) + "), so it is not counted.");
            return false;
        }

        #endregion
    }
}
