namespace Armada.Server
{
    using System.Collections.Concurrent;
    using System.IO;
    using Armada.Core.Services.Secrets;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Handles mission landing orchestration: diff capture, merge/PR flows, voyage completion, and PR reconciliation.
    /// </summary>
    public class MissionLandingHandler
    {
        #region Public-Members

        /// <summary>
        /// Where docks live. A Harbor-hosted dock lands on its Harbor: diff capture, push, pull request, and LocalMerge into
        /// the user's checkout there all run through the Harbor. Without it every dock lands on this machine.
        /// </summary>
        public DockHostResolver? DockHosts { get; set; } = null;

        /// <summary>
        /// Looks in commits for the values of secrets before they are pushed or merged (AG-11.4). Without the Admiral's providers it
        /// holds every push of work that was given a secret.
        /// </summary>
        public Armada.Core.Services.Secrets.CommitSecretCheck CommitSecrets
        {
            get => _CommitSecrets;
            set => _CommitSecrets = value ?? throw new ArgumentNullException(nameof(CommitSecrets));
        }

        /// <summary>
        /// Landings that wait for someone who may allow them.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public HeldLandings HeldLandings
        {
            get => _HeldLandings;
            set => _HeldLandings = value ?? throw new ArgumentNullException(nameof(HeldLandings));
        }

        #endregion

        /// <summary>Optional executor override for local landing checks.</summary>
        public IHostCommandExecutor? LocalVerificationCommands { get; set; }

        /// <summary>
        /// Black box capture for landing failures, or null.
        /// </summary>
        public IBlackBoxCapture? BlackBox { get; set; } = null;

        /// <summary>
        /// Mission status transitions (RS-3.5); the server replaces this with the instance shared across services.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        #region Private-Members

        private string _Header = "[MissionLanding] ";
        private LoggingModule _Logging;
        private DatabaseDriver _Database;
        private readonly LandingHolds _LandingHolds;
        private HeldLandings _HeldLandings;
        private ArmadaSettings _Settings;
        private IGitService _Git;
        private IMergeQueueService _MergeQueue;
        private IMessageTemplateService _TemplateService;
        private IPromptTemplateService? _PromptTemplateService;
        private IDockService _Docks;
        private ArmadaWebSocketHub? _WebSocketHub;

        private Armada.Core.Services.Secrets.CommitSecretCheck _CommitSecrets;

        /// <summary>
        /// Landing semaphores by landing target (<see cref="LandingLockKey"/>), so landings into one branch of one
        /// repository never run at once, even from different vessels on a shared clone.
        /// </summary>
        private readonly ConcurrentDictionary<string, int> _Landing = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        private ConcurrentDictionary<string, SemaphoreSlim> _VesselMergeLocks = new ConcurrentDictionary<string, SemaphoreSlim>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="git">Git service.</param>
        /// <param name="mergeQueue">Merge queue service.</param>
        /// <param name="templateService">Message template service.</param>
        /// <param name="promptTemplateService">Prompt template service (optional).</param>
        /// <param name="docks">Dock service.</param>
        /// <param name="webSocketHub">WebSocket hub (nullable).</param>
        public MissionLandingHandler(
            LoggingModule logging,
            DatabaseDriver database,
            ArmadaSettings settings,
            IGitService git,
            IMergeQueueService mergeQueue,
            IMessageTemplateService templateService,
            IPromptTemplateService? promptTemplateService,
            IDockService docks,
            ArmadaWebSocketHub? webSocketHub)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _LandingHolds = new LandingHolds(_Database, logging);
            Transitions = new MissionTransitions(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _HeldLandings = new HeldLandings(_Database, logging, _Settings);
            _CommitSecrets = new Armada.Core.Services.Secrets.CommitSecretCheck(_Database, _Logging, null, null);
            _Git = git ?? throw new ArgumentNullException(nameof(git));
            _MergeQueue = mergeQueue ?? throw new ArgumentNullException(nameof(mergeQueue));
            _TemplateService = templateService ?? throw new ArgumentNullException(nameof(templateService));
            _PromptTemplateService = promptTemplateService;
            _Docks = docks ?? throw new ArgumentNullException(nameof(docks));
            _WebSocketHub = webSocketHub;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set or update the WebSocket hub reference (created after this handler).
        /// </summary>
        public void SetWebSocketHub(ArmadaWebSocketHub? hub)
        {
            _WebSocketHub = hub;
        }

        /// <summary>
        /// Capture diff and commit hash for a mission before worktree reclamation.
        /// </summary>
        public async Task HandleCaptureDiffAsync(Mission mission, Dock dock)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath) || String.IsNullOrEmpty(dock.BranchName))
                return;

            _Logging.Debug(_Header + "capturing diff for mission " + mission.Id + " before worktree reclamation");
            IGitService git = GitFor(dock);

            // Capture diff and persist to database + file
            string baseBranch = "main";
            try
            {
                if (!String.IsNullOrEmpty(mission.VesselId))
                {
                    Vessel? diffVessel = await _Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);
                    if (diffVessel != null) baseBranch = diffVessel.DefaultBranch;
                }

                // Built on work that has not landed: its own change is what it added to that.
                Mission? parent = await new HeldLandingTree(_Database).FindUnlandedParentAsync(mission).ConfigureAwait(false);
                if (parent != null) baseBranch = parent.BranchName!;

                string diff = DeliveredSecrets.Redact(await git.DiffAsync(dock.WorktreePath, baseBranch).ConfigureAwait(false) ?? "", RedactionStreamEnum.Handoff);
                if (!String.IsNullOrEmpty(diff))
                {
                    // Persist to database so it survives worktree reclamation
                    mission.DiffSnapshot = diff;
                    await _Database.Missions.UpdateAsync(mission).ConfigureAwait(false);
                    _Logging.Debug(_Header + "persisted diff snapshot to database for mission " + mission.Id + " (" + diff.Length + " chars)");

                    // Also save to file for backwards compatibility
                    string diffDir = Path.Combine(_Settings.LogDirectory, "diffs");
                    Directory.CreateDirectory(diffDir);
                    string diffPath = Path.Combine(diffDir, mission.Id + ".diff");
                    await File.WriteAllTextAsync(diffPath, diff).ConfigureAwait(false);
                }
            }
            catch (Exception diffEx)
            {
                _Logging.Debug(_Header + "could not capture diff for mission " + mission.Id + ": " + diffEx.Message);
            }

            // Capture the HEAD commit hash before any merge/reclaim
            try
            {
                string? commitHash = await git.GetHeadCommitHashAsync(dock.WorktreePath).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(commitHash))
                {
                    mission.CommitHash = commitHash;
                    await _Database.Missions.UpdateAsync(mission).ConfigureAwait(false);
                    _Logging.Debug(_Header + "captured commit hash " + commitHash + " for mission " + mission.Id);
                }
            }
            catch (Exception commitEx)
            {
                _Logging.Debug(_Header + "could not capture commit hash for mission " + mission.Id + ": " + commitEx.Message);
            }
        }

        /// <summary>
        /// Handle the full mission landing orchestration: resolve landing mode, merge/PR/enqueue, transition status, broadcast, and reclaim dock.
        /// </summary>
        public async Task HandleMissionCompleteAsync(Mission mission, Dock dock)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath) || String.IsNullOrEmpty(dock.BranchName))
                return;

            await LineageTrace.EnsureAsync(_Database, mission.LineageId).ConfigureAwait(false);
            using LineageSpan span = LineageTrace.Enter(LineageTrace.LandingSpan, RunWork.Of(mission));
            _Landing.AddOrUpdate(mission.Id, 1, (_, count) => count + 1);
            try
            {
                await LandAsync(mission, dock).ConfigureAwait(false);
            }
            finally
            {
                if (_Landing.AddOrUpdate(mission.Id, 0, (_, count) => count - 1) <= 0) _Landing.TryRemove(new KeyValuePair<string, int>(mission.Id, 0));
            }

            MissionStatusEnum? now = (await _Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false))?.Status;
            span.End(now.HasValue ? TelemetryLabel.Name(now.Value) : TelemetryLabel.Other, now == MissionStatusEnum.LandingFailed);
        }

        /// <summary>
        /// Whether a landing of the mission runs now, or waits for another landing on the same target.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>True while it runs.</returns>
        public bool IsLanding(string missionId)
        {
            return !String.IsNullOrEmpty(missionId) && _Landing.TryGetValue(missionId, out int count) && count > 0;
        }

        private async Task LandAsync(Mission mission, Dock dock)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath) || String.IsNullOrEmpty(dock.BranchName)) return;
            _Logging.Debug(_Header + "handling landing for mission " + mission.Id);

            // Look up the vessel and voyage for settings resolution
            Vessel? vessel = null;
            if (!String.IsNullOrEmpty(mission.VesselId))
            {
                vessel = await _Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);
            }

            Voyage? voyage = null;
            if (!String.IsNullOrEmpty(mission.VoyageId))
            {
                voyage = await _Database.Voyages.ReadAsync(mission.VoyageId).ConfigureAwait(false);
            }

            // Resolve landing mode: voyage > vessel > global > MergeAndPush
            LandingModeEnum resolvedLandingMode = EffectiveLanding.Configured(voyage, vessel, _Settings);

            // LocalMerge merges without pushing; MergeAndPush merges and then pushes the working directory
            bool effectivePr = resolvedLandingMode == LandingModeEnum.PullRequest;
            bool effectivePush = resolvedLandingMode == LandingModeEnum.MergeAndPush;
            bool effectiveMerge = effectivePr && (voyage?.AutoMergePullRequests ?? _Settings.AutoMergePullRequests);

            bool landingModeIsNone = resolvedLandingMode == LandingModeEnum.None;
            bool landingModeIsMergeQueue = resolvedLandingMode == LandingModeEnum.MergeQueue;

            // Resolve branch cleanup policy: vessel > global setting
            BranchCleanupPolicyEnum cleanupPolicy = vessel?.BranchCleanupPolicy ?? _Settings.BranchCleanupPolicy;

            // Where the mission branch lives and what LocalMerge lands into: for a Harbor-hosted dock, the repository and
            // the user's checkout on that Harbor's host (all git work runs there); otherwise the vessel's bare repository
            // and working directory on this machine.
            bool harborDock = IsHarborDock(dock);
            IGitService git = GitFor(dock);
            string? sourceRepoPath = harborDock ? dock.RepositoryPath : vessel?.LocalPath;
            string? targetWorkDir = harborDock ? dock.CheckoutPath : vessel?.WorkingDirectory;

            // Work that needs somebody's word asks for it now. Behind the lock it would first wait for the landings of others.
            Mission? asking = await _Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
            if (asking != null && asking.Status == MissionStatusEnum.WorkProduced && asking.StartedUtc == mission.StartedUtc && asking.ProcessId == mission.ProcessId
                && await HeldLandings.HoldAsync(asking).ConfigureAwait(false))
                return;

            // Acquire the landing lock of the target: vessels sharing one clone and branch publish to the same ref, so a
            // per-vessel lock let the second of two concurrent landings be rejected as non-fast-forward (R17-3.6).
            string vesselLockKey = LandingLockKey(mission, dock, harborDock, sourceRepoPath, vessel?.DefaultBranch);
            SemaphoreSlim vesselLock = _VesselMergeLocks.GetOrAdd(vesselLockKey, _ => new SemaphoreSlim(1, 1));

            _Logging.Debug(_Header + "acquiring merge lock for vessel " + vesselLockKey + " (mission " + mission.Id + ")");
            await vesselLock.WaitAsync().ConfigureAwait(false);

            DateTime landingVersion = mission.LastUpdateUtc;
            bool landingSucceeded = false;
            bool landingAttempted = false;
            string? landingFailureReason = null;
            // Only a merge conflict git reports is a LandingConflict (FailureKindMapper); everything else is Infra.
            MissionFailureKindEnum landingFailureKind = MissionFailureKindEnum.Infra;
            GitDirtyCheckoutException? dirtyCheckout = null;
            // Black box facts of the failing step, read while the merge lock is held (the target can move after it).
            BlackBoxStepEnum landingStep = BlackBoxStepEnum.Unknown;
            Exception? landingException = null;
            BlackBoxGitFacts landingFacts = new BlackBoxGitFacts { CheckoutPath = targetWorkDir };
            LandingTargetSynchronizationResult syncFacts = new LandingTargetSynchronizationResult();
            bool snapshotEmpty = String.IsNullOrWhiteSpace(mission.DiffSnapshot);
            string? recordedCommit = null;
            // Set when git proved that the target already holds everything the mission has; it is the completion message.
            string? nothingLeftToLand = null;

            try
            {
                _Logging.Debug(_Header + "merge lock acquired for vessel " + vesselLockKey + " (mission " + mission.Id + ")");

                Mission? owner = await _Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                if (owner == null || owner.Status != MissionStatusEnum.WorkProduced || owner.StartedUtc != mission.StartedUtc || owner.ProcessId != mission.ProcessId)
                    return;
                // Work of an employee without the authority to land waits for someone who has it.
                if (await HeldLandings.HoldAsync(owner).ConfigureAwait(false))
                    return;
                // A freeze lets the run submit its work and keeps the landing until the release.
                if (!landingModeIsNone && await _LandingHolds.HoldAsync(owner).ConfigureAwait(false))
                    return;
                landingVersion = owner.LastUpdateUtc;
                // Integrating the target replaces the recorded commit with the dock head, so what the run recorded is kept here.
                recordedCommit = owner.CommitHash;
                // This landing decides under the mode of now: None leaves the work for a person, any other mode is asked to land it.
                await ParkedWork.RecordAsync(_Database, mission.Id, resolvedLandingMode).ConfigureAwait(false);
                bool synchronizationFailed = false;

                // The vessel's branch policy decides before any git runs, for every landing whoever asked for it.
                string? policyRefusal = vessel == null ? null
                    : ProtectedBranchPolicy.RefusalReason(vessel, dock.BranchName, vessel.DefaultBranch, resolvedLandingMode);
                if (policyRefusal != null)
                {
                    synchronizationFailed = true;
                    landingAttempted = true;
                    landingFailureKind = MissionFailureKindEnum.Infra;
                    landingFailureReason = "Landing refused by the vessel's branch policy: " + policyRefusal + " The work is kept on branch " + dock.BranchName + ".";
                }

                // Every landing step below runs git in the dock. A dock whose directory vanished is recreated from its
                // branch on its own host; one that cannot be recreated fails as Infra naming the path and branch, instead
                // of a process-start error being reported as a merge conflict.
                if (!synchronizationFailed && !landingModeIsNone)
                {
                    string? dockProblem = await EnsureLandingDockAsync(mission, dock, landingFacts).ConfigureAwait(false);
                    if (dockProblem != null)
                    {
                        synchronizationFailed = true;
                        landingAttempted = true;
                        landingFailureKind = MissionFailureKindEnum.Infra;
                        landingFailureReason = dockProblem;
                        landingStep = BlackBoxStepEnum.DockMissing;
                    }
                }

                // Every mode that publishes integrates the current target first, under the vessel lock. MergeAndPush pushes
                // from the dock whether or not the vessel has a working directory, so it integrates either way; without
                // that, the second of two missions finishing together was rejected as non-fast-forward (UT-06).
                bool synchronizeTarget = false;
                if (!synchronizationFailed && !landingModeIsNone && vessel != null && (!String.IsNullOrEmpty(targetWorkDir) || effectivePush || effectivePr || landingModeIsMergeQueue))
                {
                    try
                    {
                        synchronizeTarget = await git.BranchExistsAsync(dock.WorktreePath, dock.BranchName).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        synchronizationFailed = true;
                        landingAttempted = true;
                        landingFailureKind = FailureKindMapper.FromLandingException(ex);
                        landingFailureReason = "Current-target integration failed: " + ex.Message;
                        landingStep = BlackBoxStepEnum.TargetIntegration;
                        landingException = ex;
                    }
                }

                if (synchronizeTarget && vessel != null)
                {
                    try
                    {
                        LandingTargetSynchronizationResult synchronized = await LandingTargetSynchronization.SynchronizeAsync(git, dock.WorktreePath, vessel.DefaultBranch, effectivePush ? null : targetWorkDir, syncFacts).ConfigureAwait(false);
                        mission.CommitHash = await git.GetHeadCommitHashAsync(dock.WorktreePath).ConfigureAwait(false);
                        if (effectivePush && !String.IsNullOrEmpty(targetWorkDir))
                            await git.ValidatePublishedAncestryAsync(dock.WorktreePath!, targetWorkDir, vessel.DefaultBranch, mission.CommitHash!).ConfigureAwait(false);
                        mission.LastUpdateUtc = DateTime.UtcNow;
                        if (!await _Database.Missions.TryUpdateIfUnchangedAsync(mission, landingVersion, new[] { MissionStatusEnum.WorkProduced }).ConfigureAwait(false)) return;
                        landingVersion = mission.LastUpdateUtc;
                        if (synchronized.Advanced)
                        {
                            await _Database.Events.CreateAsync(new ArmadaEvent("mission.landing_target_advanced",
                                "Integrated the current target; landing verifies the resulting commit before publishing.")
                            {
                                TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id,
                                MissionId = mission.Id, VesselId = mission.VesselId, VoyageId = mission.VoyageId,
                                Payload = System.Text.Json.JsonSerializer.Serialize(LandingTargetSynchronization.ToAdvancedPayload(synchronized, vessel.DefaultBranch))
                            }).ConfigureAwait(false);
                        }
                    }
                    catch (GitMergeConflictException ex) when (landingModeIsMergeQueue && syncFacts.LocalTargetTip == null)
                    {
                        // The target moved between this branch and its landing. The merge queue is the one owner of a
                        // conflict in this mode: it finds the same one, and sends a plan slice back for rework or records
                        // LandingFailed. Failing here instead lost the rework whenever an earlier slice landed first. The
                        // merge was aborted, so the branch holds the stage's own commit. A conflict with commits that exist
                        // only in the working directory is not the queue's to find and fails below.
                        _Logging.Info(_Header + "mission " + mission.Id + " conflicts with the current " + vessel.DefaultBranch + "; leaving the conflict to the merge queue: " + ex.Message);
                    }
                    catch (Exception ex)
                    {
                        synchronizationFailed = true;
                        landingAttempted = true;
                        landingFailureReason = "Current-target integration failed: " + ex.Message;
                        landingFailureKind = FailureKindMapper.FromLandingException(ex);
                        landingStep = BlackBoxSiteFacts.LandingStepOf(ex, BlackBoxStepEnum.TargetIntegration);
                        landingException = ex;
                    }
                }

                if (!synchronizationFailed && !landingModeIsNone && !landingModeIsMergeQueue)
                {
                    try
                    {
                        WorkflowProfile? profile = vessel == null ? null : await new WorkflowProfileService(_Database, _Logging)
                            .ResolveForVesselAsync(new AuthContext { IsAuthenticated = true, IsAdmin = true, TenantId = vessel.TenantId }, vessel).ConfigureAwait(false);
                        IHostCommandExecutor commands = harborDock ? DockHosts!.ForDock(dock).Commands
                            : LocalVerificationCommands ?? new LocalHostCommandExecutor();
                        Harbor? harbor = harborDock ? await _Database.Harbors.ReadAsync(dock.HarborId!).ConfigureAwait(false) : null;
                        bool windows = harborDock ? FleetActionShellCommandBuilder.IsWindowsPlatform(harbor?.OsPlatform) : OperatingSystem.IsWindows();
                        // A review stage (a Judge trying the code by hand) can leave scratch files in its dock. The commit is
                        // what lands, so untracked files it left are removed; a changed tracked file still refuses landing.
                        // Found in 1.7.0: a Judge's scratch store file failed a correct landing on the GitHub matrix.
                        if (DutyCatalog.For(DutyResolver.Of(mission)).ReviewsOrPlans)
                        {
                            GitWorkingTreeStatus reviewTree = await git.GetWorkingTreeStatusAsync(dock.WorktreePath!).ConfigureAwait(false);
                            if (reviewTree.ModifiedCount == 0 && reviewTree.UntrackedCount > 0)
                            {
                                List<string> scratch = await git.RemoveUntrackedFilesAsync(dock.WorktreePath!).ConfigureAwait(false);
                                if (scratch.Count > 0)
                                {
                                    await _Database.Events.CreateAsync(new ArmadaEvent("mission.review_scratch_removed",
                                        "Removed " + scratch.Count + " untracked file(s) the " + mission.EmployeeName + " stage left in its dock before landing: " + String.Join(", ", scratch.Take(10)))
                                    {
                                        TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id,
                                        MissionId = mission.Id, VesselId = mission.VesselId, VoyageId = mission.VoyageId
                                    }).ConfigureAwait(false);
                                }
                            }
                        }

                        mission.CommitHash = await LandingVerification.VerifyAsync(_Database, git, commands, dock.WorktreePath!, windows,
                            LandingVerification.Commands(profile, vessel), _Settings.StageCheckTimeoutMinutes, mission).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        synchronizationFailed = true;
                        landingAttempted = true;
                        landingFailureKind = MissionFailureKindEnum.Infra;
                        landingFailureReason = "Landing verification refused publication: " + ex.Message;
                        landingStep = BlackBoxStepEnum.Verification;
                        landingException = ex;
                    }
                }

                // The last look before anything leaves: no commit of this work may hold the value of a secret it was given.
                // The merge queue looks itself, at what it pushes.
                if (!synchronizationFailed && !landingModeIsNone && !landingModeIsMergeQueue && vessel != null)
                {
                    string? secretRefusal = null;
                    try
                    {
                        Armada.Core.Services.Secrets.CommitSecretHold? hold = await _CommitSecrets.FindAsync(Armada.Core.Services.Secrets.CommitSecretWork.Of(mission), git, harborDock ? dock.HarborId : null, dock.WorktreePath!,
                            (effectivePr ? null : mission.CommitHash) ?? await git.GetHeadCommitHashAsync(dock.WorktreePath!).ConfigureAwait(false) ?? "", vessel.DefaultBranch, new[] { syncFacts.LocalTargetTip, syncFacts.RemoteTargetTip }).ConfigureAwait(false);
                        secretRefusal = hold?.ToMessage().Text;
                    }
                    catch (Exception ex)
                    {
                        secretRefusal = "Nothing was pushed or merged, because the commits could not be looked through for secrets: " + ex.Message;
                        landingException = ex;
                    }

                    if (secretRefusal != null)
                    {
                        synchronizationFailed = true;
                        landingAttempted = true;
                        // Only a person can replace a key, so no rescue takes this up.
                        landingFailureKind = MissionFailureKindEnum.Boundary;
                        landingFailureReason = secretRefusal;
                        landingStep = BlackBoxStepEnum.BoundaryViolation;
                    }
                }

                Mission? publishOwner = await _Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
                if (publishOwner == null || publishOwner.Status != MissionStatusEnum.WorkProduced || publishOwner.LastUpdateUtc != landingVersion)
                    return;

                if (synchronizationFailed) { /* Record LandingFailed through the common path below. */ }
                else if (effectivePr)
                {
                    // Push + PR flow
                    landingAttempted = true;
                    BlackBoxStepEnum prStep = BlackBoxStepEnum.Push;
                    try
                    {
                        await git.PushBranchAsync(dock.WorktreePath).ConfigureAwait(false);
                        _Logging.Debug(_Header + "pushed branch " + dock.BranchName);
                        prStep = BlackBoxStepEnum.PullRequest;

                        string prBody;
                        if (_PromptTemplateService != null)
                        {
                            Dictionary<string, string> prTemplateParams = new Dictionary<string, string>
                            {
                                ["MissionTitle"] = mission.Title,
                                ["MissionDescription"] = mission.Description ?? ""
                            };
                            string rendered = await _PromptTemplateService.RenderAsync("landing.pr_body", prTemplateParams).ConfigureAwait(false);
                            prBody = !String.IsNullOrEmpty(rendered) ? rendered : "## Mission\n**" + mission.Title + "**\n\n" + (mission.Description ?? "");
                        }
                        else
                        {
                            prBody = "## Mission\n**" + mission.Title + "**\n\n" + (mission.Description ?? "");
                        }

                        // Append PR metadata template
                        Dictionary<string, string> prContext = _TemplateService.BuildContext(mission, null, vessel, voyage, dock);
                        prBody = _TemplateService.RenderPrDescription(_Settings.MessageTemplates, prBody, prContext);

                        string prUrl = await git.CreatePullRequestAsync(
                            dock.WorktreePath,
                            mission.Title,
                            prBody,
                            vessel?.DefaultBranch).ConfigureAwait(false);

                        mission.PrUrl = prUrl;
                        _Logging.Info(_Header + "created PR: " + prUrl);

                        // PR created -- transition to PullRequestOpen (not Complete).
                        // Complete is reserved for when the PR is actually merged.
                        MissionTransitionRequest prOpen = new MissionTransitionRequest { To = MissionStatusEnum.PullRequestOpen, ExpectedLastUpdateUtc = landingVersion };
                        prOpen.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                        if (!await Transitions.TryTransitionAsync(mission, prOpen, CancellationToken.None).ConfigureAwait(false)) return;
                        _Logging.Info(_Header + "mission " + mission.Id + " PR created, status set to PullRequestOpen");

                        // Emit mission.pull_request_open event
                        try
                        {
                            ArmadaEvent prEvent = new ArmadaEvent("mission.pull_request_open", "Pull request opened: " + mission.Title);
                            prEvent.EntityType = "mission";
                            prEvent.EntityId = mission.Id;
                            prEvent.CaptainId = mission.CaptainId;
                            prEvent.MissionId = mission.Id;
                            prEvent.VesselId = mission.VesselId;
                            prEvent.VoyageId = mission.VoyageId;
                            await _Database.Events.CreateAsync(prEvent).ConfigureAwait(false);
                        }
                        catch (Exception evtEx)
                        {
                            _Logging.Warn(_Header + "error emitting mission.pull_request_open event for " + mission.Id + ": " + evtEx.Message);
                        }

                        // Broadcast PullRequestOpen via WebSocket
                        if (_WebSocketHub != null)
                        {
                            _WebSocketHub.BroadcastToTenant(mission.TenantId, "mission.pull_request_open", "Pull request opened: " + mission.Title, new
                            {
                                entityType = "mission",
                                entityId = mission.Id,
                                captainId = mission.CaptainId,
                                missionId = mission.Id,
                                vesselId = mission.VesselId,
                                voyageId = mission.VoyageId
                            });
                            _WebSocketHub.BroadcastMissionChange(mission, MissionStatusEnum.PullRequestOpen.ToString());
                        }

                        // PR path handles its own status -- skip the generic landing result block below
                        landingSucceeded = false;
                        landingAttempted = false;

                        // Auto-merge if enabled
                        if (effectiveMerge && !String.IsNullOrEmpty(prUrl))
                        {
                            try
                            {
                                await git.EnableAutoMergeAsync(dock.WorktreePath, prUrl).ConfigureAwait(false);
                                _Logging.Debug(_Header + "enabled auto-merge for PR: " + prUrl);

                                // Poll for merge completion, then transition to Complete
                                if (vessel != null && !String.IsNullOrEmpty(targetWorkDir) && !String.IsNullOrEmpty(sourceRepoPath) && !String.IsNullOrEmpty(dock.BranchName))
                                {
                                    _ = PollAndPullAfterMergeAsync(git, targetWorkDir, sourceRepoPath, dock.BranchName, prUrl, mission.Id, cleanupPolicy);
                                }
                            }
                            catch (Exception mergeEx)
                            {
                                _Logging.Warn(_Header + "failed to enable auto-merge for " + prUrl + ": " + mergeEx.Message);
                                // PR was created, so mission stays PullRequestOpen even if auto-merge enablement fails
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error pushing/creating PR for mission " + mission.Id + ": " + ex.ToString());
                        landingSucceeded = false;
                        landingFailureReason = "Error pushing/creating PR: " + ex.Message;
                        landingFailureKind = FailureKindMapper.FromLandingException(ex);
                        landingStep = prStep;
                        landingException = ex;
                    }
                }
                else if (!landingModeIsNone
                    && !landingModeIsMergeQueue
                    && vessel != null && (effectivePush || !String.IsNullOrEmpty(targetWorkDir)) && !String.IsNullOrEmpty(sourceRepoPath))
                {
                    // Local merge runs for LocalMerge and MergeAndPush. An explicit None (manual landing)
                    // or MergeQueue must never merge into the user's working directory, even when one is configured.
                    // Check if the mission actually produced mergeable changes.
                    // Pipeline stages like Architect may complete without code changes (they output
                    // mission markers to stdout instead). Skip merge if no changes were made.
                    // Use the DiffSnapshot (captured before handoff) and the branch existence in
                    // the bare repo as indicators -- the worktree may already be gone at this point.
                    bool hasChanges = true;
                    bool branchExists = false;
                    if (!String.IsNullOrEmpty(dock.BranchName) && !String.IsNullOrEmpty(sourceRepoPath))
                    {
                        // Also check if the branch actually exists in the bare repo
                        try
                        {
                            branchExists = await git.BranchExistsAsync(sourceRepoPath, dock.BranchName).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _Logging.Warn(_Header + "could not check whether branch " + dock.BranchName + " of mission " + mission.Id + " exists: " + ex.ToString());
                        }
                    }

                    string? unprovenReason = null;
                    if (snapshotEmpty)
                    {
                        hasChanges = false;
                        _Logging.Debug(_Header + "mission " + mission.Id + " has no diff snapshot -- no code changes to merge");
                        if (branchExists)
                        {
                            unprovenReason = await FindUnlandedReasonAsync(publishOwner, dock, git, harborDock, vessel.DefaultBranch, sourceRepoPath, effectivePush ? null : targetWorkDir,
                                recordedCommit, syncFacts.Before, landingFacts).ConfigureAwait(false);
                            if (unprovenReason == null)
                                nothingLeftToLand = "Nothing was left to land: " + (effectivePush ? "origin/" : "") + vessel.DefaultBranch + " at " + landingFacts.TargetTipAfter
                                    + " has the same content as the mission's commit " + landingFacts.BranchTip + ".";
                        }
                    }
                    else if (!branchExists)
                    {
                        hasChanges = false;
                        _Logging.Debug(_Header + "mission " + mission.Id + " branch " + dock.BranchName + " not in bare repo -- no code changes to merge");
                    }

                    if (nothingLeftToLand != null)
                    {
                        // The branch head can be an empty integration merge that the target does not contain. Later checks ask
                        // whether the recorded commit is in the target, so the commit that holds the work there is recorded.
                        mission.CommitHash = landingFacts.TargetTipAfter;
                        landingAttempted = true;
                        landingSucceeded = true;
                    }
                    else if (!hasChanges)
                    {
                        // Missing diff/branch information is not proof that the work landed. In particular,
                        // a stale completion racing a resume can arrive before a diff is available.
                        // Keep the branch and the mission recoverable instead of reporting a successful merge.
                        mission.CompletedUtc = null;
                        mission.FailureKind = MissionFailureKindEnum.Infra;
                        mission.FailureReason = !branchExists
                            ? "Landing was not attempted: the source branch could not be confirmed. Work remains unlanded."
                            : "Landing was not attempted: the mission diff snapshot is unavailable, and git does not prove that the work is already on the target: "
                                + unprovenReason + " Work remains unlanded.";
                        KeepRecordedCommit(mission, snapshotEmpty, recordedCommit, syncFacts.Before);
                        MissionTransitionRequest kept = new MissionTransitionRequest { To = MissionStatusEnum.WorkProduced, ExpectedLastUpdateUtc = landingVersion };
                        kept.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                        if (!await Transitions.TryTransitionAsync(mission, kept, CancellationToken.None).ConfigureAwait(false))
                        {
                            _Logging.Info(_Header + "mission " + mission.Id + " changed while its landing was checked; its newer state is kept");
                            return;
                        }
                        _Logging.Warn(_Header + "mission " + mission.Id + " remains WorkProduced: " + mission.FailureReason);
                        // Non-terminal: the mission stays WorkProduced with its branch kept.
                        await BlackBox.RecordMissionFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.LocalMerge, context =>
                        {
                            context.Vessel = vessel;
                            context.Voyage = voyage;
                            context.Dock = dock;
                            context.GitFacts = new BlackBoxGitFacts { CheckoutPath = targetWorkDir, GitOperation = "rev-parse --verify " + dock.BranchName, WorktreeExisted = landingFacts.WorktreeExisted,
                                BranchTip = landingFacts.BranchTip, TargetTipAfter = landingFacts.TargetTipAfter };
                        }).ConfigureAwait(false);
                    }
                    else
                    {
                    // Local merge flow: fetch captain's branch from bare repo and merge into user's working directory
                    landingAttempted = true;
                    BlackBoxStepEnum mergeStep = effectivePush ? BlackBoxStepEnum.Push : BlackBoxStepEnum.FastForward;
                    try
                    {
                        if (effectivePush)
                        {
                            // Publish from the isolated mission dock. The developer checkout may be dirty or on another branch.
                            await git.PushVerifiedCommitAsync(dock.WorktreePath!, mission.CommitHash!, vessel.DefaultBranch).ConfigureAwait(false);
                            landingSucceeded = true;
                            if (!String.IsNullOrEmpty(targetWorkDir))
                                await SyncCheckoutAfterPrMergeAsync(git, targetWorkDir, vessel.DefaultBranch, mission).ConfigureAwait(false);
                        }
                        else
                        {
                            await git.FastForwardVerifiedCommitAsync(targetWorkDir!, sourceRepoPath, mission.CommitHash!, vessel.DefaultBranch).ConfigureAwait(false);
                            landingSucceeded = true;
                        }
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error merging locally for mission " + mission.Id + ": " + ex.ToString() + " -- branch " + dock.BranchName + " is still available in the bare repo");
                        landingSucceeded = false;
                        landingFailureReason = "Error " + (effectivePush ? "publishing verified commit" : "merging locally") + ": " + ex.Message;

                        // A dirty checkout or unpushed target commits are the operator's to resolve; a rescue mission cannot
                        // fix them, so record them as an environment failure rather than a landing conflict.
                        landingFailureKind = FailureKindMapper.FromLandingException(ex);
                        landingStep = BlackBoxSiteFacts.LandingStepOf(ex, mergeStep);
                        landingException = ex;
                        if (ex is GitDirtyCheckoutException dirty)
                        {
                            dirtyCheckout = dirty;
                            landingFailureReason += _Settings.LandingDeferralDeadlineHours > 0
                                ? ". Resolve those changes; landing is retried automatically once the checkout is clean (for up to "
                                    + _Settings.LandingDeferralDeadlineHours + " hours), or retry landing yourself; the branch " + dock.BranchName + " is kept."
                                : ". Resolve those changes, then retry landing; the branch " + dock.BranchName + " is kept.";
                        }
                    }
                    } // end hasChanges else
                }
                else if (landingModeIsMergeQueue)
                {
                    // MergeQueue mode: auto-enqueue the branch into the merge queue.
                    // Processing (test-and-land) remains a separate trigger via process_merge_queue.
                    try
                    {
                        string targetBranch = vessel?.DefaultBranch ?? "main";
                        MergeEntry entry = new MergeEntry(dock.BranchName, targetBranch);
                        entry.MissionId = mission.Id;
                        entry.VesselId = mission.VesselId;
                        entry = await _MergeQueue.EnqueueAsync(entry).ConfigureAwait(false);
                        _Logging.Info(_Header + "mission " + mission.Id + " auto-enqueued as merge entry " + entry.Id + " (branch " + dock.BranchName + " -> " + targetBranch + ")");

                        // Emit merge_queue.enqueued event
                        try
                        {
                            ArmadaEvent mqEvent = new ArmadaEvent("merge_queue.enqueued", "Mission " + mission.Id + " auto-enqueued for merge queue: " + dock.BranchName + " -> " + targetBranch);
                            mqEvent.EntityType = "merge_entry";
                            mqEvent.EntityId = entry.Id;
                            mqEvent.MissionId = mission.Id;
                            mqEvent.VesselId = mission.VesselId;
                            mqEvent.VoyageId = mission.VoyageId;
                            mqEvent.CaptainId = mission.CaptainId;
                            await _Database.Events.CreateAsync(mqEvent).ConfigureAwait(false);
                        }
                        catch (Exception evtEx)
                        {
                            _Logging.Warn(_Header + "error emitting merge_queue.enqueued event for " + mission.Id + ": " + evtEx.Message);
                        }
                    }
                    catch (Exception mqEx)
                    {
                        _Logging.Warn(_Header + "error auto-enqueuing merge entry for mission " + mission.Id + ": " + mqEx.Message + " -- branch " + dock.BranchName + " is still available for manual enqueue");
                    }
                    // Mission stays as WorkProduced; merge queue processing will land it
                }
                else if (harborDock && String.IsNullOrEmpty(targetWorkDir) && !landingModeIsNone)
                {
                    _Logging.Info(_Header + "mission " + mission.Id + " work produced: branch " + dock.BranchName + " is in Harbor " + dock.HarborId
                        + "'s own clone " + dock.RepositoryPath + ", and that Harbor has no checkout of the vessel to land into (landing mode: " + resolvedLandingMode
                        + "); map the vessel to a checkout in Harbor > Settings > Repositories, or use PullRequest landing");
                }
                else
                {
                    _Logging.Info(_Header + "mission " + mission.Id + " work produced -- branch " + dock.BranchName + " available in bare repo (landing mode: " + resolvedLandingMode + ")");
                    // No landing configured or LandingMode.None -- mission stays as WorkProduced
                }
            }
            finally
            {
                vesselLock.Release();
                _Logging.Debug(_Header + "merge lock released for vessel " + vesselLockKey + " (mission " + mission.Id + ")");
            }

            // The landing operation can outlive cancellation or another owner. Never overwrite its newer state.
            Mission? latest = await _Database.Missions.ReadAsync(mission.Id).ConfigureAwait(false);
            if (latest == null || latest.Status != MissionStatusEnum.WorkProduced || latest.StartedUtc != mission.StartedUtc || latest.LastUpdateUtc != landingVersion)
                return;

            // The hold and the freeze were checked before the landing was verified, which can take long. Neither changes the
            // version of the mission, so they are read again: nothing was published, and the work can still wait.
            if (nothingLeftToLand != null
                && (await HeldLandings.HoldAsync(latest).ConfigureAwait(false) || await _LandingHolds.HoldAsync(latest).ConfigureAwait(false)))
            {
                _Logging.Info(_Header + "mission " + mission.Id + " has nothing left to land, but its landing was held meanwhile; it waits");
                return;
            }

            // Transition mission status based on landing result
            if (landingAttempted)
            {
                if (landingSucceeded)
                {
                    mission.FailureKind = null;
                    mission.FailureReason = null;
                    mission.CompletedUtc = DateTime.UtcNow;
                    MissionTransitionRequest landed = new MissionTransitionRequest { To = MissionStatusEnum.Complete, ExpectedLastUpdateUtc = landingVersion };
                    landed.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                    if (!await Transitions.TryTransitionAsync(mission, landed, CancellationToken.None).ConfigureAwait(false)) return;
                    _Logging.Info(_Header + "mission " + mission.Id + " landed successfully, status set to Complete");
                    // Only now: a landing that is cut off before the status is stored needs the branch to run again.
                    if (!String.IsNullOrEmpty(sourceRepoPath))
                        await CleanupMissionBranchAsync(git, sourceRepoPath, targetWorkDir ?? dock.WorktreePath!, dock.BranchName!, cleanupPolicy, "after successful landing", dock.WorktreePath).ConfigureAwait(false);

                    // Emit mission.completed event
                    try
                    {
                        ArmadaEvent completedEvent = new ArmadaEvent("mission.completed", nothingLeftToLand == null
                            ? "Mission completed: " + mission.Title
                            : "Mission completed (nothing left to land): " + mission.Title + ". " + nothingLeftToLand);
                        completedEvent.EntityType = "mission";
                        completedEvent.EntityId = mission.Id;
                        completedEvent.CaptainId = mission.CaptainId;
                        completedEvent.MissionId = mission.Id;
                        completedEvent.VesselId = mission.VesselId;
                        completedEvent.VoyageId = mission.VoyageId;
                        await _Database.Events.CreateAsync(completedEvent).ConfigureAwait(false);
                    }
                    catch (Exception evtEx)
                    {
                        _Logging.Warn(_Header + "error emitting mission.completed event for " + mission.Id + ": " + evtEx.Message);
                    }
                }
                else
                {
                    mission.FailureReason = landingFailureReason;
                    mission.FailureKind = landingFailureKind;
                    KeepRecordedCommit(mission, snapshotEmpty, recordedCommit, syncFacts.Before);
                    MissionTransitionRequest landingFailed = new MissionTransitionRequest { To = MissionStatusEnum.LandingFailed, ExpectedLastUpdateUtc = landingVersion };
                    landingFailed.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                    if (!await Transitions.TryTransitionAsync(mission, landingFailed, CancellationToken.None).ConfigureAwait(false)) return;
                    _Logging.Warn(_Header + "mission " + mission.Id + " landing failed, status set to LandingFailed");

                    // Emit mission.landing_failed event
                    try
                    {
                        ArmadaEvent failedEvent = new ArmadaEvent("mission.landing_failed", "Landing failed: " + mission.Title + (String.IsNullOrWhiteSpace(landingFailureReason) ? "" : " (" + landingFailureReason + ")"));
                        failedEvent.TenantId = mission.TenantId;
                        failedEvent.UserId = mission.UserId;
                        failedEvent.EntityType = "mission";
                        failedEvent.EntityId = mission.Id;
                        failedEvent.CaptainId = mission.CaptainId;
                        failedEvent.MissionId = mission.Id;
                        failedEvent.VesselId = mission.VesselId;
                        failedEvent.VoyageId = mission.VoyageId;
                        await _Database.Events.CreateAsync(failedEvent).ConfigureAwait(false);
                    }
                    catch (Exception evtEx)
                    {
                        _Logging.Warn(_Header + "error emitting mission.landing_failed event for " + mission.Id + ": " + evtEx.Message);
                    }

                    if (dirtyCheckout != null)
                        await RecordLandingDeferralAsync(mission, dock, dirtyCheckout).ConfigureAwait(false);

                    landingFacts.BranchTip ??= syncFacts.Before ?? mission.CommitHash;
                    landingFacts.TargetTipAfter ??= syncFacts.RemoteTargetTip ?? syncFacts.LocalTargetTip;
                    await BlackBox.RecordMissionFailureAsync(mission, MissionStatusEnum.WorkProduced, landingStep, context =>
                    {
                        context.Vessel = vessel;
                        context.Voyage = voyage;
                        context.Dock = dock;
                        context.GitFacts = landingFacts;
                        BlackBoxSiteFacts.ApplyException(context, landingException);
                        context.Note = "Landing mode " + resolvedLandingMode + (harborDock ? " on Harbor " + dock.HarborId : "") + ".";
                    }).ConfigureAwait(false);
                }
            }

            // Broadcast via WebSocket for real-time UI updates.
            // Derive event type from mission.Status (not from boolean flags) so the broadcast
            // accurately reflects the current state. This prevents the PR path from emitting
            // a misleading "mission.work_produced" broadcast when the mission is already PullRequestOpen.
            if (_WebSocketHub != null)
            {
                string eventType;
                string eventMessage;

                switch (mission.Status)
                {
                    case MissionStatusEnum.Complete:
                        eventType = "mission.completed";
                        eventMessage = "Mission completed: " + mission.Title;
                        break;
                    case MissionStatusEnum.LandingFailed:
                        eventType = "mission.landing_failed";
                        eventMessage = "Landing failed: " + mission.Title;
                        break;
                    case MissionStatusEnum.PullRequestOpen:
                        eventType = "mission.pull_request_open";
                        eventMessage = "Pull request open: " + mission.Title;
                        break;
                    default:
                        eventType = "mission.work_produced";
                        eventMessage = "Work produced: " + mission.Title;
                        break;
                }

                _WebSocketHub.BroadcastToTenant(mission.TenantId, eventType, eventMessage, new
                {
                    entityType = "mission",
                    entityId = mission.Id,
                    captainId = mission.CaptainId,
                    missionId = mission.Id,
                    vesselId = mission.VesselId,
                    voyageId = mission.VoyageId
                });

                // Broadcast specific mission change for dashboard toast notifications
                _WebSocketHub.BroadcastMissionChange(mission, mission.Status.ToString());
            }

            // NOTE: Dock reclaim is NOT done here. MissionService.HandleCompletionAsync
            // owns the full finalization sequence (reclaim dock, release captain, dispatch next)
            // to prevent duplicate reclaim calls from racing.
        }

        /// <summary>
        /// Broadcast a settled voyage to the dashboard using the status already stored on the voyage.
        /// </summary>
        public Task HandleVoyageCompleteAsync(Voyage voyage)
        {
            _Logging.Info(_Header + "voyage " + voyage.Id + " reached status " + voyage.Status + ", broadcasting to dashboard");

            if (_WebSocketHub != null)
            {
                _WebSocketHub.BroadcastVoyageChange(voyage);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Persistent PR reconciler: checks if a PullRequestOpen mission's PR has been merged, or closed without merging.
        /// Called from the health-check loop via delegate. Returns true if the mission was reconciled.
        /// </summary>
        public async Task<bool> HandleReconcilePullRequestAsync(Mission mission)
        {
            if (mission == null || String.IsNullOrEmpty(mission.PrUrl)) return false;
            if (mission.Status != MissionStatusEnum.PullRequestOpen) return false;

            // Find the vessel to get working directory context for gh CLI
            Vessel? vessel = null;
            if (!String.IsNullOrEmpty(mission.VesselId))
                vessel = await _Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);

            string? workingDir = vessel?.WorkingDirectory ?? vessel?.LocalPath;
            string? pullDir = vessel?.WorkingDirectory;
            IGitService git = _Git;

            // A mission whose dock was on a Harbor is checked, and pulled, on that Harbor (its checkout is there).
            Dock? missionDock = !String.IsNullOrEmpty(mission.DockId) ? await _Database.Docks.ReadAsync(mission.DockId).ConfigureAwait(false) : null;
            if (missionDock != null && IsHarborDock(missionDock))
            {
                if (DockHosts?.Harbors == null || !DockHosts.Harbors.IsConnected(missionDock.HarborId!)) return false;
                git = DockHosts.ForDock(missionDock).Git;
                workingDir = missionDock.CheckoutPath ?? missionDock.RepositoryPath;
                pullDir = missionDock.CheckoutPath;
            }
            else if (_Settings.HostedMode)
            {
                // A hosted Admiral (2.0.0) never runs gh or git on its own host; only a Harbor dock's PR is checked.
                return false;
            }

            if (String.IsNullOrEmpty(workingDir)) return false;

            try
            {
                PullRequestStateEnum state = await git.ReadPullRequestStateAsync(workingDir, mission.PrUrl).ConfigureAwait(false);
                if (state == PullRequestStateEnum.Closed)
                {
                    if (!await new UnlandedWorkHold(_Database, _Logging).HoldAsync(Transitions, mission, MissionStatusEnum.PullRequestOpen, UnlandedWorkHold.PullRequestClosed(mission.PrUrl)).ConfigureAwait(false)) return false;
                    _WebSocketHub?.BroadcastMissionChange(mission, MissionStatusEnum.LandingFailed.ToString());
                    return true;
                }
                if (state == PullRequestStateEnum.Merged)
                {
                    mission.CompletedUtc = DateTime.UtcNow;
                    if (!await Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.PullRequestOpen }, MissionStatusEnum.Complete, null, CancellationToken.None).ConfigureAwait(false)) return false;
                    _Logging.Info(_Header + "PR reconciler: mission " + mission.Id + " PR merged, status set to Complete");

                    // Bring the checkout up to date without disturbing the user's work there: fetch, and fast-forward
                    // the target branch only when it is checked out and clean.
                    if (!String.IsNullOrEmpty(pullDir))
                    {
                        await SyncCheckoutAfterPrMergeAsync(git, pullDir, vessel?.DefaultBranch ?? "main").ConfigureAwait(false);
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "PR reconciler: error checking PR status for mission " + mission.Id + ": " + ex.ToString());
            }

            return false;
        }

        /// <summary>
        /// Poll for PR merge completion, pull latest, transition mission to Complete, and clean up branches.
        /// </summary>
        public Task PollAndPullAfterMergeAsync(string workingDirectory, string bareRepoPath, string branchName, string prUrl, string missionId, BranchCleanupPolicyEnum cleanupPolicy = BranchCleanupPolicyEnum.LocalOnly)
        {
            return PollAndPullAfterMergeAsync(_Git, workingDirectory, bareRepoPath, branchName, prUrl, missionId, cleanupPolicy);
        }

        #endregion

        #region Private-Methods

        private async Task PollAndPullAfterMergeAsync(IGitService git, string workingDirectory, string bareRepoPath, string branchName, string prUrl, string missionId, BranchCleanupPolicyEnum cleanupPolicy)
        {
            try
            {
                // Poll for up to 5 minutes (30 attempts, 10 seconds apart)
                // Uses the vessel working directory (not the mission dock) for gh CLI context,
                // since the dock worktree may be reclaimed before the PR merges.
                for (int i = 0; i < 30; i++)
                {
                    await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

                    if (await git.ReadPullRequestStateAsync(workingDirectory, prUrl).ConfigureAwait(false) == PullRequestStateEnum.Merged)
                    {
                        _Logging.Debug(_Header + "PR " + prUrl + " merged, updating " + workingDirectory);
                        await SyncCheckoutAfterPrMergeAsync(git, workingDirectory, await MissionTargetBranchAsync(missionId).ConfigureAwait(false)).ConfigureAwait(false);

                        // Transition mission from PullRequestOpen to Complete
                        try
                        {
                            Mission? mission = await _Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
                            if (mission != null && mission.Status == MissionStatusEnum.PullRequestOpen)
                            {
                                mission.CompletedUtc = DateTime.UtcNow;
                                if (!await Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.PullRequestOpen }, MissionStatusEnum.Complete, null, CancellationToken.None).ConfigureAwait(false)) return;
                                _Logging.Info(_Header + "mission " + missionId + " PR merged, status set to Complete");

                                // Emit mission.completed event
                                try
                                {
                                    ArmadaEvent completedEvent = new ArmadaEvent("mission.completed", "Mission completed (PR merged): " + mission.Title);
                                    completedEvent.EntityType = "mission";
                                    completedEvent.EntityId = mission.Id;
                                    completedEvent.CaptainId = mission.CaptainId;
                                    completedEvent.MissionId = mission.Id;
                                    completedEvent.VesselId = mission.VesselId;
                                    completedEvent.VoyageId = mission.VoyageId;
                                    await _Database.Events.CreateAsync(completedEvent).ConfigureAwait(false);
                                }
                                catch (Exception evtEx)
                                {
                                    _Logging.Warn(_Header + "error emitting mission.completed event for " + missionId + ": " + evtEx.Message);
                                }

                                // Broadcast via WebSocket
                                if (_WebSocketHub != null)
                                {
                                    _WebSocketHub.BroadcastToTenant(mission.TenantId, "mission.completed", "Mission completed (PR merged): " + mission.Title, new
                                    {
                                        entityType = "mission",
                                        entityId = mission.Id,
                                        captainId = mission.CaptainId,
                                        missionId = mission.Id,
                                        vesselId = mission.VesselId,
                                        voyageId = mission.VoyageId
                                    });
                                    _WebSocketHub.BroadcastMissionChange(mission, MissionStatusEnum.Complete.ToString());
                                }
                            }
                        }
                        catch (Exception statusEx)
                        {
                            _Logging.Warn(_Header + "error transitioning mission " + missionId + " to Complete after PR merge: " + statusEx.Message);
                        }

                        // Clean up the mission branch based on cleanup policy
                        if (cleanupPolicy != BranchCleanupPolicyEnum.None)
                        {
                            try
                            {
                                await git.DeleteLocalBranchAsync(bareRepoPath, branchName).ConfigureAwait(false);
                                _Logging.Debug(_Header + "deleted branch " + branchName + " from bare repo after PR merge");
                            }
                            catch (Exception branchEx)
                            {
                                _Logging.Warn(_Header + "failed to delete branch " + branchName + " from bare repo: " + branchEx.Message);
                            }

                            if (cleanupPolicy == BranchCleanupPolicyEnum.LocalAndRemote)
                            {
                                try
                                {
                                    await git.DeleteRemoteBranchAsync(workingDirectory, branchName).ConfigureAwait(false);
                                    _Logging.Debug(_Header + "deleted remote branch " + branchName + " after PR merge");
                                }
                                catch (Exception remoteBranchEx)
                                {
                                    _Logging.Warn(_Header + "failed to delete remote branch " + branchName + ": " + remoteBranchEx.Message);
                                }
                            }
                        }
                        else
                        {
                            _Logging.Debug(_Header + "branch cleanup policy is None -- retaining branch " + branchName + " for inspection");
                        }

                        return;
                    }
                }

                _Logging.Info(_Header + "PR " + prUrl + " not merged within 5 minutes -- mission " + missionId + " stays PullRequestOpen until merge is confirmed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error polling/pulling after merge for mission " + missionId + ": " + ex.ToString());
            }
        }

        /// <summary>
        /// After a pull request merged: fetch in the checkout, and fast-forward the target branch only when it is the
        /// branch checked out there, the working tree is clean, and it has no commits of its own. Otherwise the checkout
        /// is left as it is (only its remote-tracking refs move).
        /// </summary>
        internal async Task SyncCheckoutAfterPrMergeAsync(IGitService git, string checkoutPath, string targetBranch, Mission? landedMission = null)
        {
            // Best effort only: the work is already published, so a checkout that cannot follow never fails the landing.
            try
            {
                // Only the target branch is read below, so fetch only it; other vessels on the clone may be landing.
                await git.FetchBranchAsync(checkoutPath, targetBranch).ConfigureAwait(false);

                string? current = await git.GetCurrentBranchAsync(checkoutPath).ConfigureAwait(false);
                if (!String.Equals(current, targetBranch, StringComparison.Ordinal))
                {
                    _Logging.Debug(_Header + "fetched in " + checkoutPath + "; not fast-forwarding " + targetBranch + " because the checkout is on " + (current ?? "a detached HEAD"));
                    await RecordCheckoutSyncSkippedAsync(landedMission, checkoutPath, "the checkout is on " + (current ?? "a detached HEAD") + ", not " + targetBranch).ConfigureAwait(false);
                    return;
                }

                GitWorkingTreeStatus status = await git.GetWorkingTreeStatusAsync(checkoutPath).ConfigureAwait(false);
                if (!status.IsClean)
                {
                    _Logging.Debug(_Header + "fetched in " + checkoutPath + "; not fast-forwarding " + targetBranch + " because the working tree has changes");
                    await RecordCheckoutSyncSkippedAsync(landedMission, checkoutPath, "the working tree has changes").ConfigureAwait(false);
                    return;
                }

                bool? behindOnly = await git.IsAncestorAsync(checkoutPath, "HEAD", "refs/remotes/origin/" + targetBranch).ConfigureAwait(false);
                if (behindOnly != true)
                {
                    _Logging.Debug(_Header + "fetched in " + checkoutPath + "; " + targetBranch + " cannot be fast-forwarded to origin");
                    await RecordCheckoutSyncSkippedAsync(landedMission, checkoutPath, targetBranch + " has commits that are not on origin, so it cannot be fast-forwarded").ConfigureAwait(false);
                    return;
                }

                await git.PullAsync(checkoutPath).ConfigureAwait(false);
                _Logging.Debug(_Header + "fast-forwarded " + targetBranch + " in " + checkoutPath + " after PR merge");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not update " + checkoutPath + " after PR merge: " + ex.Message);
                await RecordCheckoutSyncSkippedAsync(landedMission, checkoutPath, ex.Message).ConfigureAwait(false);
            }
        }

        private async Task RecordCheckoutSyncSkippedAsync(Mission? mission, string checkoutPath, string why)
        {
            if (mission == null) return;
            _Logging.Warn(_Header + "mission " + mission.Id + " landed, but " + checkoutPath + " was not updated: " + why);
            try
            {
                await _Database.Events.CreateAsync(new ArmadaEvent("mission.checkout_sync_skipped",
                    "Landed; the developer checkout " + checkoutPath + " was left as it is because " + why + ".")
                {
                    TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id,
                    MissionId = mission.Id, VesselId = mission.VesselId, VoyageId = mission.VoyageId, CaptainId = mission.CaptainId
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error emitting mission.checkout_sync_skipped for " + mission.Id + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Keep the commit the run recorded when the dock held another one and there is no diff to explain it. Storing the dock
        /// head instead would make the next attempt compare that head with itself.
        /// </summary>
        private static void KeepRecordedCommit(Mission mission, bool snapshotEmpty, string? recordedCommit, string? dockHead)
        {
            if (snapshotEmpty && !String.IsNullOrEmpty(dockHead) && !String.Equals(recordedCommit, dockHead, StringComparison.OrdinalIgnoreCase))
                mission.CommitHash = recordedCommit;
        }

        /// <summary>
        /// Decide whether a mission without a diff snapshot is already on the target. Returns null only when git proves it on the
        /// dock's own host: the dock is clean, its head is the commit the run recorded (or the integration merge landing made on
        /// it) and the tip of the mission branch, and the target tip has the same tree. Trees are compared because an integration
        /// merge is not an ancestor of the target. Otherwise returns the reason as a sentence. Changes nothing but fetched refs,
        /// and fills the branch and target tips in <paramref name="facts"/>.
        /// </summary>
        private async Task<string?> FindUnlandedReasonAsync(
            Mission owner,
            Dock dock,
            IGitService git,
            bool harborDock,
            string targetBranch,
            string sourceRepoPath,
            string? targetCheckout,
            string? recordedCommit,
            string? headBeforeIntegration,
            BlackBoxGitFacts facts)
        {
            string worktree = dock.WorktreePath!;
            try
            {
                if (owner.ProcessId.HasValue) return "an agent process still owns the mission.";
                if (!String.IsNullOrWhiteSpace(owner.DiffSnapshot)) return "a diff was recorded while this landing ran.";
                // A retry without a dock lands from the checkout or the clone, which say nothing about what the run left.
                if (worktree == sourceRepoPath || worktree == targetCheckout) return "the mission has no dock of its own.";
                if (String.IsNullOrEmpty(recordedCommit)) return "the mission has no recorded commit.";
                if (!String.Equals(recordedCommit, headBeforeIntegration, StringComparison.OrdinalIgnoreCase))
                    return "the dock was at " + (headBeforeIntegration ?? "an unknown commit") + ", not at the mission's recorded commit " + recordedCommit + ".";

                // Verification can take long, so the target is read again. LocalMerge lands into the checkout's own branch.
                if (targetCheckout == null) await git.FetchBranchAsync(worktree, targetBranch).ConfigureAwait(false);
                string targetRepository = targetCheckout ?? worktree;
                string targetRef = (targetCheckout == null ? "refs/remotes/origin/" : "refs/heads/") + targetBranch;
                string? targetTip = await git.ResolveBranchTipAsync(targetRepository, targetRef).ConfigureAwait(false);
                if (String.IsNullOrEmpty(targetTip)) return "the target " + targetRef + " could not be read.";
                facts.TargetTipAfter = targetTip;

                string? head = await git.GetHeadCommitHashAsync(worktree).ConfigureAwait(false);
                if (String.IsNullOrEmpty(head)) return "the head of the dock could not be read.";
                facts.BranchTip = head;
                if (!String.Equals(owner.CommitHash, head, StringComparison.OrdinalIgnoreCase))
                    return "the dock moved to " + head + " while this landing ran.";
                // Completing deletes the branch, so it must hold nothing beyond the head that is compared.
                string? branchTip = await git.ResolveBranchTipAsync(sourceRepoPath, "refs/heads/" + dock.BranchName).ConfigureAwait(false);
                if (!String.Equals(branchTip, head, StringComparison.OrdinalIgnoreCase))
                    return "branch " + dock.BranchName + " is at " + (branchTip ?? "an unknown commit") + ", but the dock is at " + head + ".";
                if (!(await git.GetWorkingTreeStatusAsync(worktree).ConfigureAwait(false)).IsClean) return "the dock has uncommitted changes.";

                IHostCommandExecutor commands = harborDock ? DockHosts!.ForDock(dock).Commands : LocalVerificationCommands ?? new LocalHostCommandExecutor();
                string? missionTree = await ReadTreeAsync(commands, worktree, head).ConfigureAwait(false);
                string? targetTree = await ReadTreeAsync(commands, targetRepository, targetTip).ConfigureAwait(false);
                if (missionTree == null || targetTree == null) return "git could not read the trees to compare.";
                if (String.Equals(missionTree, targetTree, StringComparison.Ordinal)) return null;
                return "the content of " + head + " differs from " + targetRef + " at " + targetTip + await DescribeDifferenceAsync(commands, worktree, head, targetCheckout, targetRef, targetTip).ConfigureAwait(false) + ".";
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not check whether mission " + owner.Id + " is already on " + targetBranch + ": " + ex.Message);
                return "git failed: " + ex.Message.Trim().TrimEnd('.') + ".";
            }
        }

        // The object id of a commit's tree, or null. A diff would not do: git's configuration can hide submodule changes from it.
        private static async Task<string?> ReadTreeAsync(IHostCommandExecutor commands, string repository, string commit)
        {
            HostCommandResult result = await RunGitAsync(commands, repository, "rev-parse", "--verify", "--quiet", commit + "^{tree}").ConfigureAwait(false);
            string tree = result.StandardOutput.Trim();
            return result.Success && GitRevisionNames.IsFullCommitId(tree) ? tree : null;
        }

        private static Task<HostCommandResult> RunGitAsync(IHostCommandExecutor commands, string repository, params string[] arguments)
        {
            return commands.RunAsync(new HostCommandRequest
            {
                Executable = "git",
                WorkingDirectory = repository,
                Arguments = arguments.ToList(),
                Label = "Landing: git " + arguments[0]
            });
        }

        // The files that differ between the two commits themselves. A comparison from their merge base would leave out what only
        // the target changed.
        private async Task<string> DescribeDifferenceAsync(IHostCommandExecutor commands, string worktree, string head, string? targetCheckout, string targetRef, string targetTip)
        {
            const string Unlisted = " (git could not list the files that differ)";
            try
            {
                if (targetCheckout != null)
                {
                    // The checkout is another repository, so the dock may not have its commit yet. This copies objects and writes no ref.
                    HostCommandResult fetched = await RunGitAsync(commands, worktree, "fetch", "--quiet", "--no-tags", "--no-write-fetch-head", "--no-recurse-submodules", targetCheckout, targetRef).ConfigureAwait(false);
                    if (!fetched.Success) _Logging.Debug(_Header + "could not fetch " + targetRef + " from the target checkout: " + fetched.StandardError.Trim());
                }

                HostCommandResult result = await RunGitAsync(commands, worktree, "diff-tree", "-r", "-z", "--name-only", "--ignore-submodules=none", head, targetTip).ConfigureAwait(false);
                string[] files = result.StandardOutput.Split('\0', StringSplitOptions.RemoveEmptyEntries);
                if (!result.Success || files.Length == 0) return Unlisted;
                return " in " + String.Join(", ", files.Take(10)) + (files.Length > 10 ? " and " + (files.Length - 10) + " more" : "");
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not list the files that differ from " + targetTip + ": " + ex.Message);
                return Unlisted;
            }
        }

        /// <summary>
        /// Make sure the dock's worktree exists, and is not released meanwhile, before landing runs git in it. Returns null when landing can go on, or the
        /// Infra failure reason when the worktree is gone and cannot be recreated from the mission branch.
        /// </summary>
        private async Task<string?> EnsureLandingDockAsync(Mission mission, Dock dock, BlackBoxGitFacts facts)
        {
            bool? exists = await _Docks.TakeForLandingAsync(dock).ConfigureAwait(false);
            if (exists == true) facts.WorktreeExisted = true;
            if (exists != false) return null;

            // The worktree was gone: whether it is recreated below or not, landing did not find it where it was left.
            facts.WorktreeExisted = false;

            string where = DockHostResolver.IsHarborDock(dock) ? " on Harbor " + dock.HarborId : "";
            _Logging.Warn(_Header + "dock " + dock.Id + " worktree " + dock.WorktreePath + where + " is missing at landing of mission " + mission.Id
                + "; recreating it from branch " + dock.BranchName);

            string? why = null;
            Dock? recorded = String.IsNullOrEmpty(dock.Id) ? null : await _Database.Docks.ReadAsync(dock.Id).ConfigureAwait(false);
            if (recorded == null)
            {
                why = "the dock is not recorded, so there is nothing to recreate";
            }
            else
            {
                DockRestoreResult restored = await _Docks.RestoreWorktreeAsync(dock.Id, "landing mission " + mission.Id, true).ConfigureAwait(false);
                if (restored.Restored)
                {
                    if (!String.IsNullOrEmpty(mission.CommitHash) && !String.IsNullOrEmpty(restored.HeadCommit)
                        && !String.Equals(mission.CommitHash, restored.HeadCommit, StringComparison.OrdinalIgnoreCase))
                    {
                        return "Dock missing: the worktree " + dock.WorktreePath + where + " for dock " + dock.Id + " was recreated from branch '"
                            + dock.BranchName + "', but the branch is at " + restored.HeadCommit + ", not the mission's commit " + mission.CommitHash
                            + ". Point the branch at the mission's commit, then retry landing.";
                    }
                    return null;
                }
                why = restored.Reason;
            }

            return "Dock missing: the worktree " + dock.WorktreePath + where + " for dock " + dock.Id + " no longer exists and could not be recreated from branch '"
                + dock.BranchName + "'" + (String.IsNullOrEmpty(why) ? "" : " (" + why + ")") + ". Restore the branch or the worktree, then retry landing.";
        }

        /// <summary>
        /// Record that a LocalMerge landing waits on a dirty checkout, so the landing-integrity sweep retries it once the
        /// checkout is clean. The first deferral of a run of retries sets the deadline.
        /// </summary>
        private async Task RecordLandingDeferralAsync(Mission mission, Dock dock, GitDirtyCheckoutException dirty)
        {
            try
            {
                DateTime now = DateTime.UtcNow;
                DateTime first = now;
                EnumerationResult<ArmadaEvent> previous = await _Database.Events.EnumerateAsync(new EnumerationQuery
                {
                    MissionId = mission.Id,
                    EventType = LandingIntegrityService.DeferredEventType,
                    MaxResults = 1,
                    Order = EnumerationOrderEnum.CreatedDescending
                }).ConfigureAwait(false);
                LandingDeferral? prior = LandingIntegrityService.ReadDeferral(previous.Objects.FirstOrDefault());
                if (prior != null && prior.FirstDeferredUtc > now.AddHours(-_Settings.LandingDeferralDeadlineHours)) first = prior.FirstDeferredUtc;

                LandingDeferral deferral = new LandingDeferral
                {
                    CheckoutPath = dirty.CheckoutPath,
                    HarborId = DockHostResolver.IsHarborDock(dock) ? dock.HarborId : null,
                    BranchName = dock.BranchName,
                    ModifiedPaths = new List<string>(dirty.ModifiedPaths),
                    FirstDeferredUtc = first,
                    DeadlineUtc = first.AddHours(_Settings.LandingDeferralDeadlineHours)
                };
                ArmadaEvent evt = new ArmadaEvent(LandingIntegrityService.DeferredEventType,
                    "Landing waits for " + dirty.CheckoutPath + " to be clean; retried automatically until " + deferral.DeadlineUtc.ToString("u"))
                {
                    TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id,
                    MissionId = mission.Id, VesselId = mission.VesselId, VoyageId = mission.VoyageId, CaptainId = mission.CaptainId,
                    Payload = System.Text.Json.JsonSerializer.Serialize(deferral)
                };
                await _Database.Events.CreateAsync(evt).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error recording landing deferral for " + mission.Id + ": " + ex.Message);
            }
        }

        private async Task<string> MissionTargetBranchAsync(string missionId)
        {
            try
            {
                Mission? mission = await _Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
                if (mission != null && !String.IsNullOrEmpty(mission.VesselId))
                {
                    Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);
                    if (vessel != null && !String.IsNullOrEmpty(vessel.DefaultBranch)) return vessel.DefaultBranch;
                }
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not read the target branch for mission " + missionId + ": " + ex.Message);
            }

            return "main";
        }

        /// <summary>
        /// Whether a dock lives on a Harbor (and this Admiral can reach Harbors).
        /// </summary>
        private bool IsHarborDock(Dock dock)
        {
            return DockHosts != null && DockHostResolver.IsHarborDock(dock);
        }

        /// <summary>
        /// The git service for the host a dock lives on.
        /// </summary>
        private IGitService GitFor(Dock dock)
        {
            return IsHarborDock(dock) ? DockHosts!.ForDock(dock).Git : _Git;
        }

        private async Task CleanupMissionBranchAsync(
            IGitService git,
            string bareRepoPath,
            string workingDirectory,
            string branchName,
            BranchCleanupPolicyEnum cleanupPolicy,
            string cleanupReason,
            string? activeWorktreePath = null)
        {
            if (String.IsNullOrEmpty(branchName)) return;

            if (cleanupPolicy == BranchCleanupPolicyEnum.None)
            {
                _Logging.Debug(_Header + "branch cleanup policy is None - retaining branch " + branchName + " for inspection");
                return;
            }

            if (!String.IsNullOrEmpty(activeWorktreePath))
            {
                try
                {
                    await git.RemoveWorktreeAsync(activeWorktreePath).ConfigureAwait(false);
                    _Logging.Debug(_Header + "removed active worktree " + activeWorktreePath + " before deleting branch " + branchName);
                }
                catch (Exception worktreeEx)
                {
                    _Logging.Warn(_Header + "failed to remove active worktree " + activeWorktreePath + " before deleting branch " + branchName + ": " + worktreeEx.Message);
                }
            }

            try
            {
                await git.DeleteLocalBranchAsync(bareRepoPath, branchName).ConfigureAwait(false);
                _Logging.Debug(_Header + "deleted branch " + branchName + " from bare repo " + cleanupReason);
            }
            catch (Exception branchEx)
            {
                _Logging.Warn(_Header + "failed to delete branch " + branchName + " from bare repo: " + branchEx.Message);
            }

            if (cleanupPolicy == BranchCleanupPolicyEnum.LocalAndRemote)
            {
                try
                {
                    await git.DeleteRemoteBranchAsync(workingDirectory, branchName).ConfigureAwait(false);
                    _Logging.Debug(_Header + "deleted remote branch " + branchName + " " + cleanupReason);
                }
                catch (Exception remoteBranchEx)
                {
                    _Logging.Warn(_Header + "failed to delete remote branch " + branchName + ": " + remoteBranchEx.Message);
                }
            }
        }

        /// <summary>
        /// The landing lock key: the host, the normalized clone path and the target branch when the clone is known,
        /// otherwise the vessel id. Landings with one key share a ref and must not run at once.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="dock">Its dock.</param>
        /// <param name="harborDock">Whether the dock is on a Harbor.</param>
        /// <param name="sourceRepoPath">The repository the mission branch lives in, or null.</param>
        /// <param name="targetBranch">The branch landing publishes to, or null.</param>
        /// <returns>The key.</returns>
        internal static string LandingLockKey(Mission mission, Dock dock, bool harborDock, string? sourceRepoPath, string? targetBranch)
        {
            if (String.IsNullOrEmpty(sourceRepoPath))
                return mission.VesselId ?? dock.VesselId ?? "unknown";
            string host = harborDock ? "harbor:" + (dock.HarborId ?? String.Empty) : "admiral";
            string clone = harborDock ? sourceRepoPath : SharedCloneLock.NormalizeKey(sourceRepoPath);
            return host + "\n" + clone + "\n" + (targetBranch ?? String.Empty);
        }

        #endregion
    }
}
