namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads changes and says how far a version would move (AG-8.11). It proposes; a person decides.
    /// </summary>
    public static class ReleaseVersionAdvisor
    {
        private static readonly Regex _Subject = new Regex(@"^(?<type>[A-Za-z]+)(?:\([^)]*\))?(?<bang>!)?:", RegexOptions.CultureInvariant);

        /// <summary>
        /// What kind of change a commit message describes: a breaking mark, then its conventional type, then its first word.
        /// </summary>
        /// <param name="subject">First line.</param>
        /// <param name="body">The rest.</param>
        /// <returns>Breaking, Feature, Fix or Other.</returns>
        public static ReleaseApprovalLineKindEnum KindOf(string subject, string? body)
        {
            ArgumentNullException.ThrowIfNull(subject);
            Match match = _Subject.Match(subject);
            if (match.Groups["bang"].Success || body != null && Regex.IsMatch(body, @"^BREAKING[ -]CHANGE\s*:", RegexOptions.Multiline | RegexOptions.CultureInvariant)) return ReleaseApprovalLineKindEnum.Breaking;
            string word = (match.Success ? match.Groups["type"].Value : subject.TrimStart().Split(' ', 2)[0]).ToLowerInvariant();
            switch (word)
            {
                case "feat": case "feature": case "add": case "adds": case "added": case "introduce": case "support":
                    return ReleaseApprovalLineKindEnum.Feature;
                case "fix": case "fixes": case "fixed": case "bugfix": case "hotfix": case "perf": case "correct": case "repair":
                    return ReleaseApprovalLineKindEnum.Fix;
                default:
                    return ReleaseApprovalLineKindEnum.Other;
            }
        }

        /// <summary>
        /// Propose a version with its alternatives.
        /// </summary>
        /// <param name="previousTag">Tag of the last release, or null.</param>
        /// <param name="current">Version of the last release, or null when nothing was released yet.</param>
        /// <param name="commit">Commit the release would be made from.</param>
        /// <param name="changes">Changes since the last release.</param>
        /// <param name="written">Version the files name, which a first release takes, or null when they name none.</param>
        /// <returns>The proposal.</returns>
        public static ReleaseProposal Propose(string? previousTag, ReleaseVersion? current, string commit, List<ReleaseChange> changes, ReleaseVersion? written = null)
        {
            ArgumentNullException.ThrowIfNull(changes);
            int breaking = changes.Count(c => c.Kind == ReleaseApprovalLineKindEnum.Breaking);
            int features = changes.Count(c => c.Kind == ReleaseApprovalLineKindEnum.Feature);
            int fixes = changes.Count(c => c.Kind == ReleaseApprovalLineKindEnum.Fix);
            ReleaseProposal proposal = new ReleaseProposal
            {
                CurrentVersion = current?.ToString(), PreviousTag = previousTag, CommitHash = commit, ChangeSetHash = HashOf(changes), TotalChanges = changes.Count,
                Changes = changes.Take(ReleaseApproval.MaxLines).ToList()
            };
            if (current == null)
            {
                proposal.Bump = VersionBumpEnum.Minor;
                proposal.Version = "0.1.0";
                proposal.Reason = "Nothing was released yet.";
                if (written != null)
                {
                    proposal.Version = written.ToString();
                    proposal.Reason = "Nothing was released yet, and the files say " + proposal.Version + ".";
                }

                proposal.Alternatives.Add(Alternative("0.1.0", VersionBumpEnum.Minor, "A first version that callers should expect to change."));
                proposal.Alternatives.Add(Alternative("1.0.0", VersionBumpEnum.Major, "A first version that keeps its promises to callers from now on."));
                return proposal;
            }

            // Below 1.0.0 a breaking change moves the minor number. The step to 1.0.0 is a person's.
            bool early = current.Major == 0;
            proposal.Bump = breaking > 0 ? early ? VersionBumpEnum.Minor : VersionBumpEnum.Major : features > 0 && !early ? VersionBumpEnum.Minor : VersionBumpEnum.Patch;
            proposal.Version = current.Next(proposal.Bump).ToString();
            proposal.Reason = breaking > 0 ? Count(breaking, "change breaks callers", "changes break callers") + (early ? ", and before 1.0.0 that moves the minor number." : ".")
                : features > 0 ? Count(features, "feature was added", "features were added") + " and nothing breaks callers." : fixes > 0 ? Count(fixes, "fix", "fixes") + " and no new feature." : "No feature and no breaking change was found in the commit messages.";
            proposal.Alternatives.Add(Alternative(current.Next(VersionBumpEnum.Patch).ToString(), VersionBumpEnum.Patch, "If callers notice nothing but fixes" + (fixes > 0 ? " (" + fixes + " found)." : ".")));
            proposal.Alternatives.Add(Alternative(current.Next(VersionBumpEnum.Minor).ToString(), VersionBumpEnum.Minor, "If something was added and nothing breaks callers" + (features > 0 ? " (" + Count(features, "feature", "features") + " found)." : ".")));
            proposal.Alternatives.Add(Alternative(current.Next(VersionBumpEnum.Major).ToString(), VersionBumpEnum.Major, "If something breaks callers" + (breaking > 0 ? " (" + breaking + " found)." : early ? ", or to promise callers stability from now on." : ".")));
            return proposal;
        }

        /// <summary>
        /// Hash of a set of changes. One more change gives another hash.
        /// </summary>
        /// <param name="changes">Changes.</param>
        /// <returns>The hash.</returns>
        public static string HashOf(IEnumerable<ReleaseChange> changes)
        {
            ArgumentNullException.ThrowIfNull(changes);
            return ReleaseArtifactDigests.Sha256(Encoding.UTF8.GetBytes(String.Join("\n", changes.Select(c => c.CommitHash))));
        }

        private static string Count(int number, string one, string many)
        {
            return number + " " + (number == 1 ? one : many);
        }

        private static ReleaseApprovalLine Alternative(string version, VersionBumpEnum bump, string reason)
        {
            return new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.Alternative, Label = version, Detail = reason, Reference = bump.ToString() };
        }
    }
}
