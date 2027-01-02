namespace Armada.Core.Services
{
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Service for dock (worktree) lifecycle management.
    /// </summary>
    public class DockService : IDockService
    {
        #region Public-Members

        /// <summary>
        /// Where docks live. Required to create or work on Harbor-hosted docks; without it every dock is on the Admiral's
        /// host.
        /// </summary>
        public DockHostResolver? Hosts { get; set; } = null;

        /// <summary>
        /// The clock that the retries of pending releases are measured with. Tests replace it.
        /// </summary>
        public Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        /// <summary>
        /// Runs after a dock is confirmed released, because a mission may wait for its branch. Not for a release that is still
        /// pending.
        /// </summary>
        public Action? ReleaseConfirmed { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _RepoProvisionLocks =
            new System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        // Repository preparation (clone check, default branch, fetch, prune) reused for this long after it last ran.
        private static readonly TimeSpan _PreparationReuse = TimeSpan.FromSeconds(5);
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> _RecentPreparations =
            new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, DockProvisionFailure> _ProvisionFailures =
            new System.Collections.Concurrent.ConcurrentDictionary<string, DockProvisionFailure>(StringComparer.Ordinal);

        // How long after the last attempt a pending release is tried again; the last entry repeats.
        private static readonly TimeSpan[] _ReclaimBackoff = new[]
        {
            TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(5)
        };

        // A retry runs inside the health pass, so a Harbor that does not answer may not hold it for the full reclaim timeout.
        // A removal that takes longer goes on at the Harbor, and the next attempt finds it done.
        private const int _RetryTimeoutMs = 20000;

        private static readonly MissionStatusEnum[] _RunningStatuses = new[] { MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Verifying };

        // One release of a dock at a time in this process, so that it is removed and recorded once.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _ReleaseLocks =
            new System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);

        private string _Header = "[DockService] ";
        private LoggingModule _Logging;
        private DatabaseDriver _Database;
        private ArmadaSettings _Settings;
        private IGitService _Git;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="git">Git service.</param>
        public DockService(LoggingModule logging, DatabaseDriver database, ArmadaSettings settings, IGitService git)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Git = git ?? throw new ArgumentNullException(nameof(git));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId = null, CancellationToken token = default)
            => ProvisionAsync(vessel, captain, branchName, missionId, null, token);

        /// <inheritdoc />
        public async Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId, string? baseBranch, CancellationToken token = default)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            string repoPath = vessel.LocalPath ?? await NewClonePathAsync(vessel, token).ConfigureAwait(false);

            // Every provisioning attempt owns a distinct path, including redispatches of the same mission.
            // A delayed finalizer for an old dock must never remove a replacement attempt's worktree.
            Dock dock = new Dock(vessel.Id);
            string dockDirName = (!String.IsNullOrEmpty(missionId) ? missionId : captain.Name) + "_" + dock.Id;
            string worktreePath = Path.Combine(_Settings.DocksDirectory, vessel.Name, dockDirName);
            string normalizedRepoPath = Path.GetFullPath(repoPath);
            SemaphoreSlim repoLock = _RepoProvisionLocks.GetOrAdd(normalizedRepoPath, _ => new SemaphoreSlim(1, 1));
            bool repoLockAcquired = false;
            BlackBoxStepEnum step = BlackBoxStepEnum.DockProvision;
            if (!String.IsNullOrEmpty(missionId)) _ProvisionFailures.TryRemove(missionId, out DockProvisionFailure? _);

            System.Diagnostics.Stopwatch phase = System.Diagnostics.Stopwatch.StartNew();
            ProvisionTimings timings = new ProvisionTimings();
            try
            {
                await repoLock.WaitAsync(token).ConfigureAwait(false);
                repoLockAcquired = true;
                timings.LockWaitMs = phase.ElapsedMilliseconds; phase.Restart();

                // A burst of missions on one repository needs the clone checked, fetched and pruned once, not once per
                // mission: this work runs under the repository lock and was about half of each provisioning.
                string preparationKey = normalizedRepoPath + "\n" + vessel.DefaultBranch + "\n" + vessel.RepoUrl;
                if (!RecentlyPrepared(preparationKey))
                {
                    // Ensure bare clone exists. If the directory exists but isn't a valid repo
                    // (e.g. leftover from a failed clone/seed), remove it and re-clone.
                    if (Directory.Exists(repoPath) && !await _Git.IsRepositoryAsync(repoPath, token).ConfigureAwait(false))
                    {
                        if (!ManagedPaths.IsStrictlyUnder(repoPath, _Settings.ReposDirectory))
                            throw new InvalidOperationException("Vessel " + vessel.Name + " LocalPath " + repoPath + " exists but is not a git repository, and it is outside the managed repos directory, so Armada will not remove it.");
                        _Logging.Warn(_Header + "removing corrupt/incomplete repo directory: " + repoPath);
                        await ForceRemoveDirectoryAsync(repoPath, token).ConfigureAwait(false);
                    }

                    if (!await _Git.IsRepositoryAsync(repoPath, token).ConfigureAwait(false))
                    {
                        if (String.IsNullOrEmpty(vessel.RepoUrl))
                            throw new InvalidOperationException("Vessel " + vessel.Name + " has no remote URL configured");
                        await _Git.CloneBareAsync(vessel.RepoUrl, repoPath, token).ConfigureAwait(false);
                        vessel.LocalPath = repoPath;
                        await _Database.Vessels.UpdateAsync(vessel, token).ConfigureAwait(false);
                    }

                    // Ensure the configured default branch exists locally. Missing configured branches
                    // in non-empty repos should be created from the remote/default history rather than
                    // being treated as an empty repository.
                    bool hasDefaultBranch = await _Git.EnsureLocalBranchAsync(repoPath, vessel.DefaultBranch, token).ConfigureAwait(false);
                    if (!hasDefaultBranch)
                    {
                        _Logging.Info(_Header + "bare repo for " + vessel.Name + " has no usable branch history for " + vessel.DefaultBranch + " -- seeding initial commit");
                        await SeedEmptyRepoAsync(vessel, repoPath, token).ConfigureAwait(false);
                    }
                    else if (String.IsNullOrEmpty(vessel.LocalPath))
                    {
                        _Logging.Info(_Header + "bare repo exists but vessel LocalPath is empty for " + vessel.Name + ", updating to " + repoPath);
                        vessel.LocalPath = repoPath;
                        await _Database.Vessels.UpdateAsync(vessel, token).ConfigureAwait(false);
                    }

                    timings.RepositoryCheckMs = phase.ElapsedMilliseconds; phase.Restart();
                    // Fetch latest from remote to ensure worktrees branch from current main
                    if (!String.IsNullOrEmpty(vessel.RepoUrl))
                    {
                        try
                        {
                            await _Git.FetchAsync(repoPath, token).ConfigureAwait(false);
                        }
                        catch (Exception fetchEx)
                        {
                            _Logging.Warn(_Header + "fetch failed for " + vessel.Name + ", continuing with local state: " + fetchEx.Message);
                        }
                    }

                    timings.FetchMs = phase.ElapsedMilliseconds; phase.Restart();
                    // Prune stale worktree registrations (handles "missing but registered" entries)
                    try
                    {
                        await _Git.PruneWorktreesAsync(repoPath, token).ConfigureAwait(false);
                    }
                    catch (Exception pruneEx)
                    {
                        _Logging.Warn(_Header + "could not prune worktrees of vessel " + vessel.Id + " in " + repoPath + " before provisioning: " + pruneEx.Message);
                    }
                    timings.PruneMs = phase.ElapsedMilliseconds; phase.Restart();
                    _RecentPreparations[preparationKey] = DateTime.UtcNow;
                }
                else timings.PreparationReused = true;

                // Clean up stale worktree directories under this vessel's dock directory.
                // Only removes directories that are NOT associated with any active dock record.
                string vesselDockDir = Path.Combine(_Settings.DocksDirectory, vessel.Name);
                if (Directory.Exists(vesselDockDir))
                {
                    // Query active docks for this vessel to avoid deleting in-use worktrees
                    List<Dock> vesselDocks = await _Database.Docks.EnumerateByVesselAsync(vessel.Id, token).ConfigureAwait(false);
                    HashSet<string> activeDockPaths = new HashSet<string>(
                        vesselDocks
                            .Where(d => d.Active && !String.IsNullOrEmpty(d.WorktreePath))
                            .Select(d => d.WorktreePath!),
                        StringComparer.OrdinalIgnoreCase);

                    foreach (string existingDir in Directory.GetDirectories(vesselDockDir))
                    {
                        string dirName = Path.GetFileName(existingDir);

                        // Skip the current captain's directory -- handled below
                        if (dirName == captain.Name) continue;

                        // Skip directories belonging to active docks
                        if (activeDockPaths.Contains(existingDir))
                        {
                            _Logging.Info(_Header + "skipping cleanup of " + existingDir + ": still in use by an active dock");
                            continue;
                        }

                        // A vessel that had this name before, or another tenant's of the same name, keeps its docks here too.
                        int idAt = dirName.LastIndexOf("_" + Constants.DockIdPrefix, StringComparison.Ordinal);
                        Dock? owner = idAt < 0 ? null : await _Database.Docks.ReadAsync(dirName.Substring(idAt + 1), token).ConfigureAwait(false);
                        if (owner != null && owner.Active) continue;

                        // Only clean up directories that look like git worktrees or repos
                        // and are not associated with any active dock.
                        string dotGitPath = Path.Combine(existingDir, ".git");
                        if (File.Exists(dotGitPath) || Directory.Exists(dotGitPath))
                        {
                            // Only attempt git worktree remove if the path is actually registered
                            bool isRegistered = await _Git.IsWorktreeRegisteredAsync(repoPath, existingDir, token).ConfigureAwait(false);
                            if (isRegistered && !await IsCleanAsync(existingDir, token).ConfigureAwait(false))
                            {
                                // The only copy of somebody's changes. When it has the branch a mission needs, the mission waits and names it.
                                _Logging.Warn(_Header + "keeping stale worktree " + existingDir + ": it has uncommitted changes, or git could not read it");
                                continue;
                            }

                            if (isRegistered)
                            {
                                _Logging.Debug(_Header + "cleaning up stale worktree from previous captain: " + existingDir);
                                try
                                {
                                    await _Git.RemoveWorktreeAsync(existingDir, token).ConfigureAwait(false);
                                }
                                catch (Exception removeEx)
                                {
                                    _Logging.Warn(_Header + "could not remove stale worktree " + existingDir + " of vessel " + vessel.Id + ": " + removeEx.Message);
                                }
                            }
                            else
                            {
                                _Logging.Debug(_Header + "removing unregistered worktree directory: " + existingDir);
                            }

                            if (Directory.Exists(existingDir))
                            {
                                await ForceRemoveDirectoryAsync(existingDir, token).ConfigureAwait(false);
                            }

                            // Re-prune after removing stale worktrees
                            try
                            {
                                await _Git.PruneWorktreesAsync(repoPath, token).ConfigureAwait(false);
                            }
                            catch (Exception pruneEx)
                            {
                                _Logging.Warn(_Header + "could not prune worktrees of vessel " + vessel.Id + " in " + repoPath + " after removing " + existingDir + ": " + pruneEx.Message);
                            }
                        }
                    }
                }

                // Clean up stale worktree directory if it exists from a previous run
                if (Directory.Exists(worktreePath))
                {
                    bool isRegistered = await _Git.IsWorktreeRegisteredAsync(repoPath, worktreePath, token).ConfigureAwait(false);
                    if (isRegistered)
                    {
                        _Logging.Debug(_Header + "removing stale dock directory: " + worktreePath);
                        try
                        {
                            await _Git.RemoveWorktreeAsync(worktreePath, token).ConfigureAwait(false);
                        }
                        catch (Exception rmEx)
                        {
                            _Logging.Warn(_Header + "git worktree remove failed for " + worktreePath + ": " + rmEx.Message);
                        }
                    }
                    else
                    {
                        _Logging.Debug(_Header + "removing unregistered dock directory: " + worktreePath);
                    }

                    await ForceRemoveDirectoryAsync(worktreePath, token).ConfigureAwait(false);
                }

                // Create worktree. If the branch already exists, GitService will attach to it
                // instead of recreating it so downstream pipeline stages and retries preserve work.
                step = BlackBoxStepEnum.WorktreeCreate;
                timings.CleanupMs = phase.ElapsedMilliseconds; phase.Restart();
                await _Git.CreateWorktreeAsync(repoPath, worktreePath, branchName, String.IsNullOrWhiteSpace(baseBranch) ? vessel.DefaultBranch : baseBranch!, token).ConfigureAwait(false);
                timings.WorktreeMs = phase.ElapsedMilliseconds; phase.Restart();

                step = BlackBoxStepEnum.StartCommitRecord;
                string? headCommit = await _Git.GetHeadCommitHashAsync(worktreePath, token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(headCommit))
                {
                    throw new InvalidOperationException("Provisioned worktree " + worktreePath +
                        " for branch " + branchName + " without a valid HEAD commit");
                }

                // Create dock record
                dock.TenantId = vessel.TenantId;
                dock.UserId = vessel.UserId;
                dock.CaptainId = captain.Id;
                dock.WorktreePath = worktreePath;
                dock.BranchName = branchName;
                // The start commit is durable on the dock (scope checks and the black box read it after a restart).
                DockStartCommit.Write(dock, headCommit, vessel.DefaultBranch);
                dock = await _Database.Docks.CreateAsync(dock, token).ConfigureAwait(false);

                try
                {
                    await PersistDockStartCommitAsync(dock.Id, headCommit, token).ConfigureAwait(false);
                }
                catch (Exception metadataEx)
                {
                    _Logging.Warn(_Header + "unable to persist dock start commit for " + dock.Id + ": " + metadataEx.Message);
                }

                ArmadaMetrics.DocksProvisioned.Add(1);
                timings.RecordMs = phase.ElapsedMilliseconds;
                _Logging.Info(_Header + "provisioned dock " + dock.Id + " at " + worktreePath);
                _Logging.Debug(_Header + "dock " + dock.Id + " provisioning ms: " + timings);
                return dock;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "provisioning failed for vessel " + vessel.Id + " captain " + captain.Id + " repo " + (vessel.RepoUrl ?? "unknown") + ": " + ex.ToString());
                _RecentPreparations.TryRemove(normalizedRepoPath + "\n" + vessel.DefaultBranch + "\n" + vessel.RepoUrl, out _);
                if (!String.IsNullOrEmpty(missionId))
                {
                    _ProvisionFailures[missionId] = new DockProvisionFailure
                    {
                        MissionId = missionId,
                        Step = step,
                        Exception = ex,
                        WorktreePath = worktreePath,
                        WorktreeExisted = Directory.Exists(worktreePath)
                    };
                }

                // Clean up partial state -- remove worktree directory if it was partially created
                if (Directory.Exists(worktreePath))
                {
                    await ForceRemoveDirectoryAsync(worktreePath, CancellationToken.None).ConfigureAwait(false);
                }

                // Git keeps the registration of a removed folder, and refuses its branch to the next attempt.
                if (repoLockAcquired && Directory.Exists(repoPath))
                {
                    try { await _Git.PruneWorktreesAsync(repoPath, CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception pruneEx) { _Logging.Debug(_Header + "could not prune worktrees in " + repoPath + ": " + pruneEx.Message); }
                }

                return null;
            }
            finally
            {
                if (repoLockAcquired)
                    repoLock.Release();
            }
        }

        /// <inheritdoc />
        public Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, CancellationToken token = default)
            => ProvisionOnHarborAsync(vessel, captain, branchName, missionId, harborId, null, token);

        /// <inheritdoc />
        public async Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, string? baseBranch, CancellationToken token = default)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            if (String.IsNullOrEmpty(harborId)) throw new ArgumentNullException(nameof(harborId));

            HarborConnectionManager? harbors = Hosts?.Harbors;
            if (harbors == null)
                throw new DockProvisioningException(vessel.Id, branchName, "Harbor delegation is not available on this Admiral, so no dock can be created on Harbor " + harborId + ".");

            Dock dock = new Dock(vessel.Id);
            string harbor = harbors.Describe(harborId);
            HarborDockClient client = new HarborDockClient(harbors);
            Armada.Core.Harbor.HarborDockResult? result;
            try
            {
                result = await client.ProvisionAsync(harborId, vessel, branchName, missionId + "_" + dock.Id, token, baseBranch).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                throw new DockProvisioningException(vessel.Id, branchName, "Harbor " + harbor + " could not create a dock for vessel " + vessel.Name + ": " + ex.Message);
            }

            if (result == null)
                throw new DockProvisioningException(vessel.Id, branchName, "Harbor " + harbor + " did not finish creating a dock for vessel " + vessel.Name
                    + " within " + (client.ProvisionTimeoutMs / 1000) + " seconds.");
            if (!result.Success || String.IsNullOrWhiteSpace(result.WorktreePath) || String.IsNullOrWhiteSpace(result.RepositoryPath))
                throw new DockProvisioningException(vessel.Id, branchName, "Harbor " + harbor + " could not create a dock for vessel " + vessel.Name + ": "
                    + (result.Message ?? "it did not say why") + ".");

            dock.TenantId = vessel.TenantId;
            dock.UserId = vessel.UserId;
            dock.CaptainId = captain.Id;
            dock.HarborId = harborId;
            dock.WorktreePath = result.WorktreePath;
            dock.RepositoryPath = result.RepositoryPath;
            dock.CheckoutPath = result.CheckoutPath;
            dock.BranchName = branchName;
            if (!String.IsNullOrEmpty(result.HeadCommit)) DockStartCommit.Write(dock, result.HeadCommit, vessel.DefaultBranch);
            try
            {
                dock = await _Database.Docks.CreateAsync(dock, token).ConfigureAwait(false);
            }
            catch
            {
                // Without a row nobody would ever remove this worktree, and it would hold the branch for good.
                client.ReclaimTimeoutMs = _RetryTimeoutMs;
                DockRemovalResult removal = await client.RemoveAsync(dock, vessel, CancellationToken.None).ConfigureAwait(false);
                if (removal.Outcome != DockRemovalOutcomeEnum.Removed)
                    _Logging.Warn(_Header + "worktree " + dock.WorktreePath + " on Harbor " + harbor + " has no record and was not removed: " + removal.Message);
                throw;
            }

            if (!String.IsNullOrEmpty(result.HeadCommit))
            {
                try
                {
                    await PersistDockStartCommitAsync(dock.Id, result.HeadCommit, token).ConfigureAwait(false);
                }
                catch (Exception metadataEx)
                {
                    _Logging.Warn(_Header + "unable to persist dock start commit for " + dock.Id + ": " + metadataEx.Message);
                }
            }

            ArmadaMetrics.DocksProvisioned.Add(1);
            _Logging.Info(_Header + "provisioned dock " + dock.Id + " on Harbor " + harbor + " at " + dock.WorktreePath
                + " (" + result.Source + " repository " + dock.RepositoryPath + ")");
            return dock;
        }

        /// <inheritdoc />
        public async Task<bool> ReclaimAsync(string dockId, string? tenantId = null, CancellationToken token = default, string? forceReason = null, [CallerMemberName] string caller = "")
        {
            if (String.IsNullOrEmpty(dockId)) throw new ArgumentNullException(nameof(dockId));
            return await ReleaseAsync(dockId, tenantId, forceReason, caller, token).ConfigureAwait(false) != null;
        }

        /// <inheritdoc />
        public async Task<int> RetryPendingReclaimsAsync(string? harborId = null, CancellationToken token = default)
        {
            List<Dock> pending = (await _Database.Docks.EnumerateAsync(token).ConfigureAwait(false))
                .Where(d => d.Active && d.State == DockStateEnum.Reclaiming && (String.IsNullOrEmpty(harborId) || String.Equals(d.HarborId, harborId, StringComparison.Ordinal)))
                .ToList();
            HashSet<string> silent = new HashSet<string>(StringComparer.Ordinal);
            int released = 0;
            foreach (Dock candidate in pending)
            {
                token.ThrowIfCancellationRequested();
                if (candidate.HarborId != null && silent.Contains(candidate.HarborId)) continue;
                if (!IsRetryDue(candidate)) continue;

                SemaphoreSlim gate = ReleaseLock(candidate.Id);
                if (!await gate.WaitAsync(0, token).ConfigureAwait(false)) continue;
                try
                {
                    Dock? dock = await _Database.Docks.ReadAsync(candidate.Id, token).ConfigureAwait(false);
                    if (dock == null || !dock.Active || dock.State != DockStateEnum.Reclaiming || !IsRetryDue(dock)) continue;
                    DockRemovalResult? removal = await TryReleaseAsync(dock, null, "PendingReclaimSweep", _RetryTimeoutMs, token).ConfigureAwait(false);
                    if (removal?.Outcome == DockRemovalOutcomeEnum.Removed) released++;
                    else if (removal?.Outcome == DockRemovalOutcomeEnum.NoAnswer && dock.HarborId != null) silent.Add(dock.HarborId);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "could not retry the release of dock " + candidate.Id + ": " + ex.Message);
                }
                finally
                {
                    gate.Release();
                }
            }

            return released;
        }

        /// <inheritdoc />
        public DockProvisionFailure? TakeProvisionFailure(string missionId)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            return _ProvisionFailures.TryRemove(missionId, out DockProvisionFailure? failure) ? failure : null;
        }

        /// <inheritdoc />
        public async Task<bool?> WorktreeExistsAsync(Dock dock, CancellationToken token = default)
        {
            if (dock == null) throw new ArgumentNullException(nameof(dock));
            if (String.IsNullOrEmpty(dock.WorktreePath)) return false;
            if (!DockHostResolver.IsHarborDock(dock)) return Directory.Exists(dock.WorktreePath);
            if (Hosts == null) return null;
            try
            {
                return await Hosts.ForDock(dock).Files.DirectoryExistsAsync(dock.WorktreePath, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // An unreachable Harbor is not proof the dock is gone.
                _Logging.Warn(_Header + "unable to check dock " + dock.Id + " on Harbor " + dock.HarborId + ": " + ex.Message);
                return null;
            }
        }

        /// <inheritdoc />
        public async Task<bool?> TakeForLandingAsync(Dock dock, CancellationToken token = default)
        {
            if (dock == null) throw new ArgumentNullException(nameof(dock));
            SemaphoreSlim gate = await EnterReleaseAsync(dock.Id, token).ConfigureAwait(false);
            try
            {
                bool? exists = await WorktreeExistsAsync(dock, token).ConfigureAwait(false);
                if (exists == false) return false;

                // Also when nobody can tell: a Harbor that links again during the landing would release the dock at once.
                Dock? recorded = await _Database.Docks.ReadAsync(dock.Id, token).ConfigureAwait(false);
                if (recorded != null && recorded.Active && recorded.State == DockStateEnum.Reclaiming)
                {
                    await WithdrawReleaseAsync(recorded, token).ConfigureAwait(false);
                    _Logging.Info(_Header + "withdrew the pending release of dock " + dock.Id + ": a landing uses its worktree " + dock.WorktreePath);
                }

                return exists;
            }
            finally
            {
                gate.Release();
            }
        }

        /// <inheritdoc />
        public async Task<DockRestoreResult> RestoreWorktreeAsync(string dockId, string trigger, bool reactivate = false, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(dockId)) throw new ArgumentNullException(nameof(dockId));
            SemaphoreSlim gate = await EnterReleaseAsync(dockId, token).ConfigureAwait(false);
            try
            {
                return await RestoreWorktreeCoreAsync(dockId, trigger, reactivate, token).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        /// <inheritdoc />
        public async Task RepairAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(dockId)) throw new ArgumentNullException(nameof(dockId));

            Dock? dock = !String.IsNullOrEmpty(tenantId)
                ? await _Database.Docks.ReadAsync(tenantId, dockId, token).ConfigureAwait(false)
                : await _Database.Docks.ReadAsync(dockId, token).ConfigureAwait(false);
            if (dock == null) throw new KeyNotFoundException("Dock not found: " + dockId);

            if (!String.IsNullOrEmpty(dock.WorktreePath))
            {
                IGitService git = DockHostResolver.IsHarborDock(dock) && Hosts != null ? Hosts.ForDock(dock).Git : _Git;
                await git.RepairWorktreeAsync(dock.WorktreePath, token).ConfigureAwait(false);
                _Logging.Info(_Header + "repaired dock " + dockId);
            }
        }

        /// <inheritdoc />
        public async Task<DockRemovalResult> UnstickAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(dockId)) throw new ArgumentNullException(nameof(dockId));

            Dock? dock = !String.IsNullOrEmpty(tenantId)
                ? await _Database.Docks.ReadAsync(tenantId, dockId, token).ConfigureAwait(false)
                : await _Database.Docks.ReadAsync(dockId, token).ConfigureAwait(false);
            if (dock == null) throw new KeyNotFoundException("Dock not found: " + dockId);

            List<Mission> missions = await _Database.Missions.EnumerateByVesselAsync(dock.VesselId, token).ConfigureAwait(false);
            if (missions.Any(m => m.DockId == dock.Id && (m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying)))
                throw new InvalidOperationException("Dock is owned by an active mission. Stop or cancel that mission before unsticking its dock.");

            // The lease refuses only a release without a reason.
            DockRemovalResult removal = await ReleaseAsync(dockId, tenantId, "operator unstick", nameof(UnstickAsync), token).ConfigureAwait(false)
                ?? new DockRemovalResult(DockRemovalOutcomeEnum.Refused, "the dock still holds unlanded work.");
            _Logging.Info(_Header + "unstuck dock " + dockId + (removal.Outcome == DockRemovalOutcomeEnum.Removed ? "" : "; its worktree is not removed yet"));
            return removal;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(dockId)) throw new ArgumentNullException(nameof(dockId));
            SemaphoreSlim gate = await EnterReleaseAsync(dockId, token).ConfigureAwait(false);
            try
            {
                Dock dock = await ReadDockAsync(dockId, tenantId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Dock not found: " + dockId);

                // Block deletion if an active mission is using this dock
                if (dock.Active && !String.IsNullOrEmpty(dock.CaptainId))
                {
                    _Logging.Warn(_Header + "cannot delete dock " + dockId + " -- it is active with captain " + dock.CaptainId);
                    return false;
                }

                DockRemovalResult removal = await RequestRemovalAsync(dock, "deleted by a person", null, token).ConfigureAwait(false);
                if (removal.Outcome != DockRemovalOutcomeEnum.Removed) throw StillPending(dock, removal);
                await DeleteRecordAsync(dock, tenantId, token).ConfigureAwait(false);
                _Logging.Info(_Header + "deleted dock " + dockId);
                return true;
            }
            finally
            {
                gate.Release();
            }
        }

        /// <inheritdoc />
        public async Task PurgeAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(dockId)) throw new ArgumentNullException(nameof(dockId));
            SemaphoreSlim gate = await EnterReleaseAsync(dockId, token).ConfigureAwait(false);
            try
            {
                Dock dock = await ReadDockAsync(dockId, tenantId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Dock not found: " + dockId);
                DockRemovalResult removal = await RequestRemovalAsync(dock, "purged by a person", null, token).ConfigureAwait(false);
                if (removal.Outcome != DockRemovalOutcomeEnum.Removed)
                {
                    // A Harbor that is no longer registered can never confirm anything, and its record would stay for good.
                    if (!DockHostResolver.IsHarborDock(dock) || await _Database.Harbors.ReadAsync(dock.HarborId!, token).ConfigureAwait(false) != null)
                        throw StillPending(dock, removal);
                    _Logging.Warn(_Header + "purging the record of dock " + dockId + ": its Harbor " + dock.HarborId + " is no longer registered, so its worktree " + dock.WorktreePath + " may still be on that host");
                }

                await DeleteRecordAsync(dock, tenantId, token).ConfigureAwait(false);
                _Logging.Info(_Header + "purged dock " + dockId + " (force)");
            }
            finally
            {
                gate.Release();
            }
        }

        #endregion

        #region Private-Methods

        // Where a vessel that was never cloned gets its clone. The folder of its name belongs to another vessel when that
        // one was cloned there before it was renamed, or has the same name in another tenant; two repositories never share
        // a clone.
        private async Task<string> NewClonePathAsync(Vessel vessel, CancellationToken token)
        {
            string byName = Path.Combine(_Settings.ReposDirectory, vessel.Name + ".git");
            string fullPath = Path.GetFullPath(byName);
            List<Vessel> vessels = await _Database.Vessels.EnumerateAsync(token).ConfigureAwait(false);
            bool taken = vessels.Any(v => v.Id != vessel.Id
                && (String.Equals(v.Name, vessel.Name, StringComparison.OrdinalIgnoreCase)
                    || (!String.IsNullOrEmpty(v.LocalPath) && String.Equals(Path.GetFullPath(v.LocalPath), fullPath, StringComparison.OrdinalIgnoreCase))));
            return taken ? Path.Combine(_Settings.ReposDirectory, vessel.Name + "-" + vessel.Id + ".git") : byName;
        }

        private async Task<bool> IsCleanAsync(string worktreePath, CancellationToken token)
        {
            try
            {
                return (await _Git.GetWorkingTreeStatusAsync(worktreePath, token).ConfigureAwait(false)).IsClean;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is TimeoutException)
            {
                return false;
            }
        }

        private static bool RecentlyPrepared(string key)
            => _RecentPreparations.TryGetValue(key, out DateTime prepared) && DateTime.UtcNow - prepared < _PreparationReuse;

        private async Task<DockLeaseState> ReadLeaseAsync(Dock dock, CancellationToken token)
        {
            DockLeaseState lease = new DockLeaseState();
            if (String.IsNullOrEmpty(dock.VesselId)) return lease;

            List<MissionSummary> summaries = await _Database.Missions.EnumerateSummariesByVesselAsync(dock.VesselId, token).ConfigureAwait(false);
            foreach (MissionSummary summary in summaries)
            {
                if (String.Equals(summary.DockId, dock.Id, StringComparison.Ordinal)) lease.Missions.Add(summary);
            }
            lease.Missions.Sort((a, b) => b.LastUpdateUtc.CompareTo(a.LastUpdateUtc));
            lease.HoldingMission = lease.Missions.FirstOrDefault(m => DockLeaseState.IsLeaseStatus(m.Status));
            if (lease.HoldingMission != null || lease.Missions.Count == 0) return lease;

            HashSet<string> missionIds = new HashSet<string>(lease.Missions.Select(m => m.Id), StringComparer.Ordinal);
            foreach (MergeStatusEnum status in new[] { MergeStatusEnum.Queued, MergeStatusEnum.Testing })
            {
                List<MergeEntry> entries = await _Database.MergeEntries.EnumerateByStatusAsync(status, token).ConfigureAwait(false);
                MergeEntry? holding = entries.FirstOrDefault(e => !String.IsNullOrEmpty(e.MissionId) && missionIds.Contains(e.MissionId));
                if (holding != null)
                {
                    lease.HoldingEntry = holding;
                    break;
                }
            }
            return lease;
        }

        private async Task EmitReclaimEventAsync(string eventType, string message, Dock dock, DockLeaseState lease, string caller, string? forceReason, bool refused, CancellationToken token)
        {
            MissionSummary? primary = lease.PrimaryMission;
            DockReclaimRecord record = new DockReclaimRecord
            {
                DockId = dock.Id,
                VesselId = dock.VesselId,
                HarborId = dock.HarborId,
                WorktreePath = dock.WorktreePath,
                BranchName = dock.BranchName,
                MissionId = primary?.Id,
                MissionStatus = primary?.Status.ToString(),
                Caller = caller,
                ForceReason = String.IsNullOrWhiteSpace(forceReason) ? null : forceReason,
                LeaseHolder = lease.IsHeld ? lease.Describe() : null,
                Refused = refused
            };

            try
            {
                ArmadaEvent evt = new ArmadaEvent(eventType, message);
                evt.EntityType = "dock";
                evt.EntityId = dock.Id;
                evt.TenantId = dock.TenantId;
                evt.UserId = dock.UserId;
                evt.VesselId = dock.VesselId;
                evt.CaptainId = dock.CaptainId;
                evt.MissionId = primary?.Id;
                evt.VoyageId = primary?.VoyageId;
                evt.Payload = JsonSerializer.Serialize(record);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not record " + eventType + " for dock " + dock.Id + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Whether a legacy path has been reassigned to a different active dock.
        /// </summary>
        private async Task<bool> HasOtherActivePathOwnerAsync(Dock dock, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(dock.WorktreePath)) return false;
            foreach (Dock other in await _Database.Docks.EnumerateAsync(token).ConfigureAwait(false))
            {
                if (other.Id != dock.Id && other.Active && other.HarborId == dock.HarborId
                    && String.Equals(other.WorktreePath?.TrimEnd('/', '\\'), dock.WorktreePath.TrimEnd('/', '\\'), StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static SemaphoreSlim ReleaseLock(string dockId) => _ReleaseLocks.GetOrAdd(dockId, _ => new SemaphoreSlim(1, 1));

        private static async Task<SemaphoreSlim> EnterReleaseAsync(string dockId, CancellationToken token)
        {
            SemaphoreSlim gate = ReleaseLock(dockId);
            await gate.WaitAsync(token).ConfigureAwait(false);
            return gate;
        }

        private async Task<Dock?> ReadDockAsync(string dockId, string? tenantId, CancellationToken token)
        {
            return !String.IsNullOrEmpty(tenantId)
                ? await _Database.Docks.ReadAsync(tenantId, dockId, token).ConfigureAwait(false)
                : await _Database.Docks.ReadAsync(dockId, token).ConfigureAwait(false);
        }

        // LastUpdateUtc is the time of the last attempt: nothing else writes a dock that is being released.
        private bool IsRetryDue(Dock dock)
        {
            if (DockHostResolver.IsHarborDock(dock))
            {
                HarborConnectionManager? harbors = Hosts?.Harbors;
                if (harbors == null || !harbors.IsConnected(dock.HarborId!)) return false;
                if (harbors.GetLinkedSinceUtc(dock.HarborId!) > dock.LastUpdateUtc) return true;
            }

            TimeSpan wait = _ReclaimBackoff[Math.Clamp(dock.ReclaimAttempts - 1, 0, _ReclaimBackoff.Length - 1)];
            return UtcNow() >= dock.LastUpdateUtc + wait;
        }

        // Null when the lease refuses the release. A dock that is not recorded or already inactive counts as removed.
        private async Task<DockRemovalResult?> ReleaseAsync(string dockId, string? tenantId, string? forceReason, string caller, CancellationToken token)
        {
            SemaphoreSlim gate = await EnterReleaseAsync(dockId, token).ConfigureAwait(false);
            try
            {
                Dock? dock = await ReadDockAsync(dockId, tenantId, token).ConfigureAwait(false);
                if (dock == null) return new DockRemovalResult(DockRemovalOutcomeEnum.Removed);

                // Idempotency guard: an inactive dock was already released. MissionService (background finalizer) and
                // ArmadaServer (HandleMissionCompleteAsync) both reclaim the same dock.
                if (!dock.Active)
                {
                    _Logging.Debug(_Header + "dock " + dockId + " already reclaimed (Active=false) -- skipping");
                    return new DockRemovalResult(DockRemovalOutcomeEnum.Removed);
                }

                return await TryReleaseAsync(dock, forceReason, String.IsNullOrWhiteSpace(caller) ? "unknown" : caller, null, token).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        // Null when the lease refuses the release. The timeout is set on a retry and null when a caller asks.
        private async Task<DockRemovalResult?> TryReleaseAsync(Dock dock, string? forceReason, string caller, int? retryTimeoutMs, CancellationToken token)
        {
            bool pending = dock.State == DockStateEnum.Reclaiming;
            string? reason = !String.IsNullOrWhiteSpace(forceReason) ? forceReason : pending ? dock.ReclaimReason : null;
            DockLeaseState lease = await ReadLeaseAsync(dock, token).ConfigureAwait(false);

            MissionSummary? running = retryTimeoutMs == null ? null : lease.Missions.FirstOrDefault(m => _RunningStatuses.Contains(m.Status));
            if (running != null)
                return await KeepPendingAsync(dock, new DockRemovalResult(DockRemovalOutcomeEnum.Refused, "mission " + running.Id + " (" + running.Status + ") still uses it"), token).ConfigureAwait(false);

            // One lease check for every reclaim path: work that has not landed (or is waiting on review, a pull request,
            // a landing retry or the merge queue) keeps its worktree unless the caller says explicitly why it may go.
            if (lease.IsHeld && String.IsNullOrWhiteSpace(reason))
            {
                _Logging.Warn(_Header + "refusing to reclaim dock " + dock.Id + " for " + caller + ": " + lease.Describe()
                    + "; its worktree " + dock.WorktreePath + " is kept");
                if (pending) await WithdrawReleaseAsync(dock, token).ConfigureAwait(false);
                await EmitReclaimEventAsync("dock.reclaim_refused", "Kept dock " + dock.Id + " (" + lease.Describe() + "); reclaim requested by " + caller,
                    dock, lease, caller, null, true, token).ConfigureAwait(false);
                return null;
            }

            DockRemovalResult removal = await RequestRemovalAsync(dock, reason, retryTimeoutMs, token).ConfigureAwait(false);
            if (removal.Outcome != DockRemovalOutcomeEnum.Removed) return removal;

            // Inactive from here on, so DataExpiryService can purge the record
            TryDeleteDockStartCommitFile(dock.Id);
            ClearRelease(dock);
            dock.Active = false;
            dock.CaptainId = null;
            await _Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);
            _ReleaseLocks.TryRemove(dock.Id, out SemaphoreSlim? _);
            ArmadaMetrics.DocksReclaimed.Add(1);

            MissionSummary? primary = lease.PrimaryMission;
            string mission = primary != null ? " (mission " + primary.Id + " " + primary.Status + ")" : "";
            _Logging.Info(_Header + "dock " + dock.Id + " reclaimed by " + caller + mission + (String.IsNullOrWhiteSpace(reason) ? "" : "; forced: " + reason));
            await EmitReclaimEventAsync("dock.reclaimed", "Reclaimed dock " + dock.Id + " for " + caller + mission,
                dock, lease, caller, reason, false, token).ConfigureAwait(false);
            ReleaseConfirmed?.Invoke();
            return removal;
        }

        // Stores the request before it asks the host: a process that ends in between, or a host that does not answer, leaves a
        // dock that the sweep picks up again. Only the caller makes a removed dock inactive or deletes it.
        private async Task<DockRemovalResult> RequestRemovalAsync(Dock dock, string? reason, int? retryTimeoutMs, CancellationToken token)
        {
            if (await HasOtherActivePathOwnerAsync(dock, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "retiring stale dock " + dock.Id + " without removing the worktree owned by another active dock");
                return new DockRemovalResult(DockRemovalOutcomeEnum.Removed);
            }

            if (!dock.Active || dock.State != DockStateEnum.Reclaiming) ClearRelease(dock);
            dock.Active = true;
            dock.State = DockStateEnum.Reclaiming;
            dock.CaptainId = null;
            dock.ReclaimRequestedUtc ??= DateTime.UtcNow;
            dock.ReclaimReason = String.IsNullOrWhiteSpace(reason) ? null : reason;
            await _Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);

            DockRemovalResult removal = DockHostResolver.IsHarborDock(dock)
                ? await RemoveHarborDockAsync(dock, retryTimeoutMs, token).ConfigureAwait(false)
                : await RemoveLocalDockAsync(dock, token).ConfigureAwait(false);
            return removal.Outcome == DockRemovalOutcomeEnum.Removed ? removal : await KeepPendingAsync(dock, removal, token).ConfigureAwait(false);
        }

        private async Task<DockRemovalResult> KeepPendingAsync(Dock dock, DockRemovalResult removal, CancellationToken token)
        {
            dock.ReclaimAttempts++;
            dock.ReclaimLastError = removal.Message;
            await _Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);
            _Logging.Warn(_Header + "dock " + dock.Id + " is not released yet, attempt " + dock.ReclaimAttempts + " (" + removal.Outcome + "): " + removal.Message
                + "; its worktree " + dock.WorktreePath + " is tried again");
            return removal;
        }

        private async Task WithdrawReleaseAsync(Dock dock, CancellationToken token)
        {
            ClearRelease(dock);
            await _Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);
        }

        private static void ClearRelease(Dock dock)
        {
            dock.State = DockStateEnum.Available;
            dock.ReclaimRequestedUtc = null;
            dock.ReclaimReason = null;
            dock.ReclaimAttempts = 0;
            dock.ReclaimLastError = null;
        }

        private async Task DeleteRecordAsync(Dock dock, string? tenantId, CancellationToken token)
        {
            TryDeleteDockStartCommitFile(dock.Id);
            if (!String.IsNullOrEmpty(tenantId)) await _Database.Docks.DeleteAsync(tenantId, dock.Id, token).ConfigureAwait(false);
            else await _Database.Docks.DeleteAsync(dock.Id, token).ConfigureAwait(false);
            _ReleaseLocks.TryRemove(dock.Id, out SemaphoreSlim? _);
            ReleaseConfirmed?.Invoke();
        }

        private static DockReleasePendingException StillPending(Dock dock, DockRemovalResult removal)
        {
            return new DockReleasePendingException(dock.Id, "Dock " + dock.Id + " is not deleted yet, because its worktree " + dock.WorktreePath
                + " is not confirmed removed: " + removal.Message + " Armada keeps trying to remove it. Delete the dock again when it is released.");
        }

        private async Task<DockRestoreResult> RestoreWorktreeCoreAsync(string dockId, string trigger, bool reactivate, CancellationToken token)
        {
            Dock? dock = await _Database.Docks.ReadAsync(dockId, token).ConfigureAwait(false);
            if (dock == null) return DockRestoreResult.Failed(dockId, "dock " + dockId + " is not recorded");
            bool releasing = dock.Active && dock.State == DockStateEnum.Reclaiming;
            if (releasing && !reactivate) return DockRestoreResult.Failed(dockId, "dock " + dockId + " is being released");
            if (!dock.Active && !reactivate) return DockRestoreResult.Failed(dockId, "dock " + dockId + " was reclaimed");
            if (String.IsNullOrEmpty(dock.WorktreePath) || String.IsNullOrEmpty(dock.BranchName))
                return DockRestoreResult.Failed(dockId, "dock " + dockId + " has no recorded worktree path or branch");

            DockRestoreResult result = new DockRestoreResult
            {
                DockId = dock.Id,
                HarborId = dock.HarborId,
                WorktreePath = dock.WorktreePath,
                BranchName = dock.BranchName,
                Trigger = trigger
            };

            bool harborDock = DockHostResolver.IsHarborDock(dock);
            IGitService git;
            string? repository;
            string baseBranch = "main";
            Vessel? vessel = await _Database.Vessels.ReadAsync(dock.VesselId, token).ConfigureAwait(false);
            if (vessel != null && !String.IsNullOrEmpty(vessel.DefaultBranch)) baseBranch = vessel.DefaultBranch;
            if (harborDock)
            {
                if (Hosts == null)
                {
                    result.Reason = "dock " + dock.Id + " is on Harbor " + dock.HarborId + ", but Harbor delegation is not available";
                    return result;
                }
                git = Hosts.ForDock(dock).Git;
                repository = dock.RepositoryPath;
            }
            else
            {
                git = _Git;
                repository = !String.IsNullOrEmpty(dock.RepositoryPath) ? dock.RepositoryPath : vessel?.LocalPath;
            }

            result.RepositoryPath = repository;
            if (String.IsNullOrEmpty(repository))
            {
                result.Reason = "the repository for dock " + dock.Id + " is unknown";
                return result;
            }

            try
            {
                bool? exists = await WorktreeExistsAsync(dock, token).ConfigureAwait(false);
                if (exists == true)
                {
                    if (releasing) await WithdrawReleaseAsync(dock, token).ConfigureAwait(false);
                    result.Restored = true;
                    result.HeadCommit = await git.GetHeadCommitHashAsync(dock.WorktreePath, token).ConfigureAwait(false);
                    return result;
                }

                // Never let worktree creation invent a fresh branch from the base: the branch is the work.
                if (!await git.BranchExistsAsync(repository, dock.BranchName, token).ConfigureAwait(false))
                {
                    result.Reason = "branch '" + dock.BranchName + "' is not in " + repository;
                    return result;
                }

                // The vanished directory is usually still registered as a worktree; clear that before adding it again.
                try { await git.PruneWorktreesAsync(repository, token).ConfigureAwait(false); }
                catch (Exception pruneEx) when (pruneEx is not OperationCanceledException)
                {
                    _Logging.Debug(_Header + "could not prune worktrees in " + repository + " before restoring dock " + dock.Id + ": " + pruneEx.Message);
                }

                await git.CreateWorktreeAsync(repository, dock.WorktreePath, dock.BranchName, baseBranch, token).ConfigureAwait(false);
                result.HeadCommit = await git.GetHeadCommitHashAsync(dock.WorktreePath, token).ConfigureAwait(false);
                result.Restored = true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not restore dock " + dock.Id + " at " + dock.WorktreePath + ": " + ex.Message);
                result.Reason = ex.Message;
                return result;
            }

            if (releasing) await WithdrawReleaseAsync(dock, token).ConfigureAwait(false);
            if (!dock.Active)
            {
                dock.Active = true;
                dock.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);
            }

            DockLeaseState lease = await ReadLeaseAsync(dock, token).ConfigureAwait(false);
            _Logging.Warn(_Header + "restored missing worktree of dock " + dock.Id + " at " + dock.WorktreePath + " from branch " + dock.BranchName + " (" + trigger + ")");
            try
            {
                ArmadaEvent evt = new ArmadaEvent("dock.repaired", "Recreated the missing worktree of dock " + dock.Id + " from branch " + dock.BranchName + " (" + trigger + ")");
                evt.EntityType = "dock";
                evt.EntityId = dock.Id;
                evt.TenantId = dock.TenantId;
                evt.UserId = dock.UserId;
                evt.VesselId = dock.VesselId;
                evt.MissionId = lease.PrimaryMission?.Id;
                evt.Payload = JsonSerializer.Serialize(result);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not record dock.repaired for " + dock.Id + ": " + ex.Message);
            }

            return result;
        }

        private async Task<DockRemovalResult> RemoveHarborDockAsync(Dock dock, int? retryTimeoutMs, CancellationToken token)
        {
            HarborConnectionManager? harbors = Hosts?.Harbors;
            if (harbors == null) return new DockRemovalResult(DockRemovalOutcomeEnum.NotConnected, "Harbor " + dock.HarborId + " is not connected: Harbor delegation is not available on this Admiral.");
            Vessel? vessel = await _Database.Vessels.ReadAsync(dock.VesselId, token).ConfigureAwait(false);
            HarborDockClient client = new HarborDockClient(harbors);
            if (retryTimeoutMs.HasValue) client.ReclaimTimeoutMs = retryTimeoutMs.Value;
            return await client.RemoveAsync(dock, vessel, token).ConfigureAwait(false);
        }

        private async Task<DockRemovalResult> RemoveLocalDockAsync(Dock dock, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath)) return new DockRemovalResult(DockRemovalOutcomeEnum.Removed);
            Vessel? vessel = await _Database.Vessels.ReadAsync(dock.VesselId, token).ConfigureAwait(false);
            string? repository = vessel?.LocalPath;
            string? error = null;
            try
            {
                if (!String.IsNullOrEmpty(repository) && await _Git.IsWorktreeRegisteredAsync(repository, dock.WorktreePath, token).ConfigureAwait(false))
                    await _Git.RemoveWorktreeAsync(dock.WorktreePath, token).ConfigureAwait(false);
                else
                    _Logging.Debug(_Header + "dock " + dock.Id + " worktree " + dock.WorktreePath + " is not registered -- removing directory directly");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "error removing worktree for dock " + dock.Id + ": " + ex.ToString());
                error = ex.Message;
            }

            // Ensure the directory is actually removed -- on Windows, file handles
            // from the just-exited agent process can linger and block deletion.
            await ForceRemoveDirectoryAsync(dock.WorktreePath, token).ConfigureAwait(false);
            if (Directory.Exists(dock.WorktreePath))
                return new DockRemovalResult(DockRemovalOutcomeEnum.Failed, "the folder could not be removed (a file in it may still be open)" + (error == null ? "." : ": " + error));
            if (error == null || String.IsNullOrEmpty(repository)) return new DockRemovalResult(DockRemovalOutcomeEnum.Removed);

            // git failed but the folder is gone. Its registration still holds the branch until it is pruned.
            try { await _Git.PruneWorktreesAsync(repository, token).ConfigureAwait(false); }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not prune worktrees in " + repository + ": " + ex.Message);
            }

            return await _Git.IsWorktreeRegisteredAsync(repository, dock.WorktreePath, token).ConfigureAwait(false)
                ? new DockRemovalResult(DockRemovalOutcomeEnum.Failed, "git still has the worktree registered, which holds its branch: " + error)
                : new DockRemovalResult(DockRemovalOutcomeEnum.Removed);
        }

        private async Task PersistDockStartCommitAsync(string dockId, string headCommit, CancellationToken token)
        {
            string metadataDirectory = Path.Combine(_Settings.LogDirectory, "docks");
            Directory.CreateDirectory(metadataDirectory);
            await File.WriteAllTextAsync(Path.Combine(metadataDirectory, dockId + ".start"), headCommit + "\n", token).ConfigureAwait(false);
        }

        private void TryDeleteDockStartCommitFile(string dockId)
        {
            if (String.IsNullOrEmpty(dockId))
            {
                return;
            }

            try
            {
                string metadataPath = Path.Combine(_Settings.LogDirectory, "docks", dockId + ".start");
                if (File.Exists(metadataPath))
                {
                    File.Delete(metadataPath);
                }
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not remove dock start commit metadata for " + dockId + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Forcefully remove a directory with retry logic to handle locked files.
        /// On Windows, file handles from recently-exited processes can linger and
        /// cause Directory.Delete to fail. This method retries with increasing delays
        /// to give the OS time to release handles.
        /// </summary>
        /// <summary>
        /// Seed an empty bare repo with an initial commit containing a README.md.
        /// Uses a temporary clone to create the commit, then pushes to both the bare repo and the remote.
        /// </summary>
        private async Task SeedEmptyRepoAsync(Vessel vessel, string repoPath, CancellationToken token)
        {
            string tempPath = Path.Combine(Path.GetTempPath(), "armada_init_" + Guid.NewGuid().ToString("N"));
            try
            {
                // Use git init (not clone) because cloning an empty repo creates a broken state.
                Directory.CreateDirectory(tempPath);
                await RunGitInDirAsync(tempPath, token, "init").ConfigureAwait(false);
                await RunGitInDirAsync(tempPath, token, "checkout", "-b", vessel.DefaultBranch).ConfigureAwait(false);

                // Create README.md
                string readmePath = Path.Combine(tempPath, "README.md");
                await File.WriteAllTextAsync(readmePath, "# " + vessel.Name + "\n", token).ConfigureAwait(false);

                // Commit
                await RunGitInDirAsync(tempPath, token, "add", "README.md").ConfigureAwait(false);
                await RunGitInDirAsync(tempPath, token, "commit", "-m", "Initial commit").ConfigureAwait(false);

                // Push to the remote
                if (!String.IsNullOrEmpty(vessel.RepoUrl))
                {
                    await RunGitInDirAsync(tempPath, token, "remote", "add", "origin", "--", vessel.RepoUrl!).ConfigureAwait(false);
                    await RunGitInDirAsync(tempPath, token, "push", "-u", "origin", "--", vessel.DefaultBranch).ConfigureAwait(false);
                    _Logging.Debug(_Header + "pushed initial commit to remote for " + vessel.Name);
                }

                // Delete the stale bare repo (if it exists) and re-clone fresh
                if (Directory.Exists(repoPath))
                {
                    await ForceRemoveDirectoryAsync(repoPath, token).ConfigureAwait(false);
                }
                await _Git.CloneBareAsync(vessel.RepoUrl ?? tempPath, repoPath, token).ConfigureAwait(false);

                _Logging.Info(_Header + "seeded empty repo for " + vessel.Name + " with initial commit");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "failed to seed empty repo for " + vessel.Name + ": " + ex.ToString());
                // Clean up any debris
                try { if (Directory.Exists(repoPath)) await ForceRemoveDirectoryAsync(repoPath, token).ConfigureAwait(false); }
                catch { }
                throw new InvalidOperationException("Repository " + vessel.Name + " is empty and could not be initialized: " + ex.Message);
            }
            finally
            {
                try { DirectoryRemoval.Delete(tempPath); }
                catch { }
            }
        }

        /// <summary>
        /// Run a git command in a specific directory.
        /// </summary>
        private async Task RunGitInDirAsync(string workDir, CancellationToken token, params string[] argumentList)
        {
            // Arguments are passed one by one, never split from a string: a branch name or repository URL with spaces or
            // a leading '-' stays one argument.
            string arguments = String.Join(" ", argumentList);
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo("git")
            {
                WorkingDirectory = workDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (string argument in argumentList) psi.ArgumentList.Add(argument);
            GitProcessEnvironment.Apply(psi);
            System.Diagnostics.Process? proc = System.Diagnostics.Process.Start(psi);
            if (proc == null) throw new InvalidOperationException("Failed to start git " + arguments);
            await proc.WaitForExitAsync(token).ConfigureAwait(false);
            if (proc.ExitCode != 0)
            {
                string stderr = await proc.StandardError.ReadToEndAsync(token).ConfigureAwait(false);
                throw new InvalidOperationException("git " + arguments + " failed (exit " + proc.ExitCode + "): " + stderr.Trim());
            }
        }

        private async Task ForceRemoveDirectoryAsync(string path, CancellationToken token)
        {
            const int maxAttempts = 5;
            int[] delayMs = { 0, 500, 1000, 2000, 3000 };

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (!Directory.Exists(path)) return;

                if (attempt > 0)
                {
                    _Logging.Debug(_Header + "retry " + attempt + "/" + (maxAttempts - 1) + " removing directory: " + path);
                    await Task.Delay(delayMs[attempt], token).ConfigureAwait(false);
                }

                try
                {
                    DirectoryRemoval.Delete(path);
                }
                catch (Exception ex) when (attempt < maxAttempts - 1)
                {
                    _Logging.Debug(_Header + "directory delete attempt " + (attempt + 1) + " failed for " + path + ": " + ex.Message);
                    continue;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "failed to remove directory after " + maxAttempts + " attempts: " + path + ": " + ex.ToString());
                    return;
                }
            }
        }

        #endregion
    }
}
