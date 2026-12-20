namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The one owner of the question whether commits may leave: before Armada pushes or merges anything, it looks in every commit that
    /// would go for the values of the secrets that the runs of that work were given (AG-11.4). A value that a later commit removed
    /// counts. Each value is looked for where it is kept: by the Admiral, or by the Harbor that holds it. What cannot be looked
    /// through is held too. Thread safe.
    /// </summary>
    public sealed class CommitSecretCheck
    {
        #region Internal-Members

        /// <summary>
        /// Most seconds one look may take on each computer.
        /// </summary>
        internal int Seconds { get; set; } = 120;

        /// <summary>
        /// Most characters of changes that are read.
        /// </summary>
        internal long MaxCharacters { get; set; } = CommitSecretSearch.DefaultMaxCharacters;

        #endregion

        #region Private-Members

        private const string _Header = "[CommitSecretCheck] ";
        private const int _ReplyGraceMs = 15000;

        // The Admiral reads what only it can look for over the link as one text.
        private const long _MaxOverLink = 32L * 1024 * 1024;
        private const int _MaxParents = 20;
        private const int _MaxVesselHolds = 1000;

        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly HarborConnectionManager? _Harbors;
        private readonly CommitSecretSearch _Search;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="provider">Reads the values the Admiral can read, or null when it can read none.</param>
        /// <param name="harbors">The Harbors, or null.</param>
        /// <exception cref="ArgumentNullException">database or logging is null.</exception>
        public CommitSecretCheck(DatabaseDriver database, LoggingModule logging, ISecretProvider? provider, HarborConnectionManager? harbors)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Harbors = harbors;
            _Search = new CommitSecretSearch(provider);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Look through the commits that a push or merge into a branch would carry. A hold is recorded as an event.
        /// </summary>
        /// <param name="work">The work they belong to.</param>
        /// <param name="git">Git of the computer the repository is on.</param>
        /// <param name="harborId">The Harbor the repository is on, or null for the Admiral.</param>
        /// <param name="repository">The repository or a worktree of it.</param>
        /// <param name="head">The newest commit that would go.</param>
        /// <param name="targetBranch">The branch it would go to, or whose history is public already.</param>
        /// <param name="alsoThere">Further commits that are at the target already.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when they may go.</returns>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        /// <exception cref="InvalidOperationException">The commits cannot be read, so they may not go either.</exception>
        public async Task<CommitSecretHold?> FindAsync(CommitSecretWork work, IRemoteGitOperations git, string? harborId, string repository, string head, string targetBranch, IEnumerable<string?>? alsoThere = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(work);
            ArgumentNullException.ThrowIfNull(git);
            if (String.IsNullOrEmpty(repository)) throw new ArgumentNullException(nameof(repository));
            if (String.IsNullOrEmpty(head)) throw new ArgumentNullException(nameof(head));
            if (String.IsNullOrEmpty(targetBranch)) throw new ArgumentNullException(nameof(targetBranch));
            List<SecretUse> uses = await UsesAsync(work, token).ConfigureAwait(false);
            List<CommitSecretFinding> known = await KnownAsync(work, token).ConfigureAwait(false);
            if (uses.Count == 0 && known.Count == 0) return null;
            string tip = await git.ResolveBranchTipAsync(repository, head, token).ConfigureAwait(false) ?? throw new InvalidOperationException("Commit " + head + " is not in " + repository + ".");
            string? there = await git.ResolveBranchTipAsync(repository, "refs/remotes/origin/" + targetBranch, token).ConfigureAwait(false) ?? await git.ResolveBranchTipAsync(repository, "refs/heads/" + targetBranch, token).ConfigureAwait(false);
            return await LookAsync(work, uses, known, harborId, repository, tip, (alsoThere ?? Array.Empty<string?>()).Append(there), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Look through the commits between full hashes.
        /// </summary>
        /// <param name="work">The work they belong to.</param>
        /// <param name="harborId">The Harbor the repository is on, or null for the Admiral.</param>
        /// <param name="repository">The repository or a worktree of it.</param>
        /// <param name="head">The newest commit that would go.</param>
        /// <param name="there">Commits that are at the target already, with everything below them.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when they may go.</returns>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        /// <exception cref="InvalidOperationException">The commits cannot be read, so they may not go either.</exception>
        public async Task<CommitSecretHold?> FindAsync(CommitSecretWork work, string? harborId, string repository, string head, IEnumerable<string?> there, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(work);
            if (String.IsNullOrEmpty(repository)) throw new ArgumentNullException(nameof(repository));
            if (String.IsNullOrEmpty(head)) throw new ArgumentNullException(nameof(head));
            ArgumentNullException.ThrowIfNull(there);
            List<SecretUse> uses = await UsesAsync(work, token).ConfigureAwait(false);
            List<CommitSecretFinding> known = await KnownAsync(work, token).ConfigureAwait(false);
            if (uses.Count == 0 && known.Count == 0) return null;
            return await LookAsync(work, uses, known, harborId, repository, head, there, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The hold that a stored reason came from, so that a person reads it in their own language.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="work">The work that waits.</param>
        /// <param name="reason">The stored reason.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hold, or null when the work waits for another reason.</returns>
        /// <exception cref="ArgumentNullException">database or work is null.</exception>
        public static async Task<CommitSecretHold?> FindHoldAsync(DatabaseDriver database, CommitSecretWork work, string? reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(work);
            if (String.IsNullOrEmpty(reason)) return null;
            return (await ReadHoldsAsync(database, work, token).ConfigureAwait(false)).FirstOrDefault(h => reason.EndsWith(h.ToMessage().Text, StringComparison.Ordinal));
        }

        #endregion

        #region Private-Methods

        private async Task<CommitSecretHold?> LookAsync(CommitSecretWork work, List<SecretUse> uses, List<CommitSecretFinding> known, string? harborId, string repository, string head, IEnumerable<string?> there, CancellationToken token)
        {
            CommitSecretRange range = new CommitSecretRange { Repository = repository, Head = head, Seconds = Seconds, MaxCharacters = MaxCharacters };
            range.There = there.Where(c => !String.IsNullOrEmpty(c)).Select(c => c!).Distinct(StringComparer.Ordinal).ToList();
            range.Known = known;

            Dictionary<string, Secret?> secrets = new Dictionary<string, Secret?>(StringComparer.Ordinal);
            foreach (SecretUse use in uses) secrets[use.SecretId] = await _Database.VaultSecrets.ReadAsync(work.TenantId, use.SecretId, token).ConfigureAwait(false);
            CommitSecretSearchResult result = harborId == null ? await OnAdmiralAsync(work, range, secrets, token).ConfigureAwait(false) : await OnHarborAsync(work, harborId, range, secrets, token).ConfigureAwait(false);
            string? secretId = result.Finding?.SecretId ?? result.Unreadable;
            if (secretId == null && !result.Stopped) return null;
            CommitSecretHold hold = new CommitSecretHold { SecretId = secretId, Commit = result.Finding?.Commit, File = result.Finding?.File };
            if (secretId != null)
                hold.SecretName = secrets.GetValueOrDefault(secretId)?.Name ?? uses.FirstOrDefault(u => u.SecretId == secretId)?.SecretName
                    ?? (await _Database.VaultSecrets.ReadAsync(work.TenantId, secretId, token).ConfigureAwait(false))?.Name ?? secretId;
            await RecordAsync(work, hold, token).ConfigureAwait(false);
            return hold;
        }

        private async Task<CommitSecretSearchResult> OnAdmiralAsync(CommitSecretWork work, CommitSecretRange range, Dictionary<string, Secret?> secrets, CancellationToken token)
        {
            CommitSecretSearchResult result = await _Search.RunAsync(work.TenantId, range, secrets.Select(s => Refer(s.Key, s.Value)).ToList(), token).ConfigureAwait(false);
            if (result.Finding != null || result.Stopped || result.Unreadable != null) return result;
            result.Unreadable = NotCovered(secrets, result.Covered);
            if (result.Unreadable != null) return result;
            // A Harbor can hold a value while it works in a repository on the Admiral's disk.
            foreach (IGrouping<string, Secret> held in secrets.Values.Where(s => s?.HarborId != null && !result.Covered.Contains(s.Id)).Select(s => s!).GroupBy(s => s.HarborId!, StringComparer.Ordinal))
            {
                CommitSecretSearchResult there = await AskAsync(work, held.Key, range, held.Select(s => s.ToReference()).ToList(), token).ConfigureAwait(false);
                if (there.Finding != null || there.Stopped || there.Unreadable != null) return there;
                string? left = held.Select(s => s.Id).FirstOrDefault(id => !there.Covered.Contains(id));
                if (left != null) return new CommitSecretSearchResult { Unreadable = left };
            }

            return result;
        }

        private async Task<CommitSecretSearchResult> OnHarborAsync(CommitSecretWork work, string harborId, CommitSecretRange range, Dictionary<string, Secret?> secrets, CancellationToken token)
        {
            CommitSecretSearchResult result = await AskAsync(work, harborId, range, secrets.Select(s => Refer(s.Key, s.Value)).ToList(), token).ConfigureAwait(false);
            if (result.Finding != null || result.Stopped || result.Unreadable != null) return result;
            List<KeyValuePair<string, Secret?>> left = secrets.Where(s => !result.Covered.Contains(s.Key)).ToList();
            string? elsewhere = left.FirstOrDefault(s => s.Value?.HarborId != null).Key;
            if (elsewhere != null) return new CommitSecretSearchResult { Unreadable = elsewhere };

            // What the Admiral keeps is not sent to the Harbor to look for it. The changes come here instead, as they do for a diff.
            CommitSecretSearchResult own = new CommitSecretSearchResult();
            Dictionary<string, CommitSecretPieces> values = await _Search.ReadAsync(work.TenantId, left.Select(s => Refer(s.Key, s.Value)).ToList(), own, token).ConfigureAwait(false);
            own.Unreadable ??= NotCovered(left, own.Covered);
            if (own.Unreadable != null || values.Count == 0) return own;
            if (result.Characters > _MaxOverLink) return new CommitSecretSearchResult { Stopped = true };
            HostCommandResult changes = await new RemoteHostCommandExecutor(_Harbors!, harborId).RunAsync(new HostCommandRequest
            {
                Executable = "git", WorkingDirectory = range.Repository, Arguments = CommitSecretScanner.GitArguments(range.Head, range.There), TimeoutMs = range.Seconds * 1000
            }, token).ConfigureAwait(false);
            if (changes.TimedOut || changes.StandardOutput.Length > _MaxOverLink) return new CommitSecretSearchResult { Stopped = true };
            if (!changes.Success) throw new InvalidOperationException("The commits on Harbor " + harborId + " could not be read: " + changes.StandardError.Trim());
            CommitSecretScanner scanner = new CommitSecretScanner(values, CommitSecretSearch.KnownOf(range));
            scanner.Append(changes.StandardOutput);
            scanner.Complete();
            return new CommitSecretSearchResult { Finding = scanner.Found, Characters = scanner.Characters };
        }

        private async Task<CommitSecretSearchResult> AskAsync(CommitSecretWork work, string harborId, CommitSecretRange range, List<SecretReference> secrets, CancellationToken token)
        {
            string problem;
            try
            {
                if (_Harbors == null) throw new InvalidOperationException("Harbor " + harborId + " is not connected.");
                HarborCommitCheckResult? answer = await _Harbors.SendCommitCheckAsync(harborId, new HarborCommitCheckRequest { TenantId = work.TenantId, Range = range, Secrets = secrets }, range.Seconds * 1000 + _ReplyGraceMs, token).ConfigureAwait(false);
                if (answer == null) return new CommitSecretSearchResult { Stopped = true };
                if (answer.Result != null) return answer.Result;
                problem = answer.Error ?? "Harbor " + harborId + " gave no answer.";
            }
            catch (InvalidOperationException ex)
            {
                problem = ex.Message;
            }

            _Logging.Warn(_Header + "the commits of " + work.EntityId + " could not be looked through: " + problem);
            return new CommitSecretSearchResult { Unreadable = secrets.Count > 0 ? secrets[0].SecretId : range.Known.Select(k => k.SecretId).FirstOrDefault() ?? "" };
        }

        // A value that no Harbor holds is the Admiral's to look for.
        private static string? NotCovered(IEnumerable<KeyValuePair<string, Secret?>> secrets, List<string> covered)
        {
            return secrets.Where(s => s.Value?.HarborId == null && !covered.Contains(s.Key)).Select(s => s.Key).FirstOrDefault();
        }

        private static SecretReference Refer(string secretId, Secret? secret)
        {
            // A secret that was deleted is looked for only as long as its value is still remembered.
            return secret?.ToReference() ?? new SecretReference { SecretId = secretId };
        }

        private async Task<List<SecretUse>> UsesAsync(CommitSecretWork work, CancellationToken token)
        {
            if (work.Mission == null) return work.VesselId == null ? new List<SecretUse>() : await _Database.SecretUses.ListOfWorkAsync(work.TenantId, work.VesselId, Array.Empty<string>(), Array.Empty<string>(), token).ConfigureAwait(false);
            HashSet<string> missions = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> lineages = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(work.Mission.VoyageId))
                foreach (Mission mission in await _Database.Missions.EnumerateByVoyageAsync(work.Mission.VoyageId, token).ConfigureAwait(false)) missions.Add(mission.Id);
            // Its branch can stand on work of another request.
            Queue<Mission> open = new Queue<Mission>(new[] { work.Mission });
            for (int i = 0; i < _MaxParents && open.TryDequeue(out Mission? mission); i++)
            {
                missions.Add(mission.Id);
                if (!String.IsNullOrEmpty(mission.LineageId)) lineages.Add(mission.LineageId);
                foreach (string? before in new[] { mission.ParentMissionId, mission.DependsOnMissionId })
                    if (!String.IsNullOrEmpty(before) && await _Database.Missions.ReadAsync(before, token).ConfigureAwait(false) is Mission parent && parent.TenantId == mission.TenantId) open.Enqueue(parent);
            }

            return await _Database.SecretUses.ListOfWorkAsync(work.TenantId, null, missions, lineages, token).ConfigureAwait(false);
        }

        // The commits found before that stay refused: those of this work, and those that any route of its vessel found (O-32), so
        // that another route of the same vessel cannot push a commit after the value itself is no longer known.
        private async Task<List<CommitSecretFinding>> KnownAsync(CommitSecretWork work, CancellationToken token)
        {
            List<CommitSecretHold> holds = await ReadHoldsAsync(_Database, work, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(work.VesselId))
            {
                EnumerationQuery query = new EnumerationQuery { EventType = CommitSecretHold.EventType, VesselId = work.VesselId, MaxResults = _MaxVesselHolds, Order = EnumerationOrderEnum.CreatedDescending };
                EnumerationResult<ArmadaEvent> events = await _Database.Events.EnumerateAsync(work.TenantId, query, token).ConfigureAwait(false);
                holds.AddRange(events.Objects.Where(e => e.Payload != null).Select(e => JsonSerializer.Deserialize<CommitSecretHold>(e.Payload!)!));
            }

            return holds.Where(h => h.Commit != null && h.SecretId != null).GroupBy(h => h.Commit!, StringComparer.Ordinal)
                .Select(g => new CommitSecretFinding { SecretId = g.First().SecretId!, Commit = g.Key, File = g.First().File }).ToList();
        }

        // Newest first.
        private static async Task<List<CommitSecretHold>> ReadHoldsAsync(DatabaseDriver database, CommitSecretWork work, CancellationToken token)
        {
            EnumerationQuery query = new EnumerationQuery { EventType = CommitSecretHold.EventType, MissionId = work.Mission?.Id, VesselId = work.VesselId, MaxResults = 100, Order = EnumerationOrderEnum.CreatedDescending };
            EnumerationResult<ArmadaEvent> events = await database.Events.EnumerateAsync(work.TenantId, query, token).ConfigureAwait(false);
            return events.Objects.Where(e => e.Payload != null && (work.Mission != null || e.EntityId == work.EntityId)).Select(e => JsonSerializer.Deserialize<CommitSecretHold>(e.Payload!)!).ToList();
        }

        private async Task RecordAsync(CommitSecretWork work, CommitSecretHold hold, CancellationToken token)
        {
            string message = hold.ToMessage().Text;
            _Logging.Warn(_Header + work.EntityType + " " + work.EntityId + ": " + message);
            await _Database.Events.CreateAsync(new ArmadaEvent(CommitSecretHold.EventType, message)
            {
                TenantId = work.TenantId, UserId = work.UserId, EntityType = work.EntityType, EntityId = work.EntityId, MissionId = work.Mission?.Id, VoyageId = work.Mission?.VoyageId, VesselId = work.VesselId,
                LineageId = work.Mission?.LineageId, Payload = JsonSerializer.Serialize(hold)
            }, token).ConfigureAwait(false);
        }

        #endregion
    }
}
