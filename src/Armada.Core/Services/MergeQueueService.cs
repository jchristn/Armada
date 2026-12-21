namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Merge queue that processes vessel+target-branch groups in parallel, while
    /// entries within each group are processed sequentially one at a time.  Each
    /// successful merge is landed immediately so the next entry in the same group
    /// merges against the up-to-date target branch, eliminating the cascade
    /// failures that occur with batch-style processing.
    /// </summary>
    public class MergeQueueService : IMergeQueueService
    {
        #region Public-Members

        /// <summary>
        /// Event recorded when an entry is requeued because its push was not a fast-forward (RS-9.1).
        /// </summary>
        public const string RequeuedEventType = "merge_queue.requeued";

        /// <summary>
        /// Repository fetches the queue has run since it started (diagnostics; a group fetches once per repository per
        /// pass, RS-9.3).
        /// </summary>
        public long FetchCount => Interlocked.Read(ref _Fetches);

        /// <summary>
        /// Where docks live. An entry whose mission ran in a Harbor dock is processed on that Harbor, in the repository
        /// that holds its branch. Without it every entry is processed in the Admiral's own clone of the vessel.
        /// </summary>
        public DockHostResolver? DockHosts { get; set; } = null;

        /// <summary>
        /// Finds the branches of releases that a Harbor built, or null when there is no release pipeline.
        /// </summary>
        public Armada.Core.Services.Releases.IReleaseBranchHosts? ReleaseBranches { get; set; } = null;

        /// <summary>
        /// Looks in commits for the values of secrets before they are pushed or merged (AG-11.4). Without the Admiral's providers it
        /// holds every push of work that was given a secret.
        /// </summary>
        public Armada.Core.Services.Secrets.CommitSecretCheck CommitSecrets { get; set; }

        /// <summary>Optional executor for local final checks; git still runs on the entry's owning host.</summary>
        public IHostCommandExecutor? LocalVerificationCommands { get; set; }

        /// <summary>
        /// Raised after the queue moves a linked mission to Complete (the entry landed) or LandingFailed (it could not),
        /// once the mission row and its mission.completed / mission.landing_failed event are stored. The Admiral uses it
        /// for the same WebSocket broadcasts the landing handler sends. Exceptions it throws are logged and ignored.
        /// </summary>
        public Func<Mission, Task>? OnMissionReconciled { get; set; } = null;

        /// <summary>
        /// Called when an entry's merge conflicts, before its mission is moved to LandingFailed (R17-5.13). Returning true
        /// means the mission service sent the mission's plan slice back for a rework round: the entry is still Failed, but
        /// the mission stays WorkProduced (handed off to the rework) and the voyage keeps running. Null, false or an
        /// exception keeps the 1.6.0 behavior.
        /// </summary>
        public Func<Mission, LandingConflictRework, CancellationToken, Task<bool>>? OnLandingConflict { get; set; } = null;

        /// <summary>
        /// Black box capture for missions the queue moves to LandingFailed, or null.
        /// </summary>
        public IBlackBoxCapture? BlackBox { get; set; } = null;

        #endregion

        /// <summary>
        /// Mission status transitions (RS-3.5); the server replaces this with the instance shared across services.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        #region Internal-Members

        /// <summary>Batch landing (R17-3.2).</summary>
        internal MergeQueueBatchLander Batches { get; }

        /// <summary>The queue's git commands and integration worktrees (R17-3.2).</summary>
        internal MergeQueueGitRunner GitRunner { get; }

        /// <summary>Landed branch cleanup (R17-3.2).</summary>
        internal MergeQueueBranchCleanup BranchCleanup { get; }

        /// <summary>Entry host resolution (R17-3.2).</summary>
        internal MergeQueueHostResolver Hosts { get; }

        /// <summary>Remotes that git cannot reach.</summary>
        internal RemoteOutages Outages { get; }

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal ConcurrentDictionary<string, byte> ActiveIntegrationBranches => _ActiveIntegrationBranches;

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal DatabaseDriver Database => _Database;

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal IGitService Git => _Git;

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal static string IntegrationBranchPrefix => _IntegrationBranchPrefix;

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal LoggingModule Logging => _Logging;

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal static TimeSpan OperationTimeout => _OperationTimeout;

        /// <summary>Shared with the MergeQueueService collaborators (R17-3.2).</summary>
        internal ArmadaSettings Settings => _Settings;

        /// <summary>
        /// The hosted-mode policy (2.0.0): surfaces that accept a submitted entry drop a caller-supplied test command
        /// through it (<see cref="HostedModePolicy.ScrubMergeEntry"/>).
        /// </summary>
        public HostedModePolicy Policy { get; }

        #endregion

        #region Private-Members

        private string _Header = "[MergeQueue] ";
        private LoggingModule _Logging;
        private DatabaseDriver _Database;
        private readonly IFreezeGate _FreezeGate;
        private ArmadaSettings _Settings;
        private IGitService _Git;

        private bool _Processing = false;
        private long _Fetches = 0;

        /// <summary>
        /// Hard ceiling on any single merge-queue git or test subprocess. A hung operation is
        /// killed and surfaced as a failure rather than wedging the queue (and its _Processing
        /// guard) indefinitely.
        /// </summary>
        private static readonly TimeSpan _OperationTimeout = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Identity of this Admiral instance for the cross-instance merge-queue processing lease.
        /// </summary>
        private readonly string _InstanceId = "mq-" + Guid.NewGuid().ToString("N");

        /// <summary>
        /// Name of the durable lease that serializes queue processing across instances.
        /// </summary>
        private const string _ProcessLeaseName = "merge-queue:process";
        private readonly object _ProcessLock = new object();

        /// <summary>
        /// Prefix of the temporary integration branches (armada/merge-queue/mq_{entryId}_{yyyyMMddHHmmss}).
        /// </summary>
        private const string _IntegrationBranchPrefix = "armada/merge-queue/";

        /// <summary>
        /// Integration branches this instance is using right now; never pruned as leftovers.
        /// </summary>
        private readonly ConcurrentDictionary<string, byte> _ActiveIntegrationBranches = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="git">Git service.</param>
        public MergeQueueService(LoggingModule logging, DatabaseDriver database, ArmadaSettings settings, IGitService git)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            CommitSecrets = new Secrets.CommitSecretCheck(_Database, logging, null, null);
            _FreezeGate = new FreezeGate(_Database);
            Transitions = new MissionTransitions(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Git = git ?? throw new ArgumentNullException(nameof(git));
            Policy = new HostedModePolicy(_Settings);
            Batches = new MergeQueueBatchLander(this);
            GitRunner = new MergeQueueGitRunner(this);
            BranchCleanup = new MergeQueueBranchCleanup(this);
            Hosts = new MergeQueueHostResolver(this);
            Outages = new RemoteOutages(_Database, _Logging);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<MergeEntry> EnqueueAsync(MergeEntry entry, CancellationToken token = default)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            entry.Status = MergeStatusEnum.Queued;
            entry.CreatedUtc = DateTime.UtcNow;
            entry.LastUpdateUtc = DateTime.UtcNow;
            await _Database.MergeEntries.CreateAsync(entry, token).ConfigureAwait(false);

            _Logging.Info(_Header + "enqueued " + entry.Id + " branch " + entry.BranchName + " -> " + entry.TargetBranch);
            return entry;
        }

        /// <inheritdoc />
        public Task ProcessQueueAsync(CancellationToken token = default)
        {
            return ProcessQueueAsync(null, token);
        }

        /// <inheritdoc />
        public async Task ProcessQueueAsync(string? tenantId, CancellationToken token = default)
        {
            // The Admiral's own loop names no tenant and processes everybody's entries. A person or an employee that asks for a
            // pass gets one over its own tenant.
            lock (_ProcessLock)
            {
                if (_Processing) return;
                _Processing = true;
            }

            bool leaseAcquired = false;
            try
            {
                // A mission whose entry already Landed but which is still WorkProduced (an Admiral that stopped between
                // the two writes, RS-2.3) is completed by the landing reconciler's sweep (RS-9.2), which calls
                // CompleteMissionsOfLandedEntriesAsync with the missions it scanned.

                // Cross-instance guard: only one Admiral processes the queue at a time. The lease
                // TTL guarantees a crashed holder does not block the queue forever, and takeover is
                // automatic once it expires.
                leaseAcquired = await _Database.CoordinationLeases
                    .TryAcquireAsync(_ProcessLeaseName, _InstanceId, LeaseDuration, null, token)
                    .ConfigureAwait(false);
                if (!leaseAcquired)
                {
                    _Logging.Debug(_Header + "merge queue already being processed by another instance -- skipping");
                    return;
                }

                // Recover work left in Testing only after the processing lease expires. A null
                // start time has no evidence of a live processor and is safe to resume. A newer
                // status write keeps the entry.
                DateTime staleBeforeUtc = DateTime.UtcNow - LeaseDuration;
                List<MergeEntry> testing = await _Database.MergeEntries.EnumerateByStatusAsync(MergeStatusEnum.Testing, token).ConfigureAwait(false);
                foreach (MergeEntry entry in testing.Where(e => tenantId == null || e.TenantId == tenantId))
                {
                    if (!entry.TestStartedUtc.HasValue || entry.TestStartedUtc.Value <= staleBeforeUtc)
                    {
                        DateTime version = entry.LastUpdateUtc;
                        entry.Status = MergeStatusEnum.Queued;
                        entry.TestStartedUtc = null;
                        entry.TestExitCode = null;
                        if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, version, token).ConfigureAwait(false)) continue;
                    }
                }

                // Get all queued entries ordered by priority then created_utc
                List<MergeEntry> queued = await _Database.MergeEntries.EnumerateByStatusAsync(MergeStatusEnum.Queued, token).ConfigureAwait(false);

                if (tenantId != null) queued = queued.Where(e => e.TenantId == tenantId).ToList();
                if (queued.Count == 0) return;

                // Group by vessel + target branch (independent repos can process independently)
                IEnumerable<IGrouping<string, MergeEntry>> groups = queued.GroupBy(
                    e => (e.VesselId ?? "default") + ":" + e.TargetBranch);

                List<Task> groupTasks = new List<Task>();
                MergeQueuePass pass = new MergeQueuePass(DateTime.UtcNow);

                foreach (IGrouping<string, MergeEntry> group in groups)
                {
                    // Order by priority (lower = higher priority) then by creation time ascending
                    List<MergeEntry> entries = group
                        .OrderBy(e => e.Priority)
                        .ThenBy(e => e.CreatedUtc)
                        .ToList();

                    groupTasks.Add(ProcessGroupSafeAsync(entries, pass, token));
                }

                await Task.WhenAll(groupTasks).ConfigureAwait(false);
            }
            finally
            {
                if (leaseAcquired)
                {
                    try
                    {
                        await _Database.CoordinationLeases.ReleaseAsync(_ProcessLeaseName, _InstanceId, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error releasing merge-queue processing lease: " + ex.ToString());
                    }
                }
                lock (_ProcessLock) { _Processing = false; }
            }
        }

        /// <inheritdoc />
        public async Task CancelAsync(string entryId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(entryId)) throw new ArgumentNullException(nameof(entryId));

            MergeEntry? entry = !String.IsNullOrEmpty(tenantId)
                ? await _Database.MergeEntries.ReadAsync(tenantId, entryId, token).ConfigureAwait(false)
                : await _Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
            if (entry != null)
            {
                if (entry.Status == MergeStatusEnum.Landed ||
                    entry.Status == MergeStatusEnum.Failed ||
                    entry.Status == MergeStatusEnum.Cancelled)
                {
                    _Logging.Info(_Header + "keeping terminal status " + entry.Status + " for " + entryId);
                    return;
                }

                DateTime version = entry.LastUpdateUtc;
                entry.Status = MergeStatusEnum.Cancelled;
                entry.CompletedUtc = DateTime.UtcNow;
                // An entry that moved on meanwhile is read again: one that landed keeps its status.
                if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, version, token).ConfigureAwait(false))
                {
                    await CancelAsync(entryId, tenantId, token).ConfigureAwait(false);
                    return;
                }
                _Logging.Info(_Header + "cancelled " + entryId);

                // A cancel is an answer: nothing enqueues the work again until a person retries its landing.
                Mission? mission = await ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
                if (mission != null) await new UnlandedWorkHold(_Database, _Logging).HoldAsync(Transitions, mission, MissionStatusEnum.WorkProduced, UnlandedWorkHold.MergeCancelled(entry), token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<List<MergeEntry>> ListAsync(string? tenantId = null, CancellationToken token = default)
        {
            List<MergeEntry> results = !String.IsNullOrEmpty(tenantId)
                ? await _Database.MergeEntries.EnumerateAsync(tenantId, token).ConfigureAwait(false)
                : await _Database.MergeEntries.EnumerateAsync(token).ConfigureAwait(false);
            return results;
        }

        /// <inheritdoc />
        public async Task<MergeEntry?> ProcessSingleAsync(string entryId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(entryId)) throw new ArgumentNullException(nameof(entryId));

            MergeEntry? entry = !String.IsNullOrEmpty(tenantId)
                ? await _Database.MergeEntries.ReadAsync(tenantId, entryId, token).ConfigureAwait(false)
                : await _Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
            if (entry == null) return null;
            if (entry.Status != MergeStatusEnum.Queued) return null;

            _Logging.Debug(_Header + "processing single entry " + entryId);
            MergeQueueHost? host = await Hosts.ResolveEntryHostAsync(entry, new MergeQueuePass(DateTime.UtcNow), token).ConfigureAwait(false);
            if (host != null) await ProcessResolvedEntryAsync(entry, host, new MergeQueueGroupState(), token).ConfigureAwait(false);

            // Re-read from DB to get updated state
            return !String.IsNullOrEmpty(tenantId)
                ? await _Database.MergeEntries.ReadAsync(tenantId, entryId, token).ConfigureAwait(false)
                : await _Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<MergeEntry?> GetAsync(string entryId, string? tenantId = null, CancellationToken token = default)
        {
            MergeEntry? entry = !String.IsNullOrEmpty(tenantId)
                ? await _Database.MergeEntries.ReadAsync(tenantId, entryId, token).ConfigureAwait(false)
                : await _Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
            return entry;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string entryId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(entryId)) throw new ArgumentNullException(nameof(entryId));

            MergeEntry? entry = !String.IsNullOrEmpty(tenantId)
                ? await _Database.MergeEntries.ReadAsync(tenantId, entryId, token).ConfigureAwait(false)
                : await _Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
            if (entry == null) return false;

            // Only allow deletion of terminal entries
            if (entry.Status != MergeStatusEnum.Cancelled &&
                entry.Status != MergeStatusEnum.Landed &&
                entry.Status != MergeStatusEnum.Failed)
            {
                _Logging.Warn(_Header + "cannot delete " + entryId + " in non-terminal status " + entry.Status);
                return false;
            }

            // Clean up the entry's branch only when its work is in the target branch. A Failed entry (and a Cancelled one
            // that never landed) keeps its branch locally and on the remote: in a Harbor's repository, which is often the
            // user's own checkout, it can be the only copy of the mission's work.
            await BranchCleanup.CleanupEntryBranchAsync(entry, token).ConfigureAwait(false);

            if (!String.IsNullOrEmpty(tenantId))
                await _Database.MergeEntries.DeleteAsync(tenantId, entryId, token).ConfigureAwait(false);
            else
                await _Database.MergeEntries.DeleteAsync(entryId, token).ConfigureAwait(false);

            _Logging.Info(_Header + "deleted " + entryId);
            return true;
        }

        /// <inheritdoc />
        public async Task<MergeQueuePurgeResult> DeleteMultipleAsync(List<string> entryIds, string? tenantId = null, CancellationToken token = default)
        {
            if (entryIds == null) throw new ArgumentNullException(nameof(entryIds));
            CollectionLimits.RequireRequestItems(entryIds, "EntryIds");

            MergeQueuePurgeResult result = new MergeQueuePurgeResult();

            foreach (string entryId in entryIds)
            {
                if (String.IsNullOrEmpty(entryId))
                {
                    result.Skipped.Add(new MergeQueuePurgeSkipped(entryId ?? "", "Empty entry ID"));
                    continue;
                }

                MergeEntry? entry = !String.IsNullOrEmpty(tenantId)
                    ? await _Database.MergeEntries.ReadAsync(tenantId, entryId, token).ConfigureAwait(false)
                    : await _Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
                if (entry == null)
                {
                    result.Skipped.Add(new MergeQueuePurgeSkipped(entryId, "Not found"));
                    continue;
                }

                bool deleted = await DeleteAsync(entryId, tenantId, token).ConfigureAwait(false);
                if (deleted)
                {
                    result.EntriesPurged++;
                }
                else
                {
                    result.Skipped.Add(new MergeQueuePurgeSkipped(entryId, "Not in terminal state (status: " + entry.Status + ")"));
                }
            }

            _Logging.Info(_Header + "batch purge: " + result.EntriesPurged + " purged, " + result.Skipped.Count + " skipped");
            return result;
        }

        /// <inheritdoc />
        public async Task<int> PurgeTerminalAsync(string? vesselId = null, MergeStatusEnum? status = null, string? tenantId = null, CancellationToken token = default)
        {
            List<MergeStatusEnum> terminalStatuses = new List<MergeStatusEnum>
            {
                MergeStatusEnum.Landed,
                MergeStatusEnum.Failed,
                MergeStatusEnum.Cancelled
            };

            if (status != null && !terminalStatuses.Contains(status.Value))
            {
                _Logging.Warn(_Header + "purge requested for non-terminal status " + status.Value);
                return 0;
            }

            List<MergeStatusEnum> statusesToPurge = status != null
                ? new List<MergeStatusEnum> { status.Value }
                : terminalStatuses;

            List<MergeEntry> candidates = new List<MergeEntry>();
            foreach (MergeStatusEnum s in statusesToPurge)
            {
                // PurgeTerminalAsync enumerates by status (no tenant-scoped overload for EnumerateByStatusAsync).
                // Use unscoped enumeration and filter by tenantId in-memory if needed.
                List<MergeEntry> entries = await _Database.MergeEntries.EnumerateByStatusAsync(s, token).ConfigureAwait(false);
                candidates.AddRange(entries);
            }

            if (!String.IsNullOrEmpty(vesselId))
            {
                candidates = candidates.Where(e => e.VesselId == vesselId).ToList();
            }

            int deleted = 0;
            foreach (MergeEntry entry in candidates)
            {
                bool result = await DeleteAsync(entry.Id, tenantId, token).ConfigureAwait(false);
                if (result) deleted++;
            }

            _Logging.Info(_Header + "purged " + deleted + " terminal entries");
            return deleted;
        }

        /// <summary>
        /// Why an entry should not be enqueued because its work has already landed: its mission records a landing commit, or its
        /// branch is already contained in the target branch in the repository that holds it. Null when it may be enqueued
        /// (including when the repository cannot be checked right now, for example while its Harbor is disconnected).
        /// </summary>
        /// <param name="entry">Entry about to be enqueued.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A message saying why the entry is refused, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when entry is null.</exception>
        public async Task<string?> GetAlreadyLandedReasonAsync(MergeEntry entry, CancellationToken token = default)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));

            // API-key/global-admin calls use the system tenant, which must not hide the referenced mission.
            string? tenantId = entry.TenantId == Constants.SystemTenantId ? null : entry.TenantId;
            Mission? mission = await ReadMissionAsync(entry.MissionId, tenantId, token).ConfigureAwait(false);
            if (mission != null && mission.Status == MissionStatusEnum.Complete && !String.IsNullOrWhiteSpace(mission.CommitHash))
            {
                return "Mission " + mission.Id + " (" + mission.Title + ") already landed: it records landing commit " + mission.CommitHash + ", so there is nothing to merge."
                    + " Dispatch a new mission for further changes.";
            }

            string? mismatch = mission?.Status == MissionStatusEnum.Complete
                ? "Mission " + mission.Id + " has a status mismatch: Complete without a recorded landing commit or confirmed target-branch containment. Verify landing and correct the mission state before retrying."
                : null;
            if (String.IsNullOrEmpty(entry.BranchName) || String.IsNullOrEmpty(entry.TargetBranch)) return mismatch;

            try
            {
                Dock? dock = await Hosts.FindBranchDockAsync(entry, mission, token).ConfigureAwait(false);
                if (Hosts.IsWaitingOnHarbor(dock)) return mismatch;
                MergeQueueHost? host = await Hosts.ResolveHostAsync(entry, dock, token).ConfigureAwait(false);
                if (host == null) return mismatch;
                bool? merged = await GitRunner.IsBranchMergedAsync(host, entry.BranchName, entry.TargetBranch, false, token).ConfigureAwait(false);
                if (merged == true)
                {
                    return "Branch " + entry.BranchName + " is already contained in " + entry.TargetBranch
                        + ", so there is nothing to merge.";
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not check whether " + entry.BranchName + " already landed: " + ex.Message);
            }

            return mismatch;
        }

        /// <summary>
        /// Why an entry that somebody asks for should not be enqueued because it would leave finished work of its branch behind:
        /// a later mission continued the branch, and the entry lands only the commit of the mission it names. Null when nothing
        /// finished is left out.
        /// </summary>
        /// <param name="entry">Entry about to be enqueued.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, which names the missions left out and the one that lands everything, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when entry is null.</exception>
        public async Task<string?> GetLeftOutWorkReasonAsync(MergeEntry entry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(entry);
            string? tenantId = entry.TenantId == Constants.SystemTenantId ? null : entry.TenantId;
            Mission? mission = await ReadMissionAsync(entry.MissionId, tenantId, token).ConfigureAwait(false);
            if (mission == null || String.IsNullOrEmpty(mission.VoyageId)) return null;
            List<Mission> voyage = await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
            // What a mission built on is in its own commit already.
            HashSet<string> included = new HashSet<string>(StringComparer.Ordinal);
            for (Mission? cursor = mission; cursor != null && included.Add(cursor.Id);)
            {
                string? before = cursor.DependsOnMissionId ?? cursor.ParentMissionId;
                cursor = voyage.FirstOrDefault(m => m.Id == before);
            }

            List<Mission> later = voyage.Where(m => !included.Contains(m.Id) && (m.Status == MissionStatusEnum.WorkProduced || m.Status == MissionStatusEnum.Complete) && !MissionModeContract.IsReadOnly(m.Mode)
                && String.Equals(m.BranchName, entry.BranchName, StringComparison.Ordinal)
                && !String.IsNullOrWhiteSpace(m.CommitHash) && !String.Equals(m.CommitHash, mission.CommitHash, StringComparison.OrdinalIgnoreCase)).OrderBy(m => m.CreatedUtc).ToList();
            if (later.Count == 0 || await GitRunner.LandingRefAsync(entry, token).ConfigureAwait(false) == entry.BranchName) return null;
            Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            foreach (Mission member in later.Where(m => m.Status == MissionStatusEnum.Complete).ToList())
                if (!await UnlandedBranch.HoldsAsync(_Database, _Settings, vessel, member, token).ConfigureAwait(false)) later.Remove(member);
            if (later.Count == 0) return null;
            return "branch " + entry.BranchName + " also holds finished work that mission " + mission.Id + " does not include: "
                + String.Join(", ", later.Select(m => m.Id + " (" + m.Title + ")")) + ". To land all of it, enqueue the branch with missionId "
                + later[later.Count - 1].Id + ". To land only mission " + mission.Id + ", cancel the others first.";
        }

        /// <summary>
        /// Complete each given mission that is still WorkProduced or LandingFailed although its latest merge entry
        /// Landed: an Admiral that stopped between marking the entry Landed and completing the mission (RS-2.3) leaves
        /// it that way. The completion is a compare-and-set any instance may apply, so it needs no queue lease. Called
        /// by the landing reconciler's sweep (RS-9.2) with the missions it scanned.
        /// </summary>
        /// <param name="missionIds">Missions to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of missions completed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when missionIds is null.</exception>
        public async Task<int> CompleteMissionsOfLandedEntriesAsync(IEnumerable<string> missionIds, CancellationToken token = default)
        {
            if (missionIds == null) throw new ArgumentNullException(nameof(missionIds));
            int completed = 0;
            foreach (string missionId in missionIds)
            {
                token.ThrowIfCancellationRequested();
                if (String.IsNullOrEmpty(missionId)) continue;
                EnumerationResult<MergeEntry> latest = await _Database.MergeEntries.EnumerateAsync(new EnumerationQuery
                {
                    MissionId = missionId,
                    MaxResults = 1,
                    Order = EnumerationOrderEnum.CreatedDescending
                }, token).ConfigureAwait(false);
                MergeEntry? entry = latest.Objects.FirstOrDefault();
                if (entry == null || entry.Status != MergeStatusEnum.Landed) continue;
                if (await ReconcileMissionStatusAsync(missionId, MissionStatusEnum.Complete, "Landed via merge queue entry " + entry.Id + " (completed after a restart)", token, entry.TenantId).ConfigureAwait(false))
                    completed++;
            }
            return completed;
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Wraps <see cref="ProcessGroupAsync"/> in a try-catch so that an
        /// unexpected exception in one group does not cancel other groups.
        /// </summary>
        private async Task ProcessGroupSafeAsync(List<MergeEntry> entries, MergeQueuePass pass, CancellationToken token)
        {
            try
            {
                await ProcessGroupAsync(entries, pass, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "group processing error: " + ex.ToString());
            }
        }

        /// <summary>
        /// Process a group of entries that share the same vessel and target branch.
        /// Entries are processed one at a time in priority/creation order.  Each
        /// successful merge is landed immediately so the next entry merges against
        /// the updated target.
        /// </summary>
        private async Task ProcessGroupAsync(List<MergeEntry> entries, MergeQueuePass pass, CancellationToken token)
        {
            if (entries.Count == 0) return;

            MergeEntry first = entries[0];
            _Logging.Debug(_Header + "processing " + entries.Count + " entries for " + first.TargetBranch + " on vessel " + (first.VesselId ?? "default"));

            // One fetch per repository for the whole group (RS-9.3); a refused non-fast-forward push marks it stale.
            MergeQueueGroupState state = new MergeQueueGroupState();
            int batchSize = _Settings.MergeQueueBatchSize;
            int index = 0;
            MergeEntry? heldEntry = null;
            MergeQueueHost? heldHost = null;

            // Each entry resolves its own host: a vessel's queue can hold entries from missions that ran on this machine
            // and on different Harbors.
            while (true)
            {
                MergeEntry entry;
                MergeQueueHost? host;
                if (heldEntry != null)
                {
                    entry = heldEntry;
                    host = heldHost;
                    heldEntry = null;
                    heldHost = null;
                }
                else
                {
                    if (index >= entries.Count) return;
                    entry = entries[index++];
                    if (!await RenewLeaseAsync(entry, token).ConfigureAwait(false)) return;
                    host = await Hosts.ResolveEntryHostAsync(entry, pass, token).ConfigureAwait(false);
                }

                if (host == null) continue;
                RemoteOutage? outage = await Outages.ReadAsync(host, token).ConfigureAwait(false);
                if (outage != null && (outage.NextTryUtc > DateTime.UtcNow || state.UnreachableReason(host) != null))
                {
                    await Hosts.WaitForHarborAsync(entry, RemoteOutages.Reason(outage), token).ConfigureAwait(false);
                    continue;
                }
                if (batchSize <= 1)
                {
                    await ProcessResolvedEntryAsync(entry, host, state, token).ConfigureAwait(false);
                    continue;
                }

                // Batched landing (RS-9.4): the next ready entries on the same host with the same test command join the
                // batch. An entry that cannot join is held and starts the next batch.
                List<MergeEntry> batch = new List<MergeEntry> { entry };
                while (batch.Count < batchSize && index < entries.Count)
                {
                    MergeEntry next = entries[index++];
                    if (!await RenewLeaseAsync(next, token).ConfigureAwait(false)) return;
                    MergeQueueHost? nextHost = await Hosts.ResolveEntryHostAsync(next, pass, token).ConfigureAwait(false);
                    if (nextHost == null) continue;
                    if (MergeQueueBatchLander.CanJoinBatch(entry, host, next, nextHost))
                    {
                        batch.Add(next);
                        continue;
                    }

                    heldEntry = next;
                    heldHost = nextHost;
                    break;
                }

                if (batch.Count == 1) await ProcessResolvedEntryAsync(entry, host, state, token).ConfigureAwait(false);
                else await Batches.ProcessBatchAsync(batch, host, state, token).ConfigureAwait(false);
            }
        }

        // Renew the processing lease before each entry, so a pass longer than the lease (several builds and test runs) is
        // never taken over and processed twice (RS-2.5). Losing the lease stops this pass.
        private async Task<bool> RenewLeaseAsync(MergeEntry entry, CancellationToken token)
        {
            if (await _Database.CoordinationLeases.TryRenewAsync(_ProcessLeaseName, _InstanceId, LeaseDuration, token).ConfigureAwait(false)) return true;
            _Logging.Warn(_Header + "lost the merge queue lease; stopping this pass before entry " + entry.Id);
            return false;
        }

        /// <summary>
        /// Process one resolved entry: fetch (once per group), merge, test, land. A push refused because the target
        /// moved requeues the entry and processes it again from a fresh fetch, at most
        /// <see cref="ArmadaSettings.MergeQueueRequeueLimit"/> times (RS-9.1).
        /// </summary>
        internal async Task ProcessResolvedEntryAsync(MergeEntry entry, MergeQueueHost host, MergeQueueGroupState state, CancellationToken token)
        {
            int requeues = 0;
            Mission? mission = String.IsNullOrEmpty(entry.MissionId) ? null : await _Database.Missions.ReadAsync(entry.MissionId, token).ConfigureAwait(false);
            await LineageTrace.EnsureAsync(_Database, mission?.LineageId, token).ConfigureAwait(false);
            using LineageSpan span = LineageTrace.Enter(LineageTrace.LandingSpan, mission == null ? new RunWork() : RunWork.Of(mission));
            span.Activity?.SetTag("armada.merge_entry.id", entry.Id);
            while (await ProcessEntryAsync(entry, host, state, requeues, token).ConfigureAwait(false)) requeues++;
            span.End(TelemetryLabel.Name(entry.Status), entry.Status == MergeStatusEnum.Failed);
        }

        internal async Task FailUnprocessedAsync(MergeEntry entry, string reason, CancellationToken token)
        {
            _Logging.Warn(_Header + "cannot process " + entry.Id + ": " + reason);
            entry.Status = MergeStatusEnum.Failed;
            entry.TestOutput = reason;
            entry.CompletedUtc = DateTime.UtcNow;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return;
            MergeQueueFailure failure = NewFailure(entry, MergeQueueFailureStepEnum.Resolution, MissionFailureKindEnum.Infra,
                "Merge queue entry " + entry.Id + " could not be processed: " + reason, null);
            await ReconcileMissionStatusAsync(entry.MissionId, MissionStatusEnum.LandingFailed, failure.Reason, token, entry.TenantId, failure).ConfigureAwait(false);
        }

        /// <summary>
        /// Core single-entry processing with a known repo path. Returns true when the entry was requeued because its push
        /// was not a fast-forward and should be processed again now.
        /// </summary>
        private async Task<bool> ProcessEntryAsync(MergeEntry entry, MergeQueueHost host, MergeQueueGroupState state, int requeues, CancellationToken token)
        {
            string repoPath = host.RepoPath;
            string entryTag = entry.Id + " branch " + entry.BranchName;
            _Logging.Debug(_Header + "processing " + entryTag);

            // Mark as testing (and clear a waiting reason left by an earlier pass)
            entry.Status = MergeStatusEnum.Testing;
            entry.TestOutput = null;
            entry.TestExitCode = null;
            entry.TestStartedUtc = DateTime.UtcNow;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return false;

            // Each entry gets its own temporary worktree so the merge is always
            // attempted against the current state of the target branch.
            string worktreeId = "mq_" + entry.Id + "_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            string integrationBranch = _IntegrationBranchPrefix + worktreeId;
            string integrationPath = host.IntegrationPath(worktreeId);
            _ActiveIntegrationBranches.TryAdd(integrationBranch, 0);
            MergeQueueFailureStepEnum step = MergeQueueFailureStepEnum.Preparation;
            string? targetCommit = null;

            try
            {
                await GitRunner.CreateIntegrationWorktreeAsync(host, state, integrationPath, integrationBranch, entry.TargetBranch, token).ConfigureAwait(false);

                // Record the target commit this entry integrates against, then merge the entry's branch.
                targetCommit = await GitRunner.ResolveHeadAsync(host, integrationPath).ConfigureAwait(false);
                step = MergeQueueFailureStepEnum.Merge;
                string landingRef = await GitRunner.LandingRefAsync(entry, token).ConfigureAwait(false);
                string? landedCommit = await AlreadyLandedCommitAsync(entry, host, integrationPath, landingRef, token).ConfigureAwait(false);
                if (landedCommit != null)
                {
                    await CompleteAlreadyLandedAsync(entry, landedCommit, token).ConfigureAwait(false);
                    await GitRunner.CleanupWorktreeAsync(host, repoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                    return false;
                }

                MergeQueueMergeResult merge = await MergeBranchAsync(host, integrationPath, landingRef, token).ConfigureAwait(false);
                if (!merge.Merged)
                {
                    if (await FailMergeAsync(entry, merge, targetCommit, token).ConfigureAwait(false))
                        await GitRunner.CleanupWorktreeAsync(host, repoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                    return false;
                }
                step = MergeQueueFailureStepEnum.Verification;

                // Verify the integration HEAD, rather than the original mission branch, and record success as well as failure.
                string verifiedCommit = await VerifyIntegrationAsync(entry, host, integrationPath, token).ConfigureAwait(false);

                step = MergeQueueFailureStepEnum.Publication;
                await Hosts.HostGit(host).ValidatePublishedAncestryAsync(integrationPath, host.RepoPath, entry.TargetBranch, verifiedCommit, token).ConfigureAwait(false);
                // Publish the verified SHA itself; a mutable branch ref is not verification evidence.
                bool requeued = await LandEntryAsync(entry, host, verifiedCommit, targetCommit, state, requeues, token).ConfigureAwait(false);

                // Cleanup
                await GitRunner.CleanupWorktreeAsync(host, repoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                return requeued;
            }
            catch (Exception ex)
            {
                if (Hosts.HarborGone(host))
                {
                    // The Harbor went away mid-run: the work is not lost and nothing is wrong with the branch. Queue the
                    // entry again; the integration worktree left on the Harbor is pruned on the next pass there.
                    _Logging.Warn(_Header + "Harbor " + host.HarborId + " disconnected while processing " + entryTag + ": " + ex.Message);
                    await Hosts.WaitForHarborAsync(entry, await Hosts.HarborWaitReasonAsync(entry, host.HarborId!, host.RepoPath, token).ConfigureAwait(false), token).ConfigureAwait(false);
                    return false;
                }

                if (ex is RemoteUnavailableException)
                {
                    // Nothing is known to be wrong with the branch: the entry stays in the queue.
                    RemoteOutage outage = await Outages.RecordAsync(host, entry.VesselId, ex.Message, DateTime.UtcNow, token).ConfigureAwait(false);
                    state.MarkUnreachable(host, ex.Message);
                    await Hosts.WaitForHarborAsync(entry, RemoteOutages.Reason(outage), token).ConfigureAwait(false);
                    await GitRunner.CleanupWorktreeAsync(host, repoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                    return false;
                }

                _Logging.Warn(_Header + "error processing " + entryTag + ": " + ex.ToString());
                entry.Status = MergeStatusEnum.Failed;
                entry.TestOutput = "Queue processing error: " + ex.Message;
                entry.CompletedUtc = DateTime.UtcNow;
                if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return false;

                // Best-effort cleanup
                await GitRunner.CleanupWorktreeAsync(host, repoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                MergeQueueFailure failure = NewFailure(entry, step, FailureKindMapper.FromMergeQueueException(step, ex),
                    "Merge queue entry " + entry.Id + ": " + ex.Message, targetCommit);
                await ReconcileMissionStatusAsync(entry.MissionId, MissionStatusEnum.LandingFailed, failure.Reason, token, entry.TenantId, failure, ex).ConfigureAwait(false);
                return false;
            }
            finally
            {
                _ActiveIntegrationBranches.TryRemove(integrationBranch, out byte _);
            }
        }

        /// <summary>
        /// Record a failed merge of the entry's branch into the integration worktree: the entry is Failed and its mission
        /// LandingFailed with the conflict or merge failure. Returns false when the entry changed meanwhile.
        /// </summary>
        internal async Task<bool> FailMergeAsync(MergeEntry entry, MergeQueueMergeResult merge, string? targetCommit, CancellationToken token)
        {
            MissionFailureKindEnum mergeKind = FailureKindMapper.FromMergeResult(merge.ConflictedFiles.Count);
            string files = merge.ConflictedFiles.Count > 0 ? " in: " + String.Join(", ", merge.ConflictedFiles) : "";
            string mergeReason = mergeKind == MissionFailureKindEnum.LandingConflict
                ? "merge conflict with " + entry.TargetBranch + files
                : "merging into " + entry.TargetBranch + " failed: " + (merge.Message ?? "git merge failed");
            _Logging.Warn(_Header + mergeReason + " for " + entry.Id + " branch " + entry.BranchName);
            entry.Status = MergeStatusEnum.Failed;
            entry.TestOutput = mergeKind == MissionFailureKindEnum.LandingConflict
                ? "Merge conflict with " + entry.TargetBranch + files
                : "Merge failed with " + entry.TargetBranch + ": " + (merge.Message ?? "git merge failed");
            entry.CompletedUtc = DateTime.UtcNow;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return false;
            MergeQueueFailure mergeFailure = NewFailure(entry, MergeQueueFailureStepEnum.Merge, mergeKind,
                "Merge queue entry " + entry.Id + ": " + mergeReason, targetCommit);
            mergeFailure.ConflictedFiles = new List<string>(merge.ConflictedFiles);
            if (mergeKind == MissionFailureKindEnum.LandingConflict && await TryReworkConflictAsync(entry, merge, token).ConfigureAwait(false)) return true;
            await ReconcileMissionStatusAsync(entry.MissionId, MissionStatusEnum.LandingFailed, mergeFailure.Reason, token, entry.TenantId, mergeFailure).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> TryReworkConflictAsync(MergeEntry entry, MergeQueueMergeResult merge, CancellationToken token)
        {
            if (OnLandingConflict == null || String.IsNullOrEmpty(entry.MissionId)) return false;
            try
            {
                Mission? mission = await _Database.Missions.ReadAsync(entry.MissionId!, token).ConfigureAwait(false);
                if (mission == null || mission.Status != MissionStatusEnum.WorkProduced) return false;
                LandingConflictRework conflict = new LandingConflictRework
                {
                    MergeEntryId = entry.Id,
                    TargetBranch = entry.TargetBranch,
                    ConflictedFiles = new List<string>(merge.ConflictedFiles)
                };
                if (!await OnLandingConflict(mission, conflict, token).ConfigureAwait(false)) return false;
                _Logging.Info(_Header + "merge conflict for " + entry.Id + " sent mission " + mission.Id + " back for rework as " + conflict.ReworkMissionId);
                return true;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "landing conflict rework for " + entry.Id + " failed, recording LandingFailed: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Run the landing checks against the integration worktree's HEAD and return the verified commit.
        /// </summary>
        /// <exception cref="LandingVerificationException">Thrown when a check fails, times out, or changes the tree.</exception>
        internal async Task<string> VerifyIntegrationAsync(MergeEntry entry, MergeQueueHost host, string integrationPath, CancellationToken token)
        {
            string? explicitCommand = entry.TestCommand ?? _Settings.MergeQueueTestCommand;
            Vessel? vessel = String.IsNullOrEmpty(entry.VesselId) ? null : await _Database.Vessels.ReadAsync(entry.VesselId, token).ConfigureAwait(false);
            WorkflowProfile? profile = vessel == null ? null : await new WorkflowProfileService(_Database, _Logging)
                .ResolveForVesselAsync(new AuthContext { IsAuthenticated = true, IsAdmin = true, TenantId = vessel.TenantId }, vessel, null, token).ConfigureAwait(false);
            List<string> checks = !String.IsNullOrWhiteSpace(explicitCommand) ? new() { explicitCommand } : LandingVerification.Commands(profile, vessel);
            // The Armada integration gate also applies when an operator supplies a shorter command.
            if (LandingVerification.Commands(null, vessel).Contains(LandingVerification.ArmadaCommand) && !checks.Contains(LandingVerification.ArmadaCommand))
                checks.Add(LandingVerification.ArmadaCommand);
            return await LandingVerification.VerifyAsync(_Database, Hosts.HostGit(host),
                host.Commands ?? LocalVerificationCommands ?? new LocalHostCommandExecutor(), integrationPath, host.IsWindows, checks,
                Math.Min(10, _Settings.StageCheckTimeoutMinutes), entry: entry, token: token).ConfigureAwait(false);
        }

        internal void MarkFetched(MergeQueueHost host, MergeQueueGroupState state)
        {
            state.MarkFetched(host);
            Interlocked.Increment(ref _Fetches);
        }

        /// <summary>
        /// Push the verified commit to the target branch and classify a refusal from git exit statuses only (RS-9.1): after
        /// a failed push the target is fetched, and when the remote target is not an ancestor of the verified commit
        /// (<c>merge-base --is-ancestor</c> exits 1) the target moved and the push was not a fast-forward.
        /// </summary>
        /// <exception cref="RemoteUnavailableException">Thrown when the remote does not answer; whether the push arrived is then unknown.</exception>
        internal async Task<MergeQueuePushResult> PushVerifiedAsync(MergeQueueHost host, string verifiedCommit, string targetBranch, CancellationToken token)
        {
            MergeQueuePushResult result = new MergeQueuePushResult();
            HostCommandResult url = await GitRunner.RunGitCaptureAsync(host, host.RepoPath, token, "config", "--get", "remote.origin.url").ConfigureAwait(false);
            HostCommandResult push;
            try
            {
                push = await GitRunner.RunGitCaptureAsync(host, host.RepoPath, token,
                    LocalRemotePush.Arguments(url.ExitCode == 0 ? url.StandardOutput : null, "origin", verifiedCommit + ":refs/heads/" + targetBranch)).ConfigureAwait(false);
            }
            catch (TimeoutException ex) when (!Hosts.HarborGone(host))
            {
                throw new RemoteUnavailableException(ex.Message, ex);
            }
            if (push.ExitCode == 0) return result;

            result.Outcome = MergeQueuePushOutcomeEnum.Rejected;
            result.Message = (push.StandardError ?? "").Trim();
            string trackingRef = "refs/remotes/origin/" + targetBranch;
            HostCommandResult fetch = await GitRunner.RunGitCaptureAsync(host, host.RepoPath, token, "fetch", "origin", "+refs/heads/" + targetBranch + ":" + trackingRef).ConfigureAwait(false);
            if (fetch.ExitCode != 0)
            {
                if (await GitRunner.RemoteAnswersAsync(host, token).ConfigureAwait(false)) return result;
                throw new RemoteUnavailableException(result.Message);
            }
            HostCommandResult contained = await GitRunner.RunGitCaptureAsync(host, host.RepoPath, token, "merge-base", "--is-ancestor", trackingRef, verifiedCommit).ConfigureAwait(false);
            if (contained.ExitCode == 1) result.Outcome = MergeQueuePushOutcomeEnum.NonFastForward;
            return result;
        }

        /// <summary>
        /// Put an entry whose push was not a fast-forward back in the queue, to be integrated again from a fresh fetch.
        /// Returns false when the entry changed meanwhile.
        /// </summary>
        internal async Task<bool> RequeueAfterTargetMovedAsync(MergeEntry entry, MergeQueueHost host, MergeQueueGroupState state, int requeues, CancellationToken token)
        {
            state.MarkStale(host);
            int limit = _Settings.MergeQueueRequeueLimit;
            string reason = "Requeued (" + (requeues + 1) + " of " + limit + "): " + entry.TargetBranch
                + " moved before the push, so it was not a fast-forward; integrating again from a fresh fetch.";
            _Logging.Info(_Header + "entry " + entry.Id + ": " + reason);
            entry.Status = MergeStatusEnum.Queued;
            entry.TestOutput = reason;
            entry.TestExitCode = null;
            entry.TestStartedUtc = null;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return false;
            try
            {
                ArmadaEvent evt = new ArmadaEvent(RequeuedEventType, "Merge queue entry " + entry.Id + " " + reason);
                evt.TenantId = entry.TenantId;
                evt.EntityType = "merge_entry";
                evt.EntityId = entry.Id;
                evt.MissionId = entry.MissionId;
                evt.VesselId = entry.VesselId;
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not record " + RequeuedEventType + " for " + entry.Id + ": " + ex.Message);
            }
            return true;
        }

        internal async Task FailLandingAsync(MergeEntry entry, string reason, Exception? exception, string? targetCommit, CancellationToken token, MissionFailureKindEnum kind = MissionFailureKindEnum.Infra)
        {
            entry.Status = MergeStatusEnum.Failed;
            entry.TestOutput = reason;
            entry.CompletedUtc = DateTime.UtcNow;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return;
            ArmadaMetrics.MergeEntriesProcessed.Add(1);

            // Reconcile linked mission to LandingFailed: a refused push is an environment failure, not a conflict.
            MergeQueueFailure failure = NewFailure(entry, MergeQueueFailureStepEnum.Publication, kind,
                "Merge queue landing failed: " + reason, targetCommit);
            await ReconcileMissionStatusAsync(entry.MissionId, MissionStatusEnum.LandingFailed, failure.Reason, token, entry.TenantId, failure, exception).ConfigureAwait(false);
        }

        /// <summary>
        /// Land a single entry by pushing the integration branch to the target. Returns true when the push was not a
        /// fast-forward and the entry was requeued to be integrated again (RS-9.1).
        /// </summary>
        private async Task<bool> LandEntryAsync(MergeEntry entry, MergeQueueHost host, string verifiedCommit, string? targetCommit, MergeQueueGroupState state, int requeues, CancellationToken token)
        {
            Secrets.CommitSecretHold? hold = await FindSecretAsync(entry, host, verifiedCommit, targetCommit, token).ConfigureAwait(false);
            if (hold != null)
            {
                await FailLandingAsync(entry, hold.ToMessage().Text, null, targetCommit, token, MissionFailureKindEnum.Boundary).ConfigureAwait(false);
                return false;
            }

            string? commit = (await ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false))?.CommitHash;
            if (!await PrepareLandingAsync(entry, verifiedCommit, token).ConfigureAwait(false)) return false;
            MergeQueuePushResult push;
            try
            {
                push = await PushVerifiedAsync(host, verifiedCommit, entry.TargetBranch, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (Hosts.HarborGone(host))
            {
                // Whether the push reached the remote is unknown. Processing the entry again is safe: an already merged
                // branch merges as a no-op and the push then changes nothing.
                _Logging.Warn(_Header + "Harbor " + host.HarborId + " disconnected while landing " + entry.Id + ": " + ex.Message);
                await Hosts.WaitForHarborAsync(entry, await Hosts.HarborWaitReasonAsync(entry, host.HarborId!, host.RepoPath, token).ConfigureAwait(false), token).ConfigureAwait(false);
                return false;
            }
            catch (RemoteUnavailableException)
            {
                // A push that did arrive is recognized by the mission's own commit when the remote answers again.
                await RestoreCommitAsync(entry, commit, verifiedCommit, token).ConfigureAwait(false);
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "failed to land " + entry.Id + ": " + ex.ToString());
                await FailLandingAsync(entry, "Landing failed: " + ex.Message, ex, targetCommit, token).ConfigureAwait(false);
                return false;
            }

            if (push.Outcome == MergeQueuePushOutcomeEnum.NonFastForward && requeues < _Settings.MergeQueueRequeueLimit)
                return await RequeueAfterTargetMovedAsync(entry, host, state, requeues, token).ConfigureAwait(false);
            if (push.Outcome != MergeQueuePushOutcomeEnum.Pushed)
            {
                if (push.Outcome == MergeQueuePushOutcomeEnum.NonFastForward) state.MarkStale(host);
                string reason = push.Outcome == MergeQueuePushOutcomeEnum.NonFastForward
                    ? "Landing failed: " + entry.TargetBranch + " moved before the push " + (requeues + 1) + " time(s) in a row (mergeQueueRequeueLimit "
                        + _Settings.MergeQueueRequeueLimit + "); the push was not a fast-forward. " + push.Message
                    : "Landing failed: the remote refused the push: " + push.Message;
                _Logging.Warn(_Header + "failed to land " + entry.Id + ": " + reason);
                await FailLandingAsync(entry, reason.Trim(), null, targetCommit, token).ConfigureAwait(false);
                return false;
            }

            await CompleteLandedEntryAsync(entry, token).ConfigureAwait(false);
            return false;
        }

        // Every commit that this push would carry is looked through for the values of secrets that the entry's work was given.
        internal async Task<Secrets.CommitSecretHold?> FindSecretAsync(MergeEntry entry, MergeQueueHost host, string verifiedCommit, string? targetCommit, CancellationToken token)
        {
            Mission? mission = await ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
            Secrets.CommitSecretWork work = new Secrets.CommitSecretWork { TenantId = entry.TenantId ?? mission?.TenantId ?? Constants.DefaultTenantId, UserId = entry.UserId ?? mission?.UserId, VesselId = entry.VesselId, Mission = mission, EntityType = "merge_entry", EntityId = entry.Id };
            return await CommitSecrets.FindAsync(work, Hosts.HostGit(host), host.HarborId, host.RepoPath, verifiedCommit, entry.TargetBranch, new[] { targetCommit }, token).ConfigureAwait(false);
        }

        // The entry must still be the one this run marked Testing, and its mission must still await this landing; the
        // mission records the verified commit before the push.
        internal async Task<bool> PrepareLandingAsync(MergeEntry entry, string verifiedCommit, CancellationToken token)
        {
            MergeEntry? currentEntry = await _Database.MergeEntries.ReadAsync(entry.Id, token).ConfigureAwait(false);
            if (currentEntry?.Status != MergeStatusEnum.Testing || currentEntry.LastUpdateUtc != entry.LastUpdateUtc) return false;
            if (!String.IsNullOrEmpty(entry.MissionId))
            {
                Mission? current = await _Database.Missions.ReadAsync(entry.MissionId, token).ConfigureAwait(false);
                if (current == null || (current.Status != MissionStatusEnum.WorkProduced && current.Status != MissionStatusEnum.LandingFailed))
                    throw new InvalidOperationException("Mission is no longer awaiting this landing; publication was refused.");
                DateTime version = current.LastUpdateUtc;
                MissionStatusEnum status = current.Status;
                current.CommitHash = verifiedCommit;
                current.LastUpdateUtc = DateTime.UtcNow;
                if (!await _Database.Missions.TryUpdateIfUnchangedAsync(current, version, new[] { status }, token).ConfigureAwait(false))
                    throw new InvalidOperationException("Mission changed before verified publication; retry against its current state.");
            }
            return true;
        }

        // A batch that was not published leaves no trace: its commit holds the work of every entry, and an entry that lands its
        // mission's commit would take the others along.
        internal async Task RestoreCommitAsync(MergeEntry entry, string? commit, string verifiedCommit, CancellationToken token)
        {
            Mission? mission = await ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
            if (mission == null || !String.Equals(mission.CommitHash, verifiedCommit, StringComparison.Ordinal)) return;
            DateTime version = mission.LastUpdateUtc;
            mission.CommitHash = commit;
            mission.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Missions.TryUpdateIfUnchangedAsync(mission, version, new[] { mission.Status }, token).ConfigureAwait(false);
        }

        internal async Task CompleteLandedEntryAsync(MergeEntry entry, CancellationToken token)
        {
            CrashPoints.Hit(CrashPointNames.MergeQueuePushed);
            entry.Status = MergeStatusEnum.Landed;
            entry.CompletedUtc = DateTime.UtcNow;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false))
            {
                // A cancel that came while the push ran was too late: the work is in the target branch.
                MergeEntry? cancelled = await _Database.MergeEntries.ReadAsync(entry.Id, token).ConfigureAwait(false);
                if (cancelled?.Status != MergeStatusEnum.Cancelled) return;
                entry.LastUpdateUtc = cancelled.LastUpdateUtc;
                if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return;
                _Logging.Warn(_Header + "entry " + entry.Id + " was cancelled after its push had begun; it landed");
            }
            ArmadaMetrics.MergeEntriesProcessed.Add(1);
            _Logging.Info(_Header + "landed " + entry.Id + " branch " + entry.BranchName);

            CrashPoints.Hit(CrashPointNames.MergeQueueEntryLanded);
            // Reconcile linked mission to Complete
            await ReconcileMissionStatusAsync(entry.MissionId, MissionStatusEnum.Complete,
                "Landed via merge queue entry " + entry.Id, token, entry.TenantId).ConfigureAwait(false);
            await CompleteCarriedAsync(entry, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Reconcile the linked mission status after a merge queue entry reaches a terminal state, recording the same
        /// mission.completed / mission.landing_failed event the landing handler records and raising
        /// <see cref="OnMissionReconciled"/>. A LandingFailed reconciliation records the failure's kind on the mission and
        /// the structured failure as the event payload.
        /// </summary>
        private TimeSpan LeaseDuration => TimeSpan.FromSeconds(_Settings.MergeQueueLeaseSeconds);

        internal async Task<bool> ReconcileMissionStatusAsync(string? missionId, MissionStatusEnum targetStatus, string reason, CancellationToken token, string? tenantId = null, MergeQueueFailure? failure = null, Exception? exception = null)
        {
            if (String.IsNullOrEmpty(missionId)) return false;

            Mission? mission = null;
            try
            {
                mission = !String.IsNullOrEmpty(tenantId)
                    ? await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false)
                    : await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
                if (mission == null) return false;

                // Only update if the mission is not already in a terminal state
                if (mission.Status == MissionStatusEnum.Complete ||
                    mission.Status == MissionStatusEnum.Failed ||
                    mission.Status == MissionStatusEnum.Cancelled)
                {
                    return false;
                }

                DateTime version = mission.LastUpdateUtc;
                MissionStatusEnum previous = mission.Status;
                if (targetStatus == MissionStatusEnum.Complete)
                {
                    mission.CompletedUtc = DateTime.UtcNow;
                    mission.FailureKind = null;
                    mission.FailureReason = null;
                }
                if (targetStatus == MissionStatusEnum.LandingFailed)
                {
                    mission.FailureReason = reason;
                    mission.FailureKind = failure?.Kind ?? MissionFailureKindEnum.Infra;
                }
                MissionTransitionRequest reconciled = new MissionTransitionRequest { To = targetStatus, ExpectedLastUpdateUtc = version };
                reconciled.AllowedFrom.Add(previous);
                if (!await Transitions.TryTransitionAsync(mission, reconciled, token).ConfigureAwait(false)) return false;
                _Logging.Info(_Header + "reconciled mission " + missionId + " to " + targetStatus + ": " + reason);
                if (targetStatus == MissionStatusEnum.LandingFailed)
                {
                    await BlackBox.RecordMissionFailureAsync(mission, previous, BlackBoxSiteFacts.MergeQueueStepOf(failure), context =>
                    {
                        context.MergeEntryId = failure?.MergeEntryId;
                        BlackBoxSiteFacts.ApplyException(context, exception);
                        if (failure != null)
                        {
                            context.GitFacts ??= new BlackBoxGitFacts();
                            foreach (string file in failure.ConflictedFiles)
                                if (!context.GitFacts.ConflictedFiles.Contains(file)) context.GitFacts.ConflictedFiles.Add(file);
                            context.GitFacts.TargetTipAfter ??= failure.TargetCommit;
                            if (failure.Step == MergeQueueFailureStepEnum.Merge) context.GitFacts.GitOperation ??= "merge --no-ff " + failure.BranchName;
                            context.Note = "Merge queue entry " + failure.MergeEntryId + " (" + failure.BranchName + " into " + failure.TargetBranch + ") failed at " + failure.Step + ".";
                        }
                    }, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "failed to reconcile mission " + missionId + " to " + targetStatus + ": " + ex.ToString());
                return false;
            }

            bool completed = targetStatus == MissionStatusEnum.Complete;
            try
            {
                ArmadaEvent evt = new ArmadaEvent(
                    completed ? "mission.completed" : "mission.landing_failed",
                    completed ? "Mission completed: " + mission.Title : "Landing failed: " + mission.Title);
                evt.TenantId = mission.TenantId;
                evt.UserId = mission.UserId;
                evt.EntityType = "mission";
                evt.EntityId = mission.Id;
                evt.CaptainId = mission.CaptainId;
                evt.MissionId = mission.Id;
                evt.VesselId = mission.VesselId;
                evt.VoyageId = mission.VoyageId;
                if (!completed && failure != null) evt.Payload = JsonSerializer.Serialize(failure);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error recording " + (completed ? "mission.completed" : "mission.landing_failed") + " event for " + mission.Id + ": " + ex.Message);
            }

            if (OnMissionReconciled != null)
            {
                try
                {
                    await OnMissionReconciled.Invoke(mission).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "OnMissionReconciled callback failed for " + mission.Id + ": " + ex.Message);
                }
            }

            return true;
        }

        // A branch deleted after its work landed leaves nothing to merge: when the entry lands its branch, the branch is in
        // neither refs/heads nor refs/remotes/origin, and the mission's recorded commit is already in the target (the
        // integration worktree HEAD), that commit is returned. Null in every other case, which keeps the normal merge.
        internal async Task<string?> AlreadyLandedCommitAsync(MergeEntry entry, MergeQueueHost host, string integrationPath, string landingRef, CancellationToken token)
        {
            if (String.IsNullOrEmpty(entry.BranchName) || !String.Equals(landingRef, entry.BranchName, StringComparison.Ordinal)) return null;
            Mission? mission = await ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
            string? commit = mission?.CommitHash?.Trim();
            if (String.IsNullOrEmpty(commit)) return null;

            HostCommandResult local = await GitRunner.RunGitCaptureAsync(host, host.RepoPath, token, "show-ref", "--verify", "--quiet", "refs/heads/" + entry.BranchName).ConfigureAwait(false);
            if (local.ExitCode != 1) return null;
            HostCommandResult remote = await GitRunner.RunGitCaptureAsync(host, host.RepoPath, token, "show-ref", "--verify", "--quiet", "refs/remotes/origin/" + entry.BranchName).ConfigureAwait(false);
            if (remote.ExitCode != 1) return null;

            HostCommandResult ancestor = await GitRunner.RunGitCaptureAsync(host, integrationPath, token, "merge-base", "--is-ancestor", commit, "HEAD").ConfigureAwait(false);
            return ancestor.ExitCode == 0 ? commit : null;
        }

        // Record an entry whose commit is already on the target as Landed and complete its mission, as a normal landing does.
        internal async Task CompleteAlreadyLandedAsync(MergeEntry entry, string landedCommit, CancellationToken token)
        {
            entry.Status = MergeStatusEnum.Landed;
            entry.TestOutput = "Branch " + entry.BranchName + " no longer exists, but mission commit " + landedCommit
                + " is already on " + entry.TargetBranch + "; nothing was left to merge.";
            entry.CompletedUtc = DateTime.UtcNow;
            if (!await _Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return;
            ArmadaMetrics.MergeEntriesProcessed.Add(1);
            _Logging.Info(_Header + "entry " + entry.Id + " branch " + entry.BranchName + " is gone and commit " + landedCommit
                + " is already on " + entry.TargetBranch + "; recorded as landed");

            await ReconcileMissionStatusAsync(entry.MissionId, MissionStatusEnum.Complete,
                "Commit " + landedCommit + " was already on " + entry.TargetBranch + " (merge queue entry " + entry.Id + ")", token, entry.TenantId).ConfigureAwait(false);
        }

        // An entry of a frozen mission stays queued until the freeze is released.
        internal async Task<string?> FreezeWaitAsync(Mission? mission, CancellationToken token)
        {
            FreezeHold? hold = mission == null ? null : await _FreezeGate.FindHoldAsync(mission.TenantId ?? "", mission.EmployeeId, mission.LineageId, token).ConfigureAwait(false);
            return hold == null ? null : "Frozen: freeze " + hold.FreezeId + " holds this work; the entry lands after the release.";
        }

        internal async Task<string?> ParentLandingWaitAsync(Mission? mission, CancellationToken token)
        {
            if (mission == null || String.IsNullOrEmpty(mission.ParentMissionId)) return null;
            Mission? parent = await ReadMissionAsync(mission.ParentMissionId, mission.TenantId, token).ConfigureAwait(false);
            if (parent == null) return null;
            Mission terminal = parent;
            if (!String.IsNullOrEmpty(parent.VoyageId))
            {
                List<Mission> voyage = await _Database.Missions.EnumerateByVoyageAsync(parent.VoyageId!, token).ConfigureAwait(false);
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { terminal.Id };
                for (Mission? next = voyage.Where(m => m.DependsOnMissionId == terminal.Id).OrderBy(m => m.CreatedUtc).FirstOrDefault();
                    next != null && seen.Add(next.Id);
                    next = voyage.Where(m => m.DependsOnMissionId == terminal.Id).OrderBy(m => m.CreatedUtc).FirstOrDefault())
                    terminal = next;
            }
            if (terminal.Status == MissionStatusEnum.Complete) return null;
            // Nothing else would ever land it, and its commits are on the branch that somebody asked to merge.
            if (await IsCarriedAsync(terminal, mission.BranchName, token).ConfigureAwait(false)) return await ParentLandingWaitAsync(parent, token).ConfigureAwait(false);
            return "WaitingForParentLanding: parent mission '" + parent.Title + "' (" + terminal.Id + ") is " + terminal.Status + "; this entry lands after it.";
        }

        // Finished work that lands with the branch a later mission continued: its voyage lands nothing by itself, its landing
        // waits for nobody's answer, and it has no entry of its own.
        private async Task<bool> IsCarriedAsync(Mission earlier, string? branchName, CancellationToken token)
        {
            if (earlier.Status != MissionStatusEnum.WorkProduced || EffectiveLanding.IsHeld(earlier)) return false;
            if (String.IsNullOrEmpty(branchName) || !String.Equals(earlier.BranchName, branchName, StringComparison.Ordinal)) return false;
            Voyage? voyage = String.IsNullOrEmpty(earlier.VoyageId) ? null : await _Database.Voyages.ReadAsync(earlier.VoyageId, token).ConfigureAwait(false);
            Vessel? vessel = String.IsNullOrEmpty(earlier.VesselId) ? null : await _Database.Vessels.ReadAsync(earlier.VesselId, token).ConfigureAwait(false);
            if (EffectiveLanding.Configured(voyage, vessel, _Settings) != LandingModeEnum.None && !await ParkedWork.IsParkedAsync(_Database, earlier, token).ConfigureAwait(false)) return false;
            EnumerationResult<MergeEntry> entries = await _Database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = earlier.Id, MaxResults = 100 }, token).ConfigureAwait(false);
            return !entries.Objects.Any(e => e.Status == MergeStatusEnum.Queued || e.Status == MergeStatusEnum.Testing || e.Status == MergeStatusEnum.Passed);
        }

        private async Task CompleteCarriedAsync(MergeEntry entry, CancellationToken token)
        {
            Mission? cursor = await ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            while (cursor != null && seen.Add(cursor.Id))
            {
                cursor = await ReadMissionAsync(cursor.DependsOnMissionId ?? cursor.ParentMissionId, entry.TenantId, token).ConfigureAwait(false);
                if (cursor == null) break;
                if (cursor.Status == MissionStatusEnum.Complete) continue;
                if (!await IsCarriedAsync(cursor, entry.BranchName, token).ConfigureAwait(false)) break;
                await ReconcileMissionStatusAsync(cursor.Id, MissionStatusEnum.Complete, "Landed with branch " + entry.BranchName + " via merge queue entry " + entry.Id, token, entry.TenantId).ConfigureAwait(false);
            }
        }

        internal async Task<MergeQueueMergeResult> MergeBranchAsync(MergeQueueHost host, string worktreePath, string branchName, CancellationToken token)
        {
            try
            {
                await GitRunner.RunGitAsync(host, worktreePath, token, "merge", "--no-ff", branchName).ConfigureAwait(false);
                return new MergeQueueMergeResult { Merged = true };
            }
            catch (TimeoutException)
            {
                throw;
            }
            catch (InvalidOperationException ex) when (host.IsHarbor)
            {
                // The branch was pushed and then removed locally: merge the pushed copy. Decide from the refs, not the git message.
                bool localMissing = !await GitRunner.RefResolvesAsync(host, "refs/heads/" + branchName, token).ConfigureAwait(false);
                if (!localMissing || !await GitRunner.RefResolvesAsync(host, "refs/remotes/origin/" + branchName, token).ConfigureAwait(false))
                    return await ConcludeFailedMergeAsync(host, worktreePath, ex.Message, token).ConfigureAwait(false);
                try
                {
                    await GitRunner.RunGitAsync(host, worktreePath, token, "merge", "--no-ff", "origin/" + branchName).ConfigureAwait(false);
                    return new MergeQueueMergeResult { Merged = true };
                }
                catch (Exception ex2) when (ex2 is not OperationCanceledException)
                {
                    return await ConcludeFailedMergeAsync(host, worktreePath, ex2.Message, token).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return await ConcludeFailedMergeAsync(host, worktreePath, ex.Message, token).ConfigureAwait(false);
            }
        }

        private async Task<MergeQueueMergeResult> ConcludeFailedMergeAsync(MergeQueueHost host, string worktreePath, string message, CancellationToken token)
        {
            // Read the conflicted files before the merge is resolved or aborted: afterwards git no longer reports them.
            MergeQueueMergeResult result = new MergeQueueMergeResult();
            result.Message = message;
            result.ConflictedFiles = await GitRunner.ReadConflictedFilesAsync(host, worktreePath).ConfigureAwait(false);
            if (await ChangelogLandingConflict.TryResolveAsync(host.Commands ?? new LocalHostCommandExecutor(), worktreePath, host.IsWindows, token).ConfigureAwait(false))
                return new MergeQueueMergeResult { Merged = true };
            try { await GitRunner.RunGitAsync(host, worktreePath, token, "merge", "--abort").ConfigureAwait(false); }
            catch { }
            return result;
        }

        private static MergeQueueFailure NewFailure(MergeEntry entry, MergeQueueFailureStepEnum step, MissionFailureKindEnum kind, string reason, string? targetCommit)
        {
            MergeQueueFailure failure = new MergeQueueFailure();
            failure.MergeEntryId = entry.Id;
            failure.MissionId = entry.MissionId;
            failure.BranchName = entry.BranchName;
            failure.TargetBranch = entry.TargetBranch;
            failure.TargetCommit = targetCommit;
            failure.Step = step;
            failure.Kind = kind;
            failure.Reason = reason;
            return failure;
        }

        internal async Task<Mission?> ReadMissionAsync(string? missionId, string? tenantId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            return !String.IsNullOrEmpty(tenantId)
                ? await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false)
                : await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
        }

        #endregion
    }
}
