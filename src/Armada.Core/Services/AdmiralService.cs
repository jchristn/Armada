namespace Armada.Core.Services
{
    using System.Collections.Concurrent;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Top-level orchestration service for coordinating missions and captains.
    /// Delegates domain logic to CaptainService, MissionService, VoyageService, and DockService.
    /// </summary>
    public class AdmiralService : IAdmiralService, ICaptainLinkHost
    {
        #region Public-Members

        /// <summary>
        /// Event recorded when the branch of a WorkProduced merge-queue mission whose landing handoff was lost is enqueued
        /// again (RS-9.1); counted against <see cref="ArmadaSettings.MergeQueueRequeueLimit"/>.
        /// </summary>
        public const string LandingHandoffRequeuedEventType = "mission.landing_handoff_requeued";

        /// <summary>
        /// Event recorded when the landing of a WorkProduced mission whose landing handoff was lost (an Admiral restart in
        /// the middle of a MergeAndPush, LocalMerge or PullRequest landing) is run again; counted against
        /// <see cref="ArmadaSettings.MergeQueueRequeueLimit"/>.
        /// </summary>
        public const string LandingHandoffResumedEventType = "mission.landing_handoff_resumed";

        /// <summary>
        /// Black box capture for the failures the Admiral writes, or null (no capture).
        /// </summary>
        public IBlackBoxCapture? BlackBox { get; set; } = null;

        /// <summary>
        /// The Harbor link manager, or null when no Harbor can host captains. The health check reads which Harbor runs a
        /// captain's process and whether that Harbor is linked, so a captain on a disconnected Harbor is held as unreachable
        /// rather than judged stalled, and reconciled when the link returns.
        /// </summary>
        public HarborConnectionManager? HarborLinks { get; set; } = null;

        /// <summary>
        /// Consulted just before each dispatched mission is created (black box prevention: overlap warnings, brief lint,
        /// optional chaining after an overlapping mission), or null. Its findings are returned on the dispatched mission
        /// and voyage (OverlapWarnings, BriefLintWarnings); it never blocks a dispatch.
        /// </summary>
        public IMissionDispatchAdvisor? DispatchAdvisor
        {
            get => _VoyageCreation.DispatchAdvisor;
            set => _VoyageCreation.DispatchAdvisor = value;
        }

        /// <inheritdoc />
        public Func<Captain, Mission, Dock, Task<int>>? OnLaunchAgent
        {
            get => _Captains.OnLaunchAgent;
            set => _Captains.OnLaunchAgent = value;
        }

        /// <inheritdoc />
        public Func<Captain, Task>? OnStopAgent
        {
            get => _Captains.OnStopAgent;
            set => _Captains.OnStopAgent = value;
        }

        /// <inheritdoc />
        public Func<Mission, Dock, Task>? OnCaptureDiff
        {
            get => _Missions.OnCaptureDiff;
            set => _Missions.OnCaptureDiff = value;
        }

        /// <inheritdoc />
        public Func<Mission, Dock, Task>? OnMissionComplete
        {
            get => _Missions.OnMissionComplete;
            set => _Missions.OnMissionComplete = value;
        }

        /// <inheritdoc />
        public Func<Voyage, Task>? OnVoyageComplete { get; set; }

        /// <summary>
        /// When true, every dispatch the Admiral starts (mission and voyage creation and the health-check retry of Pending
        /// work) returns once a mission is admitted (Assigned); its dock is provisioned and its agent launched in the
        /// background. Callers and the health check then never wait on per-repository git work. Off by default; the
        /// Admiral server turns it on.
        /// </summary>
        public bool LaunchInBackground
        {
            get => _VoyageCreation.LaunchInBackground;
            set => _VoyageCreation.LaunchInBackground = value;
        }

        /// <summary>
        /// Objective service that voyage creation links objectives through (so its change callback fires), or null
        /// for a private instance.
        /// </summary>
        public ObjectiveService? Objectives
        {
            get => _VoyageCreation.Objectives;
            set => _VoyageCreation.Objectives = value;
        }

        /// <summary>
        /// The voyage creation service (RS-4.1).
        /// </summary>
        public VoyageCreationService VoyageCreation => _VoyageCreation;

        /// <inheritdoc />
        public Func<Mission, Task<bool>>? OnReconcilePullRequest { get; set; }

        /// <inheritdoc />
        public Func<int, bool>? OnIsProcessExitHandled { get; set; }

        /// <summary>
        /// Optional callback for retrieving outbound remote-tunnel status.
        /// This is kept as a concrete AdmiralService hook so server-only infrastructure
        /// can surface tunnel state without expanding the public orchestration interface yet.
        /// </summary>
        public Func<RemoteTunnelStatus>? OnGetRemoteTunnelStatus { get; set; }

        /// <summary>
        /// Called after an escalation is applied and its <c>mission.escalated</c> event recorded, with the escalated mission
        /// and the captain it moved to (push notifications), or null. Exceptions are logged and ignored.
        /// </summary>
        public Action<Mission, Captain>? OnMissionEscalated { get; set; }

        /// <summary>Called after a <c>concurrency.limit_exceeded</c> event is recorded, for live delivery.</summary>
        public Action<ArmadaEvent>? OnConcurrencyEvent
        {
            get => _ConcurrencyInvariants.EventRecorded;
            set => _ConcurrencyInvariants.EventRecorded = value;
        }

        /// <summary>
        /// Optional health-check hook for the one landing reconciler (<see cref="LandingReconciler.SweepAsync"/>, RS-9.2):
        /// one scan of unlanded missions per tick, then its cases (missions whose merge entry landed, manual-landing
        /// missions merged by hand, missing dock worktrees, deferred landings, LandingFailed missions whose work is on
        /// the remote). Returns the number of missions changed. Concrete hook, like <see cref="OnGetRemoteTunnelStatus"/>,
        /// so the orchestration interface does not change.
        /// </summary>
        public Func<CancellationToken, Task<int>>? OnLandingReconciliation { get; set; }

        /// <summary>
        /// Runs the landing of a WorkProduced mission again (the landing service's retry), for a mission whose landing
        /// handoff was lost. Returns whether a landing ran. When null, a lost landing is flagged LandingFailed instead.
        /// </summary>
        public Func<string, CancellationToken, Task<bool>>? OnResumeLanding { get; set; }

        /// <summary>
        /// Optional hook reporting whether an agent process was launched by this admiral and is still running under
        /// its runtime's exit callback. Such a process is owned by that callback: the health check and the orphan
        /// sweep treat it as alive instead of probing the operating system, which cannot see in-process captains
        /// (an ApiEndpoint loop has a synthetic process id) or Harbor-hosted ones. Concrete hook, like
        /// <see cref="OnGetRemoteTunnelStatus"/>, so the orchestration interface does not change.
        /// </summary>
        public Func<int, bool>? OnIsProcessTracked { get; set; }

        /// <summary>
        /// Optional hook that verifies a captain's runtime login now and returns the login after the probe, or null when
        /// it cannot be checked (UT-01). Called when a bound captain's launch ends in an auth failure or an unexplained
        /// exit; a login found signed out sends the mission back to routing instead of resuming or failing it. Concrete
        /// hook, like <see cref="OnGetRemoteTunnelStatus"/>, so the orchestration interface does not change.
        /// </summary>
        public Func<Captain, CancellationToken, Task<RuntimeLogin?>>? OnVerifyCaptainLogin { get; set; }

        /// <summary>Oldest outstanding runtime tool call for a process, or null. Does not refresh output heartbeats.</summary>
        public Func<int, DateTime?>? OnGetToolWaitStartedUtc { get; set; }

        /// <summary>Whether a process is owned by a Harbor and can outlive this Admiral.</summary>
        public Func<int, bool>? OnIsRemoteProcessTracked { get; set; }

        /// <summary>Bounded startup wait for a restored Harbor process to report its status.</summary>
        public Func<int, bool>? OnIsProcessAwaitingReconnect { get; set; }

        /// <summary>
        /// Time source. In-process waits and windows (the wait for a fast-exiting captain's launch to be recorded, the
        /// crash-loop window) are measured on its monotonic clock, never its wall clock, so a wall-clock jump (the host
        /// sleeping and waking, an NTP step) cannot end a wait early or empty a window. Defaults to
        /// <see cref="TimeProvider.System"/>; tests substitute a provider whose wall clock jumps.
        /// </summary>
        internal TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? throw new ArgumentNullException(nameof(Time));
        }

        #endregion

        /// <summary>
        /// Mission status transitions (RS-3.5); the server replaces this with the instance shared across services.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        #region Private-Members

        private static readonly TimeSpan _StalledCaptainRetryAfter = TimeSpan.FromMinutes(15);

        // A Harbor laptop sleeps and an Admiral is redeployed; an interrupted mission is re-dispatched at least this
        // many times (more when MaxNoOpRedispatchAttempts is higher) before an interruption fails it.
        private const int _MinInterruptedRedispatches = 3;

        private int InterruptedRedispatchLimit => Math.Max(_Settings.MaxNoOpRedispatchAttempts, _MinInterruptedRedispatches);

        private string _Header = "[AdmiralService] ";
        private static readonly TimeSpan _AssignedOrphanRecoveryGracePeriod = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _WorkProducedReleaseGracePeriod = TimeSpan.FromMinutes(2);
        private LoggingModule _Logging;
        private readonly ConcurrencyInvariantMonitor _ConcurrencyInvariants;
        private readonly AdmissionStuckMonitor _AdmissionStuck;
        private DatabaseDriver _Database;
        private ArmadaSettings _Settings;
        private readonly TimeoutPolicyCache _Timeouts;
        private ISystemResourceProbe _ResourceProbe = new SystemResourceProbe();
        private long _MemoryPressureDeferrals = 0;
        private MissionDispatchDeferredPayload? _LastMemoryDeferral = null;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _DeferralsRecorded =
            new System.Collections.Concurrent.ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        // Process ids whose exit handler is running, with a count for overlapping callbacks; the health check skips them.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> _ExitsInProgress =
            new System.Collections.Concurrent.ConcurrentDictionary<int, int>();
        // Missions with a resume in place in flight, so a second path reporting the same stop does not launch again.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _ResumingMissions =
            new System.Collections.Concurrent.ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        // When each mission's current run of transient failures began, for TransientOutageGraceMinutes.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> _TransientOutageStarts =
            new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly RecoveryStateStore _RecoveryState;
        // Consecutive exits per mission whose provider error was an unparsable tool call (RS-5.6), in memory only.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _MalformedToolCallExits =
            new System.Collections.Concurrent.ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        // Consecutive exits per mission that stopped at the iteration limit (RS-5.12), in memory only.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _IterationLimitExits =
            new System.Collections.Concurrent.ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<long>> _CaptainCrashTimes =
            new System.Collections.Concurrent.ConcurrentDictionary<string, List<long>>();
        private TimeProvider _Time = TimeProvider.System;
        private ICaptainService _Captains;
        private readonly CaptainLinkMonitor _LinkMonitor;
        private readonly ConcurrentDictionary<string, byte> _VerificationsInProgress = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        private const string _StallRemediation = "Remediation: inspect provider/tool progress and pending background work; correct blocked configuration or job lifetime before restarting.";
        private IMissionService _Missions;
        private IVoyageService _Voyages;
        private IDockService _Docks;
        private IPlaybookService _Playbooks;
        private VoyageCreationService _VoyageCreation;
        private IEscalationService? _Escalation;
        private readonly StageOutcomeService _StageOutcomes;
        private bool _RetryDispatchNeeded = false;
        private readonly DispatchWakeSignal _DispatchWake = new DispatchWakeSignal();
        // One dispatch pass at a time, whether the heartbeat or a wake started it. Completion paths never take it.
        private readonly SemaphoreSlim _DispatchGate = new SemaphoreSlim(1, 1);
        private Task? _DispatcherTask = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="captains">Captain service.</param>
        /// <param name="missions">Mission service.</param>
        /// <param name="voyages">Voyage service.</param>
        /// <param name="docks">Dock service.</param>
        /// <param name="escalation">Optional escalation service.</param>
        public AdmiralService(
            LoggingModule logging,
            DatabaseDriver database,
            ArmadaSettings settings,
            ICaptainService captains,
            IMissionService missions,
            IVoyageService voyages,
            IDockService docks,
            IEscalationService? escalation = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Transitions = new MissionTransitions(database, logging);
            _RecoveryState = new RecoveryStateStore(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _ConcurrencyInvariants = new ConcurrencyInvariantMonitor(_Database, _Settings, _Logging);
            _Timeouts = new TimeoutPolicyCache(_Database, _Settings);
            _AdmissionStuck = new AdmissionStuckMonitor(_Database);
            _Captains = captains ?? throw new ArgumentNullException(nameof(captains));
            _LinkMonitor = new CaptainLinkMonitor(this, _Database, _Settings, _Captains, _Logging);
            _Missions = missions ?? throw new ArgumentNullException(nameof(missions));
            _Voyages = voyages ?? throw new ArgumentNullException(nameof(voyages));
            _Docks = docks ?? throw new ArgumentNullException(nameof(docks));
            _Playbooks = new PlaybookService(_Database, _Logging);
            _VoyageCreation = new VoyageCreationService(_Logging, _Database, _Settings, _Missions, _Playbooks);
            _Escalation = escalation;
            // DockHosts is assigned after construction, so the provenance probe resolves the host on each probe.
            _StageOutcomes = new StageOutcomeService(_Database, _Logging, new StageProvenanceProbe(_Logging, ProvenanceCommandsFor), () => (_Missions as MissionService)?.DockHosts);
            if (_Missions is MissionService wired) wired.DispatchRequested = RequestDispatch;
            _VoyageCreation.DispatchRequested = RequestDispatch;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the transient outage starts a previous run left (RELIABILITY_SIMPLICITY_PLAN.md RS-3.7). Call once at
        /// startup, before the first health check.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task LoadRecoveryStateAsync(CancellationToken token = default)
        {
            foreach (KeyValuePair<string, TransientOutageRecord> outage in await _RecoveryState.LoadAsync<TransientOutageRecord>(RecoveryStateKinds.TransientOutage, token).ConfigureAwait(false))
                _TransientOutageStarts[outage.Key] = outage.Value.StartedUtc;
        }

        /// <inheritdoc />
        public Task<Voyage> CreateVoyageAsync(AuthContext? caller, VoyageCreationRequest request, CancellationToken token = default)
        {
            return _VoyageCreation.CreateAsync(caller, request, token);
        }

        /// <inheritdoc />
        public async Task<Mission> DispatchMissionAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            CollectionBounds.Validate(mission);
            // ML-5.2: a dispatched target is the mission's own; a Captain target sets the requested captain, and a target
            // wins over a different RequestedCaptainId.
            string? targetNote = CaptainTargetResolver.Normalize(mission);
            if (targetNote != null) _Logging.Info(_Header + "dispatch of mission \"" + mission.Title + "\": " + targetNote);
            if (mission.SelectedPlaybooks != null && mission.SelectedPlaybooks.Count > 0 && !String.IsNullOrEmpty(mission.TenantId))
            {
                await _Playbooks.ResolveSelectionsAsync(mission.TenantId, mission.SelectedPlaybooks, token).ConfigureAwait(false);
            }

            // A mission added to an evaluation voyage is evaluation work too.
            if (!mission.IsEvaluation && !String.IsNullOrEmpty(mission.VoyageId))
            {
                Voyage? owner = await _Database.Voyages.ReadAsync(mission.VoyageId!, token).ConfigureAwait(false);
                if (owner != null && owner.IsEvaluation) mission.IsEvaluation = true;
            }

            mission.OverlapWarnings = null;
            mission.BriefLintWarnings = null;
            Vessel? dispatchVessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            mission.WorkerEnvelope = WorkerEnvelopeRules.ValidateMissionEnvelope(dispatchVessel?.WorkerEnvelope, mission.WorkerEnvelope);
            await new MissionHierarchyValidator(_Database, _Settings).NormalizeAsync(mission, false, null, token).ConfigureAwait(false);
            MissionDispatchAdvice? advice = dispatchVessel != null ? await _VoyageCreation.AdviseAsync(mission, dispatchVessel, token).ConfigureAwait(false) : null;
            mission = await _Database.Missions.CreateAsync(mission, token).ConfigureAwait(false);
            await _VoyageCreation.PersistMissionPlaybooksAsync(mission, mission.SelectedPlaybooks, token).ConfigureAwait(false);
            _Logging.Info(_Header + "created mission " + mission.Id + ": " + mission.Title);

            if (!String.IsNullOrEmpty(mission.VesselId))
            {
                Vessel? vessel = dispatchVessel;
                if (vessel != null)
                {
                    bool assigned = await _Missions.TryAssignAsync(mission, vessel, LaunchInBackground, token).ConfigureAwait(false);

                    // Re-read mission from database to get updated status
                    Mission? refreshed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (refreshed != null)
                        mission = refreshed;

                    if (!assigned || mission.Status == MissionStatusEnum.Pending)
                    {
                        _Logging.Warn(_Header + "mission " + mission.Id + " created but could not be assigned to any captain");
                        _RetryDispatchNeeded = true;
                        RequestDispatch();
                    }
                }
                else
                {
                    _Logging.Warn(_Header + "mission " + mission.Id + " created but vessel " + mission.VesselId + " not found for assignment");
                }
            }

            VoyageCreationService.ApplyAdvice(mission, advice, null, null);
            return mission;
        }

        /// <inheritdoc />
        public async Task<ArmadaStatus> GetStatusAsync(CancellationToken token = default)
        {
            return await BuildStatusAsync(null, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ArmadaStatus> GetStatusAsync(AuthContext caller, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (caller.IsAdmin) return await BuildStatusAsync(null, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(caller.TenantId))
            {
                // No tenant means no tenant data; only the server-wide fields are reported.
                ArmadaStatus empty = new ArmadaStatus();
                empty.MemoryPressureDeferrals = System.Threading.Interlocked.Read(ref _MemoryPressureDeferrals);
                if (OnGetRemoteTunnelStatus != null) empty.RemoteTunnel = OnGetRemoteTunnelStatus();
                return empty;
            }

            return await BuildStatusAsync(caller.TenantId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<Mission> CancelMissionAsync(Mission mission, CancellationToken token = default)
        {
            return CancelMissionAsync(mission, null, token);
        }

        /// <inheritdoc />
        public async Task<Mission> CancelMissionAsync(Mission mission, MissionCancelOptions? options, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            MissionStatusEnum cancelStatusBefore = mission.Status;

            await MissionArchive.RecordAsync(_Database.Events, _Database.StageOutcomes, mission, "Cancel", token).ConfigureAwait(false);

            Captain? captain = String.IsNullOrEmpty(mission.CaptainId)
                ? null
                : await _Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
            bool ownsCaptain = captain != null && (captain.HoldsMission(mission.Id) || mission.Status == MissionStatusEnum.Verifying);
            if (ownsCaptain) captain = captain!.ForMission(mission);

            // Stop the process before releasing anything. The stop handler resolves the owning Harbor from the
            // captain's current mission, so it must run while the captain still points at this mission.
            if (ownsCaptain && captain!.ProcessId.HasValue && _Captains.OnStopAgent != null)
            {
                try
                {
                    await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "cancel of mission " + mission.Id + " could not stop the agent for captain " + captain.Id + ": " + ex.Message);
                    throw new InvalidOperationException(
                        "The mission was not cancelled because its agent process (" + captain.Name + ") did not confirm it stopped. "
                        + "Reconnect the owning Harbor and retry the cancel. Detail: " + ex.Message, ex);
                }
            }

            bool stoppedAgent = ownsCaptain && captain!.ProcessId.HasValue;
            mission.ProcessId = null;
            mission.CompletedUtc = DateTime.UtcNow;
            if (options?.FailureKind != null) mission.FailureKind = options.FailureKind;
            if (options?.FailureReason != null) mission.FailureReason = options.FailureReason;
            // Cancelling a cancelled mission changes nothing, and a completed one stays complete.
            if (cancelStatusBefore != MissionStatusEnum.Cancelled && cancelStatusBefore != MissionStatusEnum.Complete)
                await Transitions.TryTransitionAsync(mission, new[] { cancelStatusBefore }, MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false);
            Mission cancelled = mission;
            // A completion still running for the mission (its Definition-of-Done build and tests) is stopped as well.
            _Missions.StopCompletionCommands(mission.Id);
            if (ownsCaptain) await _Database.Captains.TryReleaseFromMissionAsync(captain!.Id, mission.Id, token).ConfigureAwait(false);
            if (cancelStatusBefore != MissionStatusEnum.Cancelled)
            {
                // An operator cancel: triaged External. A running agent was stopped (OperatorStop); otherwise the status
                // was changed by hand (OperatorTransition). A caller with its own reason (a deleted vessel) names the step.
                BlackBoxStepEnum step = options?.BlackBoxStep ?? (stoppedAgent ? BlackBoxStepEnum.OperatorStop : BlackBoxStepEnum.OperatorTransition);
                await BlackBox.RecordMissionFailureAsync(cancelled, cancelStatusBefore, step, context =>
                {
                    context.Captain = captain;
                    context.Reason = "Cancelled by an operator" + (stoppedAgent ? "; the running agent was stopped." : ".");
                    options?.ConfigureCapture?.Invoke(context);
                }, token).ConfigureAwait(false);
            }
            return cancelled;
        }

        /// <inheritdoc />
        public Task RecallCaptainAsync(string captainId, CancellationToken token = default)
        {
            return RecallCaptainAsync(captainId, null, token);
        }

        /// <inheritdoc />
        public async Task RecallCaptainAsync(string captainId, OperatorStopContext? stop, CancellationToken token = default)
        {
            await _Captains.RecallAsync(captainId, null, stop, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task RecallAllAsync(CancellationToken token = default)
        {
            return RecallAllAsync(null, token);
        }

        /// <inheritdoc />
        public async Task RecallAllAsync(OperatorStopContext? stop, CancellationToken token = default)
        {
            _Logging.Warn(_Header + "RECALLING ALL CAPTAINS");

            HashSet<string?> verifyingCaptains = (await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Verifying, token).ConfigureAwait(false)).Select(m => m.CaptainId).ToHashSet();
            List<Captain> workingCaptains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false))
                .Where(c => c.State == CaptainStateEnum.Working || verifyingCaptains.Contains(c.Id)).ToList();

            List<Exception> failures = new List<Exception>();
            foreach (Captain captain in workingCaptains)
            {
                try
                {
                    await _Captains.RecallAsync(captain.Id, null, stop, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error recalling captain " + captain.Id + ": " + ex.ToString());
                    failures.Add(ex);
                }
            }
            if (failures.Count > 0)
                throw new InvalidOperationException("Some captain recalls did not complete or confirm exit. Check the affected assignments and their owning hosts before retrying.", new AggregateException(failures));
        }

        /// <inheritdoc />
        public async Task StopAllAgentProcessesAsync(CancellationToken token = default)
        {
            if (_Captains.OnStopAgent == null) return;

            List<Captain> workingCaptains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false))
                .Where(c => c.State == CaptainStateEnum.Working || c.ActiveMissionCount > 0).ToList();
            if (workingCaptains.Count == 0) return;

            _Logging.Warn(_Header + "shutdown: stopping " + workingCaptains.Count + " agent process(es) so none are orphaned");
            foreach (Captain owner in workingCaptains)
            foreach (Captain captain in await ExpandAssignmentsAsync(owner, token).ConfigureAwait(false))
            {
                if (!captain.ProcessId.HasValue) continue;
                if (OnIsRemoteProcessTracked?.Invoke(captain.ProcessId.Value) == true)
                {
                    _Logging.Info(_Header + "shutdown: leaving Harbor agent running for captain " + captain.Id);
                    continue;
                }
                try
                {
                    await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error stopping agent for captain " + captain.Id + " on shutdown: " + ex.ToString());
                }
            }
        }

        /// <summary>
        /// Ask the dispatcher for a pass (RS-4.5). Returns at once; requests made while a pass is pending coalesce into one.
        /// Raised by mission create, completion, review, cancel, a freed captain, an endpoint breaker reopening, and a
        /// Harbor linking. Without a running dispatcher (see StartDispatcher) the heartbeat still dispatches.
        /// </summary>
        public void RequestDispatch()
        {
            _DispatchWake.Request();
        }

        /// <summary>Wake requests raised since start, including coalesced ones.</summary>
        public long DispatchWakeRequests => _DispatchWake.Requests;

        /// <summary>
        /// Run one dispatch pass now, serialized with the heartbeat and the dispatcher loop. Used at startup and by tests.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the pass found pending missions and capacity to try them.</returns>
        public Task<bool> DispatchOnceAsync(CancellationToken token = default)
        {
            return DispatchPendingMissionsAsync(token);
        }

        /// <summary>
        /// Start the dispatcher loop: one pass per coalesced wake until the token is cancelled. Calling it again while it
        /// runs does nothing.
        /// </summary>
        /// <param name="token">Stops the loop; also the token of each pass.</param>
        public void StartDispatcher(CancellationToken token)
        {
            if (_DispatcherTask != null && !_DispatcherTask.IsCompleted) return;
            _DispatcherTask = Task.Run(() => RunDispatcherAsync(token));
        }

        /// <inheritdoc />
        public async Task HealthCheckAsync(CancellationToken token = default)
        {
            // Each phase is isolated: one that throws is logged and the rest of the tick still runs, so a single bad
            // record cannot stop merge reconciliation, recovery, or dispatch for everything else. Shutdown
            // cancellation still propagates.
            await RunHealthPhaseAsync("reconcile captain slots", () => _Database.Captains.ReconcileMissionSlotsAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("reconcile usage selection estimates", () => new UsageSelectionReservationReconciler(_Database).ReconcileAsync(DateTime.UtcNow, token: token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("adopt unreserved usage executions", () => _Database.CaptainSelections.AdoptUntrackedExecutionsAsync(token: token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("reconcile unreserved usage executions", () => new UsageUntrackedExecutionReconciler(_Database, _Settings).ReconcileAsync(DateTime.UtcNow, token: token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("concurrency invariants", () => _ConcurrencyInvariants.CheckAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("lift expired quarantines", () => LiftExpiredQuarantinesAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("fail interrupted voyage creations", () => FailInterruptedVoyageCreationsAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("release recovered stalled captains", () => ReleaseRecoveredStalledCaptainsAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("relaunch captains whose Harbor reconnected", async () =>
            {
                int relaunched = await _Captains.RetryRelaunchesAwaitingHarborAsync(token).ConfigureAwait(false);
                if (relaunched > 0) _Logging.Info(_Header + "relaunched " + relaunched + " captain(s) whose Harbor reconnected");
            }, token).ConfigureAwait(false);

            await RunHealthPhaseAsync("captain health checks", async () =>
            {
                HashSet<string?> verifyingCaptains = (await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Verifying, token).ConfigureAwait(false)).Select(m => m.CaptainId).ToHashSet();
                List<Captain> workingCaptains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false))
                    .Where(c => c.State == CaptainStateEnum.Working || (c.ActiveMissionCount > 0 && c.State == CaptainStateEnum.Quarantined) || verifyingCaptains.Contains(c.Id)).ToList();
                if (workingCaptains.Count == 0) return;

                _Logging.Debug(_Header + "starting parallel health checks for " + workingCaptains.Count + " working captain(s)");

                List<Task> healthCheckTasks = workingCaptains.Select(captain =>
                    Task.Run(async () =>
                    {
                        try
                        {
                            await HealthCheckAssignmentsAsync(captain, token).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _Logging.Warn(_Header + "error processing health check for captain " + captain.Id + ": " + ex.ToString());
                        }
                    }, token)).ToList();

                await Task.WhenAll(healthCheckTasks).ConfigureAwait(false);

                _Logging.Debug(_Header + "completed parallel health checks for " + workingCaptains.Count + " working captain(s)");
            }, token).ConfigureAwait(false);

            // Safety net: detect orphaned InProgress missions whose captain has moved on.
            // This catches any mission that was left InProgress due to a captain being
            // reassigned before the health check could detect the old process exit.
            await RunHealthPhaseAsync("orphaned mission recovery", () => RecoverOrphanedMissionsAsync(token), token).ConfigureAwait(false);

            // A stage that failed or was cancelled by a path that did not cascade (stopping its captain) must not leave the
            // stages after it Pending forever.
            await RunHealthPhaseAsync("stages behind failed dependencies", async () =>
            {
                int settled = await _Missions.SettleStagesBehindFailedDependenciesAsync(token).ConfigureAwait(false);
                if (settled > 0) _Logging.Info(_Header + "settled the waiting stages of " + settled + " failed or cancelled mission(s)");
            }, token).ConfigureAwait(false);

            // Re-drive pipeline handoffs that dangled: WorkProduced missions whose downstream
            // Pending stage was never prepared and would otherwise never be dispatched.
            await RunHealthPhaseAsync("dangling handoff recovery", async () =>
            {
                int redriven = await _Missions.RecoverDanglingHandoffsAsync(token).ConfigureAwait(false);
                if (redriven > 0)
                {
                    ArmadaMetrics.HandoffsRedriven.Add(redriven);
                    _Logging.Info(_Header + "re-drove " + redriven + " dangling pipeline handoff(s)");
                }
            }, token).ConfigureAwait(false);

            await RunHealthPhaseAsync("missing landing handoff recovery", () => FlagMissingLandingHandoffsAsync(DateTime.UtcNow, token), token).ConfigureAwait(false);

            // Check for completed voyages
            await RunHealthPhaseAsync("voyage completion", async () =>
            {
                List<Voyage> completedVoyages = await _Voyages.CheckCompletionsAsync(_Missions.IsCompletionInFlight, token).ConfigureAwait(false);
                if (OnVoyageComplete == null) return;
                foreach (Voyage completedVoyage in completedVoyages)
                {
                    try { await OnVoyageComplete.Invoke(completedVoyage).ConfigureAwait(false); }
                    catch (Exception ex) { _Logging.Warn(_Header + "error in OnVoyageComplete callback: " + ex.ToString()); }
                }
            }, token).ConfigureAwait(false);

            // Reconcile PullRequestOpen missions: check if their PRs have been merged
            await RunHealthPhaseAsync("pull request reconciliation", () => ReconcilePullRequestMissionsAsync(token), token).ConfigureAwait(false);

            // One landing reconciliation sweep (RS-9.2): one scan of unlanded missions, then each case.
            if (OnLandingReconciliation != null)
            {
                await RunHealthPhaseAsync("landing reconciliation", async () =>
                {
                    int changed = await OnLandingReconciliation.Invoke(token).ConfigureAwait(false);
                    if (changed > 0) _Logging.Info(_Header + "landing reconciliation changed " + changed + " mission(s) or dock(s)");
                }, token).ConfigureAwait(false);
            }

            // Release captains held by missions whose review has gone overdue (dock preserved).
            await RunHealthPhaseAsync("overdue review recovery", () => RecoverOverdueReviewsAsync(token), token).ConfigureAwait(false);

            // Reclaim docks stuck in Provisioned state with no active captain
            await RunHealthPhaseAsync("orphaned dock reclamation", () => ReclaimOrphanedDocksAsync(token), token).ConfigureAwait(false);

            List<Mission>? dispatchSnapshot = null;
            await RunHealthPhaseAsync("pending mission snapshot", async () =>
            {
                DateTime snapshotUtc = DateTime.UtcNow;
                dispatchSnapshot = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending, token).ConfigureAwait(false);
                // Missions that left Pending outside admission (cancelled, deleted, assigned directly) close their waits here.
                await _Missions.ReconcileWaitsAsync(dispatchSnapshot.Select(m => m.Id), snapshotUtc, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            bool dispatchCompleted = false;
            List<MissionAdmissionResult> attempted = new List<MissionAdmissionResult>();
            await RunHealthPhaseAsync("pending mission dispatch", async () =>
            {
                dispatchCompleted = await DispatchPendingMissionsAsync(token, dispatchSnapshot, attempted).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            // The monitor reads the results this pass recorded; it never evaluates admission itself (RS-4.6).
            await RunHealthPhaseAsync("stuck admission observation",
                () => _AdmissionStuck.ObserveAsync(attempted, dispatchCompleted, token), token).ConfigureAwait(false);

            // Captain pool management: auto-spawn if below minimum idle count
            if (_Settings.MinIdleCaptains > 0)
            {
                await RunHealthPhaseAsync("captain pool maintenance", () => MaintainCaptainPoolAsync(token), token).ConfigureAwait(false);
            }

            // Evaluate escalation rules
            if (_Escalation != null)
            {
                await RunHealthPhaseAsync("escalation rules", () => _Escalation.EvaluateAsync(token), token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public Task<int> CloseInterruptedWaitsAsync(CancellationToken token = default) => _Missions.CloseInterruptedWaitsAsync(token);

        /// <inheritdoc />
        public async Task CleanupStaleCaptainsAsync(CancellationToken token = default)
        {
            await _Database.Captains.ReconcileMissionSlotsAsync(token).ConfigureAwait(false);
            List<Captain> workingCaptains = await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Working, token).ConfigureAwait(false);
            if (workingCaptains.Count == 0) return;

            int resetCount = 0;

            foreach (Captain storedCaptain in workingCaptains)
            foreach (Captain captain in await ExpandAssignmentsAsync(storedCaptain, token).ConfigureAwait(false))
            {
                // Verify liveness with PID identity: a process whose start time is later than the
                // mission launch is a recycled PID, not our agent, so the captain is treated as
                // stale rather than left stuck in Working forever.
                Mission? currentMission = null;
                if (!String.IsNullOrEmpty(captain.Assignment?.Id))
                {
                    currentMission = await _Database.Missions.ReadAsync(captain.Assignment!.Id!, token).ConfigureAwait(false);
                }

                if (currentMission?.Status == MissionStatusEnum.Verifying) continue; // Replayed by HealthCheckCaptainAsync after a restart.

                bool processAlive = captain.ProcessId.HasValue &&
                    (OnIsProcessTracked?.Invoke(captain.ProcessId.Value) == true ||
                     OnIsProcessExitHandled?.Invoke(captain.ProcessId.Value) == true ||
                     ProcessSupervisor.IsTrackedProcessAlive(captain.ProcessId.Value, currentMission?.StartedUtc,
                         currentMission?.ProcessStartedPid, currentMission?.ProcessStartedUtc));

                if (processAlive) continue;

                // RS-4.10: the Admiral can stop after an agent process started but before its id reached the captain and
                // mission rows. The launch handler records the process id and exact start time first, so a process that
                // outlived the Admiral is stopped here, before the mission resumes in that dock with a second agent.
                if (currentMission != null && (currentMission.Status == MissionStatusEnum.Assigned || currentMission.Status == MissionStatusEnum.InProgress))
                    StopOrphanedLaunch(currentMission);

                // An Assigned mission that never started an agent process (it was still waiting for its dock or launch
                // when the Admiral stopped) was not interrupted: it goes back to Pending without spending a redispatch
                // attempt, as orphan recovery already does (RS-2.7). A recorded launch intent means a process may have
                // started and worked in the dock, so that mission resumes there as interrupted instead.
                if (currentMission != null && currentMission.Status == MissionStatusEnum.Assigned
                    && !currentMission.ProcessId.HasValue && !currentMission.StartedUtc.HasValue && !currentMission.LaunchIntentUtc.HasValue)
                {
                    MissionStatusEnum observedStatus = currentMission.Status;
                    currentMission.CaptainId = null;
                    currentMission.DockId = null;
                    currentMission.ProcessId = null;
                    if (await Transitions.TryTransitionAsync(currentMission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false))
                        _Logging.Info(_Header + "mission " + currentMission.Id + " never launched before the restart; returned to Pending without charging a redispatch");
                    await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                    resetCount++;
                    continue;
                }

                // Dead local agents (or a Harbor job with no recoverable ownership record) represent an actual
                // interruption. Resume in the existing dock instead of quietly provisioning a fresh generation.
                if (currentMission != null && (currentMission.Status == MissionStatusEnum.InProgress || currentMission.Status == MissionStatusEnum.Assigned))
                {
                    if (currentMission.RedispatchAttempts < InterruptedRedispatchLimit)
                        await HandleInterruptedProcessExitAsync(captain, currentMission, currentMission.Id, -1, token).ConfigureAwait(false);
                    else
                        await HandleTerminalProcessExitFailureAsync(captain, currentMission, currentMission.Id, "Restart recovery limit reached after Admiral interruption", RuntimeFailureKindEnum.Transient, token,
                            step: BlackBoxStepEnum.Interrupted).ConfigureAwait(false);
                    resetCount++;
                    continue;
                }

                // Reset active missions back to Pending for re-dispatch
                List<Mission> captainMissions = await _Database.Missions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false);
                List<Mission> activeMissions = captainMissions.Where(m =>
                    m.Status == MissionStatusEnum.InProgress ||
                    m.Status == MissionStatusEnum.Assigned).ToList();

                foreach (Mission mission in activeMissions)
                {
                    MissionStatusEnum interruptedFrom = mission.Status;
                    mission.RedispatchAttempts++;
                    mission.CaptainId = null;
                    mission.ProcessId = null;
                    mission.StartedUtc = null;
                    // Preserve DockId and BranchName so the next captain can continue
                    // from partial work in the existing worktree

                    if (!await Transitions.TryTransitionAsync(mission, new[] { interruptedFrom }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) continue;

                    if (!String.IsNullOrEmpty(mission.DockId))
                    {
                        _Logging.Info(_Header + "preserved dock " + mission.DockId + " for mission " + mission.Id + " (branch: " + (mission.BranchName ?? "none") + ")");

                        await EmitEventAsync("mission.dock_preserved", "Dock preserved for re-dispatch: " + mission.Id,
                            entityType: "mission", entityId: mission.Id,
                            missionId: mission.Id, token: token).ConfigureAwait(false);
                    }
                    else
                    {
                        _Logging.Info(_Header + "reset stale mission " + mission.Id + " to Pending (no dock to preserve)");
                    }
                }

                // Reset captain to Idle
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                resetCount++;
                _Logging.Info(_Header + "reset stale captain " + captain.Id + " to Idle on startup (process " + (captain.ProcessId?.ToString() ?? "null") + " not running)");
            }

            if (resetCount > 0)
            {
                _Logging.Info(_Header + "startup cleanup: reset " + resetCount + " stale captain(s) to Idle");

                // Dispatch any pending missions that were freed up
                RequestDispatch();
            }
        }

        private void StopOrphanedLaunch(Mission mission)
        {
            if (!mission.ProcessStartedPid.HasValue || !mission.ProcessStartedUtc.HasValue) return;
            if (OnIsProcessTracked?.Invoke(mission.ProcessStartedPid.Value) == true) return;
            if (ProcessSupervisor.StopIfVerified(mission.ProcessStartedPid.Value, mission.ProcessStartedUtc.Value))
                _Logging.Warn(_Header + "stopped agent process " + mission.ProcessStartedPid.Value + " for mission " + mission.Id
                    + ", left running by an earlier Admiral run before its launch was recorded");
        }

        /// <inheritdoc />
        /// <inheritdoc />
        public Task<AutoLandDecision?> EvaluateAutoLandAsync(string missionId, CancellationToken token = default)
        {
            return _Missions.EvaluateAutoLandAsync(missionId, token);
        }

        /// <inheritdoc />
        public Task<DispatchValidationResult> ValidateDispatchAsync(
            string? objectiveId,
            string? pipelineId,
            string? pipelineName,
            string? vesselId,
            int missionCount,
            bool allowBareVoyage,
            CancellationToken token = default)
        {
            return _VoyageCreation.ValidateAsync(objectiveId, pipelineId, pipelineName, vesselId, missionCount, allowBareVoyage, token);
        }

        /// <summary>
        /// Handle an agent process exit: reconcile the captain and mission state for the exited process.
        /// </summary>
        /// <param name="processId">Operating-system process id that exited.</param>
        /// <param name="exitCode">Process exit code, or null when unavailable.</param>
        /// <param name="captainId">Captain identifier associated with the process.</param>
        /// <param name="missionId">Mission identifier associated with the process.</param>
        /// <param name="token">Cancellation token.</param>
        public Task HandleProcessExitAsync(int processId, int? exitCode, string captainId, string missionId, CancellationToken token = default)
        {
            return HandleProcessExitAsync(processId, RuntimeFailureClassifier.Decide(exitCode, null), captainId, missionId, token);
        }

        /// <summary>
        /// Handle an agent process exit with its typed exit outcome: reconcile the captain and mission state for the
        /// exited process. Quarantine, stall, and crash-loop decisions read <see cref="RuntimeExitInfo.FailureKind"/>,
        /// decided once from the exit code and the structured provider error; output text is never searched.
        /// </summary>
        /// <param name="processId">Operating-system process id that exited.</param>
        /// <param name="exitInfo">Typed exit outcome.</param>
        /// <param name="captainId">Captain identifier associated with the process.</param>
        /// <param name="missionId">Mission identifier associated with the process.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task HandleProcessExitAsync(int processId, RuntimeExitInfo exitInfo, string captainId, string missionId, CancellationToken token = default)
        {
            if (exitInfo == null) throw new ArgumentNullException(nameof(exitInfo));
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));

            // While this runs (it can verify the stage for many minutes) the health check leaves the process alone.
            _ExitsInProgress.AddOrUpdate(processId, 1, (_, count) => count + 1);
            // An unreachable or stop-pending captain is settled by its exit.
            await _LinkMonitor.CloseEpisodeOnExitAsync(captainId, missionId, processId, token).ConfigureAwait(false);
            StageAttemptCapture capture = new StageAttemptCapture { MissionId = missionId, ExitCode = exitInfo.ExitCode, RuntimeFailureKind = exitInfo.FailureKind };
            try
            {
                await HandleProcessExitCoreAsync(processId, exitInfo, captainId, missionId, capture, token).ConfigureAwait(false);
            }
            finally
            {
                if (_ExitsInProgress.AddOrUpdate(processId, 0, (_, count) => count - 1) <= 0) _ExitsInProgress.TryRemove(processId, out _);
                // One outcome per claimed exit, recorded after Armada has acted on it so the disposition is known.
                if (capture.Claimed && !token.IsCancellationRequested)
                    await _StageOutcomes.RecordAttemptAsync(capture, token).ConfigureAwait(false);
            }
        }

        private async Task HandleProcessExitCoreAsync(int processId, RuntimeExitInfo exitInfo, string captainId, string missionId, StageAttemptCapture capture, CancellationToken token)
        {
            int? exitCode = exitInfo.ExitCode;

            // System-scoped: process exit handler receives only IDs with no tenant context;
            // tenant is unknown until the entity is read.
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null)
            {
                _Logging.Warn(_Header + "captain " + captainId + " not found during process exit handling");
                return;
            }

            // Use captain's tenant to scope the mission read when available.
            // Fall back to unscoped read if tenant-scoped read fails (tenant mismatch).
            Mission? mission = null;
            if (!String.IsNullOrEmpty(captain.TenantId))
            {
                mission = await _Database.Missions.ReadAsync(captain.TenantId, missionId, token).ConfigureAwait(false);
            }
            if (mission == null)
            {
                mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            }
            if (mission == null)
            {
                _Logging.Warn(_Header + "mission " + missionId + " not found during process exit handling");
                return;
            }

            // A fast in-process captain (an ApiEndpoint loop against a quick or failing endpoint) can exit before
            // the launch path records the mission as InProgress. Assigned cannot move to WorkProduced or Failed, and
            // the launch would then overwrite the outcome with InProgress, leaving the mission stuck with no process.
            // Wait briefly for the launch to be recorded before handling the exit.
            if (mission.Status == MissionStatusEnum.Assigned)
            {
                // Measured on the monotonic clock: a wall-clock deadline expired at once when the host slept and woke,
                // and the exit was then handled against a mission the launch path was about to mark InProgress.
                long waitStarted = _Time.GetTimestamp();
                TimeSpan waitFor = TimeSpan.FromSeconds(30);
                while (mission != null && mission.Status == MissionStatusEnum.Assigned && _Time.GetElapsedTime(waitStarted) < waitFor)
                {
                    await Task.Delay(100, token).ConfigureAwait(false);
                    mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
                }

                if (mission == null)
                {
                    _Logging.Warn(_Header + "mission " + missionId + " disappeared while waiting for its launch to be recorded");
                    return;
                }

                if (mission.Status == MissionStatusEnum.Assigned)
                    _Logging.Warn(_Header + "mission " + missionId + " is still Assigned 30s after agent process " + processId + " exited; handling the exit anyway");

                Captain? refreshedCaptain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
                if (refreshedCaptain != null) captain = refreshedCaptain;
            }

            if (mission.Status == MissionStatusEnum.Verifying)
            {
                int? retained = await _Database.Captains.ReadMissionProcessAsync(captain.Id, mission.Id, token).ConfigureAwait(false);
                if (retained == processId)
                    await FinishVerificationAsync(captain.ForMission(mission), mission, processId, capture, token).ConfigureAwait(false);
                return;
            }

            // If the mission is already in a terminal state, nothing to do: the health check
            // or another handler already processed this completion/failure.
            if (MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                _Logging.Debug(_Header + "mission " + missionId + " already in terminal/post-work state " + mission.Status + ", skipping process exit handling");
                return;
            }

            // If the captain is no longer working on this mission, skip
            if (!captain.HoldsMission(missionId))
            {
                _Logging.Debug(_Header + "captain " + captainId + " is no longer assigned to mission " + missionId + ", skipping process exit handling");
                return;
            }

            captain = captain.ForMission(mission);

            // Exactly one handler owns a process exit. The claim is a conditional write on the mission's recorded
            // process, so a concurrent health check (or an exit from an earlier attempt) cannot also act on it.
            string? exitUsageExecutionKey = mission.UsageAdmissionExecutionKey;
            if (!await _Database.Missions.TryClaimProcessExitAsync(missionId, processId, token).ConfigureAwait(false))
            {
                _Logging.Debug(_Header + "exit of agent process " + processId + " for mission " + missionId + " is already handled or belongs to an earlier attempt -- skipping");
                return;
            }

            capture.Claimed = true;
            capture.Captain = captain;
            capture.StatusBefore = mission.Status;
            capture.OutputRepairAttemptsBefore = mission.OutputRepairAttempts;
            capture.RedispatchAttemptsBefore = mission.RedispatchAttempts;
            capture.StartedUtc = mission.StartedUtc;
            capture.DockId = mission.DockId;
            capture.EndedUtc = DateTime.UtcNow;
            mission.ProcessId = null;
            Mission? exitSnapshot = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (exitSnapshot == null || exitSnapshot.ProcessId.HasValue || exitSnapshot.StartedUtc != mission.StartedUtc
                || MissionStateMachine.IsTerminalOrPostWork(exitSnapshot.Status)) return;
            mission = exitSnapshot;

            try { await new UsageSelectionCooldownService(_Database, _Settings).RecordAsync(mission, exitInfo, exitUsageExecutionKey, DateTime.UtcNow, token).ConfigureAwait(false); }
            catch (System.Data.Common.DbException) { _Logging.Warn(_Header + "shared-account cooldown could not be persisted for mission " + mission.Id + "; retaining captain quarantine"); }

            await EmitEventAsync("captain.process_exited",
                "Agent process " + processId + " exited with code " + (exitCode?.ToString() ?? "unknown") + " for captain " + captain.Name,
                entityType: "captain", entityId: captain.Id,
                captainId: captain.Id, missionId: missionId,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);

            // Feed the shared endpoint circuit breaker: a clean run closes it, an endpoint-level failure (the model
            // server unreachable, overloaded or missing the model) counts toward opening it. Task failures and crashes
            // say nothing about the endpoint.
            try
            {
                if (exitCode == 0)
                    await _Missions.RecordEndpointOutcomeAsync(captain, true, token).ConfigureAwait(false);
                else if (exitInfo.FailureKind == RuntimeFailureKindEnum.Transient || exitInfo.FailureKind == RuntimeFailureKindEnum.ModelUnavailable)
                    await _Missions.RecordEndpointOutcomeAsync(captain, false, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not record the endpoint outcome for captain " + captain.Id + ": " + ex.Message);
            }

            if (exitCode == 0)
            {
                // A local model that says it is done is checked first: when the vessel's build or unit tests fail in
                // the dock, the captain is resumed with the output (or the stage escalated to the voyage's planner)
                // instead of handing broken code to the next stage.
                if (mission != null)
                {
                    Mission? claimed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (claimed == null || claimed.ProcessId.HasValue || claimed.StartedUtc != mission.StartedUtc
                        || (claimed.Status != MissionStatusEnum.InProgress && claimed.Status != MissionStatusEnum.Testing)) return;
                    DateTime claimVersion = claimed.LastUpdateUtc;
                    if (claimed.CaptainId == null)
                    {
                        // The explicit execution owner was checked above; retain this mission’s recovery budget too.
                        claimed.CaptainId = captain.Id;
                        claimed.StallRecoveryAttempts = Math.Max(claimed.StallRecoveryAttempts, captain.RecoveryAttempts);
                    }
                    MissionTransitionRequest verifying = new MissionTransitionRequest { To = MissionStatusEnum.Verifying, ExpectedLastUpdateUtc = claimVersion };
                    verifying.AllowedFrom.Add(MissionStatusEnum.InProgress);
                    verifying.AllowedFrom.Add(MissionStatusEnum.Testing);
                    if (!await Transitions.TryTransitionAsync(claimed, verifying, token).ConfigureAwait(false)) return;
                    mission = await _Database.Missions.ReadAsync(claimed.Id, token).ConfigureAwait(false);
                    if (mission == null || mission.Status != MissionStatusEnum.Verifying) return;
                    await FinishVerificationAsync(captain, mission, processId, capture, token).ConfigureAwait(false);
                    return;
                }

                // Clean exit: delegate to the normal completion flow
                await ForgetTransientOutageAsync(missionId).ConfigureAwait(false);
                _MalformedToolCallExits.TryRemove(missionId, out int _);
                _IterationLimitExits.TryRemove(missionId, out int _);
                _Logging.Info(_Header + "agent process " + processId + " exited cleanly for mission " + missionId + ", handling completion");
                await _Missions.HandleClaimedCompletionAsync(captain, missionId, mission!.LastUpdateUtc, token).ConfigureAwait(false);
            }
            else
            {
                // Non-zero or unknown exit code: fail the mission deterministically.
                // Process exits should not bounce between recovery paths; preserve the
                // captured runtime error, halt the voyage, and only stall the captain
                // when the failure indicates the runtime itself is unavailable.
                _Logging.Warn(_Header + "agent process " + processId + " exited with code " + (exitCode?.ToString() ?? "unknown") + " for mission " + missionId);

                // UT-01: a bound captain's auth failure or unexplained exit may mean its login signed out since the last
                // scheduled check. When a probe now finds it signed out, the mission goes back to routing (another login
                // within its target, or a wait for a strict login target) and the voyage keeps running.
                if (mission != null && await TryRerouteAfterLoginSignOutAsync(captain, mission, missionId, exitInfo, token).ConfigureAwait(false))
                {
                    RequestDispatch();
                    return;
                }

                // RS-5.10: RecoveryPolicyEngine decides; this path gathers the facts and carries out the first step it can.
                string failureReason = exitInfo.Describe();
                RecoveryPolicy policy = await RecoveryPolicyResolver.ResolveAsync(_Database, _Settings, captain, token).ConfigureAwait(false);
                RecoveryDecision decision = await DecideRuntimeExitAsync(captain, mission, missionId, exitCode, exitInfo, policy, token).ConfigureAwait(false);
                foreach (RecoveryStep step in decision.Steps)
                {
                    if (mission == null) break;
                    if (step.Action == RecoveryActionEnum.Redispatch)
                    {
                        // A negative exit code is an interruption (the runtime maps OperationCanceledException from a stop or
                        // shutdown to -1, and a vanished PID reports -1). Re-dispatch it (bounded by MaxNoOpRedispatchAttempts)
                        // so a server or Harbor restart does not fail an otherwise-fine pipeline.
                        await HandleInterruptedProcessExitAsync(captain, mission, missionId, exitCode!.Value, token).ConfigureAwait(false);
                        RequestDispatch();
                        return;
                    }
                    if (step.Action == RecoveryActionEnum.Resume)
                    {
                        // Relaunch the captain in the same dock, where its edits so far still are, with a note about the
                        // earlier attempt. A transient failure waits a backoff first.
                        if (await TryResumeInPlaceAsync(captain, mission, failureReason, token,
                            exitInfo.FailureKind == RuntimeFailureKindEnum.Transient ? TransientResumeDelay(captain.RecoveryAttempts, exitInfo.ProviderError?.RetryAfterSeconds) : TimeSpan.Zero).ConfigureAwait(false))
                            return;
                        continue;
                    }
                    if (step.Action == RecoveryActionEnum.Escalate)
                    {
                        // Hand the attempt, on the same branch with the work so far, to the next rung of the escalation ladder.
                        string trigger = step.Reason == null ? failureReason : failureReason + " (" + step.Reason + ")";
                        if (await TryEscalateAsync(captain, mission, EscalationTrigger(trigger, exitInfo), capture, token).ConfigureAwait(false))
                        {
                            _MalformedToolCallExits.TryRemove(missionId, out int _);
                            _IterationLimitExits.TryRemove(missionId, out int _);
                            RequestDispatch();
                            return;
                        }
                        continue;
                    }
                    break;
                }

                // Provider usage-limit / auth failures will just fail again immediately, and a crash loop (N non-clean
                // failures inside the window) means the captain keeps dying on work: quarantine it out of the dispatch
                // pool. The decision is made before the captain is released, so it goes straight from Working to
                // Quarantined and is never Idle in between.
                RuntimeFailureKindEnum failureKind = exitInfo.FailureKind;
                bool quarantine = failureKind == RuntimeFailureKindEnum.UsageLimit || failureKind == RuntimeFailureKindEnum.AuthFailure
                    || (exitCode >= 0 && (failureKind == RuntimeFailureKindEnum.Crash || failureKind == RuntimeFailureKindEnum.Unclassified) && RecordCrashAndCheckLoop(captainId));
                await HandleTerminalProcessExitFailureAsync(captain, mission, missionId, failureReason, exitInfo.FailureKind, token,
                    null, quarantine, exitInfo.ProviderError,
                    step: exitCode < 0 ? BlackBoxStepEnum.RedispatchExhausted : null, exitCode: exitCode).ConfigureAwait(false);
            }

            // Try to dispatch any pending missions now that capacity may have freed up
            RequestDispatch();
        }

        /// <summary>
        /// Return quarantined captains whose window has passed to the Idle pool so they can pick up work.
        /// </summary>
        private async Task ReleaseRecoveredStalledCaptainsAsync(CancellationToken token)
        {
            // A captain is marked Stalled after a provider condition (usage limit, auth failure, model unavailable).
            // Those usually clear on their own; without this a Stalled captain never takes work again, and every
            // persona routed only to it (with Wait) stays Pending indefinitely.
            List<Captain> stalled = await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Stalled, token).ConfigureAwait(false);
            foreach (Captain captain in stalled)
            {
                if (captain.ActiveMissionCount > 0 || captain.CurrentSessionId != null) continue;
                if (DateTime.UtcNow - captain.LastUpdateUtc < _StalledCaptainRetryAfter) continue;

                await _Database.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Idle, token).ConfigureAwait(false);
                _Logging.Info(_Header + "returned stalled captain " + captain.Id + " to Idle after " + _StalledCaptainRetryAfter.TotalMinutes.ToString("0") + " minutes; it is tried again with the next mission");
                await EmitEventAsync("captain.stall_released", "Captain " + captain.Name + " returned to Idle after being stalled for " + _StalledCaptainRetryAfter.TotalMinutes.ToString("0") + " minutes",
                    entityType: "captain", entityId: captain.Id, captainId: captain.Id, token: token).ConfigureAwait(false);
            }
        }

        // RS-4.3: a Building voyage that no creation in this process is writing was interrupted (the create threw, or the
        // Admiral stopped part-way). None of its missions was admitted; they are cancelled and the voyage fails.
        private async Task FailInterruptedVoyageCreationsAsync(CancellationToken token)
        {
            List<Voyage> building = await _Database.Voyages.EnumerateByStatusAsync(VoyageStatusEnum.Building, token).ConfigureAwait(false);
            foreach (Voyage voyage in building)
            {
                if (_VoyageCreation.IsCreating(voyage.Id)) continue;
                const string reason = "Voyage creation did not finish (an error or a restart while its missions were being written); nothing was started.";
                List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
                int cancelled = 0;
                foreach (Mission mission in missions.Where(m => m.Status == MissionStatusEnum.Pending))
                {
                    try
                    {
                        await CancelMissionAsync(mission, new MissionCancelOptions
                        {
                            BlackBoxStep = BlackBoxStepEnum.VoyageParentNotRunnable,
                            FailureKind = MissionFailureKindEnum.Infra,
                            FailureReason = reason,
                            ConfigureCapture = context => context.Reason = reason
                        }, token).ConfigureAwait(false);
                        cancelled++;
                    }
                    catch (InvalidOperationException ex)
                    {
                        _Logging.Warn(_Header + "could not cancel mission " + mission.Id + " of interrupted voyage " + voyage.Id + ": " + ex.Message);
                    }
                }

                Voyage? current = await _Database.Voyages.ReadAsync(voyage.Id, token).ConfigureAwait(false);
                if (current == null) continue;
                VoyageStatusEnum statusBefore = VoyageStatusEnum.Building;
                current.Status = VoyageStatusEnum.Failed;
                current.CompletedUtc = DateTime.UtcNow;
                current.LastUpdateUtc = DateTime.UtcNow;
                current = await _Database.Voyages.UpdateAsync(current, token).ConfigureAwait(false);
                await BlackBox.RecordVoyageFailureAsync(current, statusBefore, BlackBoxStepEnum.Halted, reason, null, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "voyage " + voyage.Id + " was still Building with no creation running; failed it and cancelled " + cancelled + " of " + missions.Count + " mission(s)");
            }
        }

        private async Task LiftExpiredQuarantinesAsync(CancellationToken token)
        {
            List<Captain> quarantined = await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Quarantined, token).ConfigureAwait(false);
            foreach (Captain captain in quarantined)
            {
                if (!captain.QuarantineUntilUtc.HasValue || captain.QuarantineUntilUtc.Value > DateTime.UtcNow) continue;

                captain.State = CaptainStateEnum.Idle;
                captain.QuarantineUntilUtc = null;
                captain.QuarantineReason = null;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
                _Logging.Info(_Header + "lifted quarantine for captain " + captain.Id);
                await EmitEventAsync("captain.quarantine_lifted", "Captain " + captain.Name + " quarantine lifted",
                    entityType: "captain", entityId: captain.Id, captainId: captain.Id, token: token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Move a captain into the Quarantined state for the configured window so tier selection stops
        /// handing it work until its provider condition clears. Re-reads the captain to override any
        /// release-to-Idle that just happened during failure handling.
        /// </summary>
        /// <summary>
        /// Record a captain crash and report whether it has now crashed at least the configured threshold of
        /// times within the configured window (a crash loop). Clears the record once the loop is detected so
        /// the counter restarts after quarantine. Tracking is in-memory: a restart resets the counter, which
        /// is the intended behavior for a fresh process.
        /// </summary>
        internal bool RecordCrashAndCheckLoop(string captainId)
        {
            int threshold = _Settings.CaptainCrashLoopThreshold;
            if (threshold <= 0) return false;

            // Crash times are monotonic timestamps: on the wall clock a sleep/wake jump between two crashes pushed the
            // earlier one out of the window, and a backward step kept old crashes in it.
            long now = _Time.GetTimestamp();
            TimeSpan window = TimeSpan.FromMinutes(Math.Max(1, _Settings.CaptainCrashLoopWindowMinutes));

            List<long> times = _CaptainCrashTimes.GetOrAdd(captainId, _ => new List<long>());
            lock (times)
            {
                times.RemoveAll(t => _Time.GetElapsedTime(t, now) > window);
                times.Add(now);
                if (times.Count >= threshold)
                {
                    times.Clear();
                    return true;
                }
                return false;
            }
        }

        private async Task QuarantineCaptainAsync(string captainId, RuntimeFailureKindEnum kind, CancellationToken token, RuntimeProviderError? providerError = null)
        {
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null) return;

            string reason = kind switch
            {
                RuntimeFailureKindEnum.AuthFailure => "provider auth failure",
                RuntimeFailureKindEnum.Crash => "crash loop",
                RuntimeFailureKindEnum.Unclassified => "crash loop",
                _ => "provider usage limit"
            };

            // Prefer the provider's stated reset time (from the structured provider error: an explicit reset time
            // or Retry-After) over the configured backoff, but never trust an out-of-range value into the window.
            DateTime nowUtc = DateTime.UtcNow;
            DateTime until = nowUtc.AddMinutes(_Settings.CaptainQuarantineMinutes);
            if (ProviderResetParser.TryGetResetUtc(providerError, nowUtc, out DateTime? resetUtc) && resetUtc.HasValue)
            {
                until = resetUtc.Value;
                reason += " (provider reset time)";
            }

            captain.State = CaptainStateEnum.Quarantined;
            captain.QuarantineReason = reason;
            captain.QuarantineUntilUtc = until;
            captain.Assignment = null;
            captain.ProcessId = null;
            captain.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);

            _Logging.Warn(_Header + "quarantined captain " + captain.Id + " (" + reason + ") until " + captain.QuarantineUntilUtc.Value.ToString("o"));
            await EmitEventAsync("captain.quarantined",
                "Captain " + captain.Name + " quarantined: " + reason,
                entityType: "captain", entityId: captain.Id, captainId: captain.Id, token: token).ConfigureAwait(false);

            // A usage limit belongs to the captain's runtime login: its idle siblings on that login wait for the same
            // reset, and captains on other logins keep working.
            if (kind == RuntimeFailureKindEnum.UsageLimit && captain.LoginId != null)
            {
                string siblingReason = reason + " on shared login";
                List<Captain> siblings = await RuntimeLoginSiblingQuarantine.QuarantineAsync(_Database, captain, siblingReason, until, token).ConfigureAwait(false);
                RuntimeLoginTelemetry.Cooldown(captain.Runtime, siblings.Count + 1);
                foreach (Captain sibling in siblings)
                {
                    _Logging.Warn(_Header + "quarantined captain " + sibling.Id + " (" + siblingReason + ") until " + until.ToString("o"));
                    await EmitEventAsync("captain.quarantined",
                        "Captain " + sibling.Name + " quarantined: " + siblingReason,
                        entityType: "captain", entityId: sibling.Id, captainId: sibling.Id, token: token).ConfigureAwait(false);
                }
            }
        }

        #endregion

        #region Private-Methods

        private static bool IsReusedRecordedProcess(int processId, Mission? mission)
        {
            // Only an exact start time recorded for this very process id can prove reuse here; without one these checks
            // keep their existing plain liveness behavior.
            if (mission?.ProcessStartedPid != processId || !mission.ProcessStartedUtc.HasValue) return false;
            return ProcessSupervisor.CheckIdentity(processId, null, mission.ProcessStartedPid, mission.ProcessStartedUtc) == ProcessIdentityEnum.Reused;
        }

        /// <summary>
        /// Build the status summary across every tenant (null) or for one tenant.
        /// </summary>
        private async Task<ArmadaStatus> BuildStatusAsync(string? tenantId, CancellationToken token)
        {
            ArmadaStatus status = new ArmadaStatus();
            bool scoped = !String.IsNullOrEmpty(tenantId);

            // Captain counts
            List<Captain> allCaptains = scoped
                ? await _Database.Captains.EnumerateAsync(tenantId!, token).ConfigureAwait(false)
                : await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false);
            status.TotalCaptains = allCaptains.Count;
            status.IdleCaptains = allCaptains.Count(c => c.State == CaptainStateEnum.Idle);
            status.WorkingCaptains = allCaptains.Count(c => c.State == CaptainStateEnum.Working);
            status.StalledCaptains = allCaptains.Count(c => c.State == CaptainStateEnum.Stalled);

            // Mission counts by status
            Dictionary<MissionStatusEnum, int> missionCounts = scoped
                ? await _Database.Missions.CountByStatusAsync(tenantId!, token).ConfigureAwait(false)
                : await _Database.Missions.CountByStatusAsync(token).ConfigureAwait(false);
            foreach (KeyValuePair<MissionStatusEnum, int> kvp in missionCounts)
            {
                if (kvp.Value > 0) status.MissionsByStatus[kvp.Key.ToString()] = kvp.Value;
            }

            // Active voyage counts, counted in the database (a one-row page carries the exact total). The voyages
            // themselves are read one page at a time through IVoyageService.EnumerateProgressAsync.
            status.InProgressVoyages = await CountVoyagesAsync(tenantId, VoyageStatusEnum.InProgress, token).ConfigureAwait(false);
            status.OpenVoyages = await CountVoyagesAsync(tenantId, VoyageStatusEnum.Open, token).ConfigureAwait(false);
            status.ActiveVoyages = status.InProgressVoyages + status.OpenVoyages;
            status.MemoryPressureDeferrals = System.Threading.Interlocked.Read(ref _MemoryPressureDeferrals);

            // Recent signals
            status.RecentSignals = scoped
                ? await _Database.Signals.EnumerateRecentAsync(tenantId!, ArmadaStatus.RecentSignalCount, token).ConfigureAwait(false)
                : await _Database.Signals.EnumerateRecentAsync(ArmadaStatus.RecentSignalCount, token).ConfigureAwait(false);

            if (OnGetRemoteTunnelStatus != null)
            {
                status.RemoteTunnel = OnGetRemoteTunnelStatus();
            }

            return status;
        }

        private async Task<int> CountVoyagesAsync(string? tenantId, VoyageStatusEnum voyageStatus, CancellationToken token)
        {
            EnumerationQuery query = new EnumerationQuery { PageNumber = 1, PageSize = CollectionLimits.MinPageSize, Status = voyageStatus.ToString() };
            EnumerationResult<Voyage> page = !String.IsNullOrEmpty(tenantId)
                ? await _Database.Voyages.EnumerateAsync(tenantId!, query, token).ConfigureAwait(false)
                : await _Database.Voyages.EnumerateAsync(query, token).ConfigureAwait(false);
            return (int)Math.Min(int.MaxValue, page.TotalRecords);
        }

        /// <summary>
        /// Process health check for a single captain. Isolated so exceptions in one captain
        /// do not prevent processing of other captains.
        /// </summary>
        private async Task HealthCheckCaptainAsync(Captain captain, CancellationToken token)
        {
            // Exit handling owns stage checks and resume, including the period with no replacement PID.
            // Check before releasing a post-work captain, not only before probing its old process.
            if ((!String.IsNullOrEmpty(captain.Assignment?.Id) && _ResumingMissions.ContainsKey(captain.Assignment!.Id!))
                || (captain.ProcessId.HasValue && _ExitsInProgress.ContainsKey(captain.ProcessId.Value))) return;

            // Look up the mission carried by this explicit runtime context
            Mission? mission = null;
            if (!String.IsNullOrEmpty(captain.Assignment?.Id))
            {
                mission = await _Database.Missions.ReadAsync(captain.Assignment!.Id!, token).ConfigureAwait(false);
            }

            if (mission?.Status == MissionStatusEnum.Verifying)
            {
                if (captain.ProcessId.HasValue)
                    await HandleProcessExitAsync(captain.ProcessId.Value, 0, captain.Id, mission.Id, token).ConfigureAwait(false);
                return;
            }

            if (mission != null && mission.Status == MissionStatusEnum.WorkProduced)
            {
                TimeSpan workProducedAge = DateTime.UtcNow - mission.LastUpdateUtc;
                if (workProducedAge < _WorkProducedReleaseGracePeriod)
                {
                    _Logging.Debug(_Header + "captain " + captain.Id + " mission " + captain.Assignment?.Id +
                        " is freshly WorkProduced (" + workProducedAge.TotalSeconds.ToString("F1") +
                        "s) - deferring captain release while handoff/landing completes");
                    return;
                }
            }

            // Check for terminal mission state (e.g. server restart between completion and release)
            if (mission != null &&
                MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                _Logging.Warn(_Header + "captain " + captain.Id + " has terminal/post-work mission " + captain.Assignment?.Id + " (status: " + mission.Status + ") - releasing to Idle");
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                return;
            }

            bool isActive = mission != null &&
                (mission.Status == MissionStatusEnum.InProgress ||
                 mission.Status == MissionStatusEnum.Assigned ||
                 mission.Status == MissionStatusEnum.Review ||
                 mission.Status == MissionStatusEnum.Testing);

            if (!isActive && captain.ProcessId == null)
            {
                // Orphaned captain - Working state but no active mission and no process.
                _Logging.Warn(_Header + "captain " + captain.Id + " is Working but has no active mission or process - releasing to Idle");
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                return;
            }

            // Determine the process ID to check
            int? processId = captain.ProcessId ?? mission?.ProcessId;
            if (processId.HasValue && OnIsProcessAwaitingReconnect?.Invoke(processId.Value) == true) return;

            // A stall-recovery relaunch that was refused (requireHarborForLaunch with the user's Harbor offline) leaves
            // the captain Working on its active mission with no process and a spent recovery attempt. Treat it as a
            // live but silent process so the stall check below retries recovery (the Harbor may have reconnected) or
            // fails the mission once the attempts run out.
            bool awaitingRecoveryRelaunch = processId == null && isActive && captain.RecoveryAttempts > 0;
            if (processId == null && !awaitingRecoveryRelaunch) return;

            bool isAlive = false;
            int exitCode = -1;

            if (awaitingRecoveryRelaunch)
            {
                isAlive = true;
            }
            // A process this admiral launched and still tracks is owned by its runtime's exit callback, which reports the
            // real outcome. Probing the OS here would misread an in-process ApiEndpoint loop (synthetic process id) or a
            // Harbor-hosted process as vanished and race the callback with a second, conflicting exit decision.
            else if (OnIsProcessTracked != null && OnIsProcessTracked(processId!.Value))
            {
                isAlive = true;
            }
            else if (_ExitsInProgress.ContainsKey(processId!.Value))
            {
                // This admiral's exit handler for the process is still running (a stage check can take many minutes):
                // it owns the outcome for as long as it runs, beyond the time-limited handled-exit record below.
                _Logging.Debug(_Header + "captain " + captain.Id + " process " + processId + " exit is still being handled -- skipping");
                return;
            }
            else if (OnIsProcessExitHandled != null && OnIsProcessExitHandled(processId!.Value))
            {
                // The exit callback already fired for this process: its async handler owns the outcome, so the
                // health check must not race it with a second, conflicting decision.
                _Logging.Debug(_Header + "captain " + captain.Id + " process " + processId +
                    " exit callback already fired -- skipping health check to avoid racing its handler");
                return;
            }
            else
            {
                try
                {
                    System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(processId!.Value);
                    if (process.HasExited)
                    {
                        isAlive = false;
                        try { exitCode = process.ExitCode; }
                        catch { }
                    }
                    else if (IsReusedRecordedProcess(processId.Value, mission))
                    {
                        // The id belongs to a later process than the recorded local launch: the agent is gone.
                        _Logging.Warn(_Header + "captain " + captain.Id + " process " + processId + " is a later process reusing the agent's id; treating the agent as exited");
                        isAlive = false;
                    }
                    else
                    {
                        isAlive = true;
                    }
                }
                catch (ArgumentException)
                {
                    // A missing PID could mean the agent crashed, was killed externally, or the OS
                    // recycled the PID. Only a confirmed clean exit should be treated as success.
                    isAlive = false;
                    exitCode = -1;
                }
            }

            string missionId = captain.Assignment?.Id ?? "unknown";

            if (!isAlive && exitCode != 0 && mission != null && mission.ProcessId.HasValue)
            {
                // Claim the exit so the callback (or a second health check) cannot also handle it.
                if (!await _Database.Missions.TryClaimProcessExitAsync(mission.Id, processId!.Value, token).ConfigureAwait(false))
                {
                    _Logging.Debug(_Header + "captain " + captain.Id + " process " + processId + " exit for mission " + mission.Id + " is already handled or belongs to an earlier attempt -- skipping");
                    return;
                }

                Mission? claimedMission = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (claimedMission == null || claimedMission.ProcessId.HasValue || claimedMission.CaptainId != captain.Id
                    || claimedMission.Status != mission.Status || claimedMission.StartedUtc != mission.StartedUtc) return;
                mission = claimedMission;
                captain.Assignment = mission;
                if (captain.Runtime == AgentRuntimeEnum.Pi || captain.Runtime == AgentRuntimeEnum.Codex)
                {
                    Dock? interruptedDock = await MissionDockResolver.ReadAsync(_Database, mission, token).ConfigureAwait(false);
                    if (interruptedDock != null && !DockHostResolver.IsHarborDock(interruptedDock) && !String.IsNullOrEmpty(interruptedDock.WorktreePath))
                    {
                        if (captain.Runtime == AgentRuntimeEnum.Pi) PiProjectMcpConfig.RemoveGenerated(interruptedDock.WorktreePath);
                        RemoveGeneratedInstructionsFile(interruptedDock.WorktreePath, MissionPromptBuilder.GetInstructionsFileName(captain.Runtime.ToString()));
                    }
                }
            }

            if (!isAlive)
            {
                if (exitCode == 0)
                {
                    // A clean exit still needs the same stage check as a runtime callback.
                    _Logging.Info(_Header + "captain " + captain.Id + " process " + processId + " completed successfully for mission " + missionId);

                    // Emit captain.completed event
                    await EmitEventAsync("captain.completed", "Captain " + captain.Id + " process " + processId + " exited successfully",
                        entityType: "captain", entityId: captain.Id,
                        captainId: captain.Id, missionId: missionId, token: token).ConfigureAwait(false);

                    await HandleProcessExitAsync(processId!.Value, 0, captain.Id, missionId, token).ConfigureAwait(false);
                }
                else
                {
                    _Logging.Warn(_Header + "captain " + captain.Id + " process " + processId + " exited with code " + exitCode + " for mission " + missionId);

                    // Emit captain.completed event (process exited, even if non-zero)
                    await EmitEventAsync("captain.completed", "Captain " + captain.Id + " process " + processId + " exited with code " + exitCode,
                        entityType: "captain", entityId: captain.Id,
                        captainId: captain.Id, missionId: missionId, token: token).ConfigureAwait(false);

                    // A negative exit code signals an interruption rather than a genuine agent failure:
                    // the runtime maps OperationCanceledException (a stop/shutdown) to -1, and the health
                    // monitor uses -1 for a vanished PID. Real agent/model/config failures exit with a
                    // positive code. Re-dispatch an interrupted mission (bounded by MaxNoOpRedispatchAttempts)
                    // instead of terminally failing the voyage, so a server/harbor restart or reconnect does
                    // not nuke an otherwise-fine pipeline. Genuine, repeatable interruptions still fail once
                    // the redispatch budget is exhausted.
                    RecoveryDecision lost = RecoveryPolicyEngine.Decide(new RecoveryFacts(RecoverySiteEnum.ProcessLost)
                    {
                        HasMission = mission != null,
                        MissionCancelled = mission?.Status == MissionStatusEnum.Cancelled,
                        ExitCode = exitCode,
                        Redispatches = mission?.RedispatchAttempts ?? 0,
                        RedispatchLimit = InterruptedRedispatchLimit
                    });
                    if (lost.First.Action == RecoveryActionEnum.Redispatch && mission != null)
                    {
                        await HandleInterruptedProcessExitAsync(captain, mission, missionId, exitCode, token).ConfigureAwait(false);
                        return;
                    }

                    // The health monitor only knows the exit code (no structured provider error reached it).
                    RuntimeExitInfo healthExitInfo = RuntimeFailureClassifier.Decide(exitCode, null);
                    await HandleTerminalProcessExitFailureAsync(captain, mission, missionId, healthExitInfo.Describe(), healthExitInfo.FailureKind, token,
                        step: exitCode < 0 ? BlackBoxStepEnum.RedispatchExhausted : null, exitCode: exitCode).ConfigureAwait(false);
                }
            }
            else
            {
                // Process is alive: do NOT update heartbeat here.
                // Heartbeat should only be updated when the agent produces actual output
                // (handled by HandleAgentOutput in ArmadaServer). Updating it here from the
                // health check would mask stalled agents that are technically running but
                // producing no output.

                // A captain on a Harbor that lost its link is unreachable, not stalled; a captain whose stop was not
                // confirmed waits (with backoff) instead of re-entering recovery on every health check.
                if (processId.HasValue && !awaitingRecoveryRelaunch)
                {
                    CaptainLinkCheck link = await _LinkMonitor.CheckLinkEpisodeAsync(captain, mission, processId.Value, token).ConfigureAwait(false);
                    if (link.ConfirmedStopPurpose.HasValue)
                        await ContinueAfterConfirmedStopAsync(captain, mission, link.ConfirmedStopPurpose.Value, token).ConfigureAwait(false);
                    if (link.Handled) return;
                }

                // RS-8.8: the stall threshold, tool-wait limit, maximum runtime and first-output time in effect for
                // this captain's model (profile override, else scaled from its measured speed, else the global setting).
                TimeoutPolicy timeouts = await _Timeouts.ResolveAsync(captain, token).ConfigureAwait(false);

                // Hard runaway backstop: force-fail a mission that has run past the configured
                // max-runtime ceiling, independent of stall detection (a mission emitting steady
                // output would never trip the stall path). 0 disables the cap.
                if (timeouts.MaxRuntimeMinutes > 0 &&
                    mission != null &&
                    mission.StartedUtc.HasValue &&
                    (DateTime.UtcNow - mission.StartedUtc.Value).TotalMinutes > timeouts.MaxRuntimeMinutes)
                {
                    _Logging.Warn(_Header + "captain " + captain.Id + " mission " + missionId +
                        " exceeded max runtime of " + timeouts.MaxRuntimeMinutes + " min - force-failing runaway");

                    if (_Captains.OnStopAgent != null)
                    {
                        try { await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false); }
                        catch (Exception ex)
                        {
                            await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.MaxRuntime, ex, token).ConfigureAwait(false);
                            return;
                        }
                    }

                    await SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                    await FailMaxRuntimeAsync(captain, mission, token, timeouts.MaxRuntimeMinutes).ConfigureAwait(false);
                    return;
                }

                // Check for stall (no output for too long). Until the mission's first output the first-output time
                // applies instead of the stall threshold.
                DateTime? outputHeartbeat = captain.LastHeartbeatUtc ?? mission?.StartedUtc;
                if (outputHeartbeat.HasValue)
                {
                    DateTime nowUtc = UtcNow();
                    TimeSpan elapsed = nowUtc - outputHeartbeat.Value;
                    DateTime? toolStarted = processId.HasValue ? OnGetToolWaitStartedUtc?.Invoke(processId.Value) : null;
                    bool awaitingFirstOutput = timeouts.FirstOutputMinutes != timeouts.StallThresholdMinutes && AwaitingFirstOutput(mission);
                    int stallMinutes = awaitingFirstOutput ? timeouts.FirstOutputMinutes : timeouts.StallThresholdMinutes;
                    if (RuntimeToolWaitTracker.IsStalled(nowUtc, outputHeartbeat, toolStarted,
                        stallMinutes, timeouts.ToolWaitHardLimitMinutes))
                    {
                        _Logging.Warn(_Header + "captain " + captain.Id + " appears stalled (" + elapsed.TotalMinutes.ToString("F1") + " min since "
                            + (awaitingFirstOutput ? "launch with no output" : "last heartbeat") + ")");
                        ArmadaMetrics.CaptainStalls.Add(1);
                        string stallReason = StallReason(elapsed.TotalMinutes, stallMinutes, awaitingFirstOutput);
                        CaptainLinkEpisode? pending = _LinkMonitor.PendingStopEpisode(captain);
                        int retryDelay = pending != null ? CaptainLinkMonitor.NextRetryDelayMinutes(pending) : 1;
                        bool underLimit = captain.RecoveryAttempts < _Settings.MaxRecoveryAttempts;
                        string recovery;
                        if (pending != null)
                            recovery = (underLimit
                                ? "Automatic recovery " + (captain.RecoveryAttempts + 1) + " of " + _Settings.MaxRecoveryAttempts + " is attempted"
                                : "Automatic stall recovery is exhausted; stopping the process is attempted again")
                                + " after waiting for the stop of the previous job, requested " + pending.StopRequestedUtc!.Value.ToString("u") + ", which is still not confirmed. No replacement is launched until it is. ";
                        else
                            recovery = underLimit
                                ? "Automatic recovery " + (captain.RecoveryAttempts + 1) + " of " + _Settings.MaxRecoveryAttempts + " will be attempted. "
                                : "Automatic stall recovery is exhausted. ";
                        CaptainStalledPayload stalledPayload = new CaptainStalledPayload
                        {
                            CaptainId = captain.Id,
                            MissionId = mission?.Id,
                            HarborId = _LinkMonitor.ProcessHarbor(processId),
                            ProcessId = processId,
                            IdleMinutes = Math.Round(elapsed.TotalMinutes, 1),
                            StallThresholdMinutes = stallMinutes,
                            Attempt = underLimit ? captain.RecoveryAttempts + 1 : 0,
                            MaxAttempts = _Settings.MaxRecoveryAttempts,
                            WaitingOnStop = pending != null,
                            RetryDelayMinutes = retryDelay,
                            NextRetryUtc = nowUtc.AddMinutes(retryDelay)
                        };
                        await EmitEventAsync("captain.stalled", stallReason + " " + recovery + _StallRemediation,
                            entityType: "captain", entityId: captain.Id, captainId: captain.Id,
                            missionId: mission?.Id, vesselId: mission?.VesselId, voyageId: mission?.VoyageId,
                            token: token, tenantId: mission?.TenantId ?? captain.TenantId,
                            userId: mission?.UserId ?? captain.UserId,
                            payload: System.Text.Json.JsonSerializer.Serialize(stalledPayload)).ConfigureAwait(false);

                        // Attempt auto-recovery if under the limit
                        if (underLimit)
                        {
                            ArmadaMetrics.CaptainRecoveries.Add(1);
                            // Kill the stalled process first
                            if (captain.ProcessId.HasValue && _Captains.OnStopAgent == null)
                            {
                                await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.Recovery, null, token).ConfigureAwait(false);
                                return;
                            }
                            try
                            {
                                if (captain.ProcessId.HasValue && _Captains.OnStopAgent != null)
                                    await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false);
                            }
                            catch (Exception ex)
                            {
                                await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.Recovery, ex, token).ConfigureAwait(false);
                                return;
                            }

                            await SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                            await _Captains.TryRecoverAsync(captain, token).ConfigureAwait(false);
                        }
                        else
                        {
                            if (_Captains.OnStopAgent != null)
                            {
                                try { await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false); }
                                catch (Exception ex)
                                {
                                    await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.RecoveryExhausted, ex, token).ConfigureAwait(false);
                                    return;
                                }
                            }

                            await SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                            await FailStallRecoveryExhaustedAsync(captain, mission, stallReason, outputHeartbeat, token).ConfigureAwait(false);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A stop that was pending is now confirmed: close the episode so the next stop starts a new one.
        /// </summary>
        private async Task SettleConfirmedStopAsync(Captain captain, Mission? mission, CancellationToken token)
        {
            CaptainLinkEpisode? episode = _LinkMonitor.PendingStopEpisode(captain);
            if (episode == null) return;
            string? harborId = episode.HarborId;
            DateTime? reconnected = harborId != null ? HarborLinks?.GetLinkedSinceUtc(harborId) : null;
            await _LinkMonitor.CloseEpisodeAsync(captain, mission, episode, CaptainReconcileOutcomeEnum.Stopped, reconnected, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Fail a mission that ran past MaxMissionRuntimeMinutes once its process is stopped, and release its captain.
        /// </summary>
        private async Task FailMaxRuntimeAsync(Captain captain, Mission mission, CancellationToken token, int? ceilingMinutes = null)
        {
            int ceiling = ceilingMinutes ?? _Settings.MaxMissionRuntimeMinutes;
            if (!MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                MissionStatusEnum runtimeStatusBefore = mission.Status;
                mission.FailureReason = "Mission exceeded max runtime of " + ceiling + " minutes";
                mission.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
                mission.ProcessId = null;
                mission.CompletedUtc = DateTime.UtcNow;
                if (!await Transitions.TryTransitionAsync(mission, new[] { runtimeStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return;
                ArmadaMetrics.MissionRuntimeExceeded.Add(1);
                ArmadaMetrics.MissionsFailed.Add(1);
                await BlackBox.RecordMissionFailureAsync(mission, runtimeStatusBefore, BlackBoxStepEnum.MaxRuntime, context =>
                {
                    context.Captain = captain;
                    context.Note = "Ran " + (int)(DateTime.UtcNow - (mission.StartedUtc ?? DateTime.UtcNow)).TotalMinutes + " minutes; the ceiling is " + ceiling + ".";
                }, token).ConfigureAwait(false);

                await EmitEventAsync("mission.failed", "Mission failed: " + mission.Title + " (exceeded max runtime)",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id, token: token).ConfigureAwait(false);
            }

            await ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Fail the mission of a stalled captain whose automatic recovery is exhausted, once its process is stopped, and
        /// release the captain for new work.
        /// </summary>
        private async Task FailStallRecoveryExhaustedAsync(Captain captain, Mission? mission, string stallReason, DateTime? outputHeartbeat, CancellationToken token)
        {
            // Mark the active mission as Failed
            if (mission != null &&
                !MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                MissionStatusEnum stallStatusBefore = mission.Status;
                mission.FailureReason = "Captain stalled, recovery exhausted. " + stallReason + " " + _StallRemediation;
                mission.FailureKind = MissionFailureKindEnum.StallRecoveryExhausted;
                mission.ProcessId = null;
                mission.CompletedUtc = DateTime.UtcNow;
                if (!await Transitions.TryTransitionAsync(mission, new[] { stallStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return;
                ArmadaMetrics.MissionsFailed.Add(1);
                _Logging.Warn(_Header + "mission " + mission.Id + " marked failed (captain stalled, recovery exhausted)");
                await BlackBox.RecordMissionFailureAsync(mission, stallStatusBefore, BlackBoxStepEnum.Stall, context =>
                {
                    context.Captain = captain;
                    context.Note = "Recovery attempts: " + captain.RecoveryAttempts + " of " + _Settings.MaxRecoveryAttempts + "; last output heartbeat " + (outputHeartbeat.HasValue ? outputHeartbeat.Value.ToString("o") : "none") + ".";
                }, token).ConfigureAwait(false);

                // Emit mission.failed event
                await EmitEventAsync("mission.failed", "Mission failed: " + mission.Title + " (captain stalled, recovery exhausted)",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id, token: token).ConfigureAwait(false);
            }

            // Reclaim the dock worktree so it doesn't leak
            await ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);

            // Release the captain to Idle instead of Stalled so it can pick up new work.
            // The mission is already marked Failed -- no need to also block the captain.
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            _Logging.Info(_Header + "captain " + captain.Id + " released to Idle after stall recovery exhaustion");
        }

        /// <summary>Emit an event to the event log database.</summary>
        private async Task RecordStageCheckAsync(Mission mission, Captain captain, StageCheckResult check, CancellationToken token)
        {
            try
            {
                await _Database.Events.CreateAsync(StageCheckEvents.Build(mission, captain, check), token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record the stage check for mission " + mission.Id + ": " + ex.Message);
            }
        }

        private async Task EmitEventAsync(string eventType, string message,
            string? entityType = null, string? entityId = null,
            string? captainId = null, string? missionId = null,
            string? vesselId = null, string? voyageId = null,
            CancellationToken token = default, string? tenantId = null, string? userId = null, string? payload = null)
        {
            try
            {
                ArmadaEvent evt = new ArmadaEvent(eventType, message);
                evt.Payload = payload;
                evt.TenantId = tenantId;
                evt.UserId = userId;
                evt.EntityType = entityType;
                evt.EntityId = entityId;
                evt.CaptainId = captainId;
                evt.MissionId = missionId;
                evt.VesselId = vesselId;
                evt.VoyageId = voyageId;
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error emitting event " + eventType + ": " + ex.ToString());
            }
        }

        /// <summary>
        /// Reclaim docks that have been active for too long without an associated working captain.
        /// This catches docks leaked by failed launches or agent crashes.
        /// </summary>
        private async Task ReclaimOrphanedDocksAsync(CancellationToken token)
        {
            try
            {
                List<Dock> allDocks = await _Database.Docks.EnumerateAsync(token).ConfigureAwait(false);
                DateTime threshold = DateTime.UtcNow.AddMinutes(-5);
                HashSet<string>? preservedDockIds = null;

                foreach (Dock dock in allDocks)
                {
                    if (!dock.Active) continue;

                    // Skip recently created docks (may still be in the provisioning process)
                    if (dock.CreatedUtc > threshold) continue;

                    // Check if any captain is actively using this dock
                    bool inUse = false;
                    if (!String.IsNullOrEmpty(dock.CaptainId))
                    {
                        Captain? captain = await _Database.Captains.ReadAsync(dock.CaptainId, token).ConfigureAwait(false);
                        if (captain != null && (captain.ActiveMissionIds.Count > 0 || captain.CurrentSessionId != null) && ((await _Database.Missions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false)).Any(m => m.DockId == dock.Id && (m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying)) || (captain.CurrentSessionId != null && (await CaptainContextResolver.ReadDockAsync(_Database, captain, token).ConfigureAwait(false))?.Id == dock.Id)))
                        {
                            inUse = true;
                        }
                    }

                    if (!inUse)
                    {
                        // Preserve the dock if a Pending mission is holding it for re-dispatch, or an
                        // in-review mission is retaining its worktree for the reviewer (the held
                        // captain may have been released by the review-timeout watchdog). The five
                        // status scans run once per sweep, on the first dock that needs them (RS-10.1).
                        if (preservedDockIds == null)
                            preservedDockIds = await LoadPreservedDockIdsAsync(token).ConfigureAwait(false);
                        bool preservedForMission = preservedDockIds.Contains(dock.Id);
                        if (preservedForMission)
                        {
                            _Logging.Debug(_Header + "skipping reclaim of dock " + dock.Id + " -- preserved for a pending re-dispatch or an in-review mission");
                            continue;
                        }

                        _Logging.Info(_Header + "reclaiming orphaned dock " + dock.Id + " (created " + dock.CreatedUtc + ", no active captain)");
                        try
                        {
                            await _Docks.ReclaimAsync(dock.Id, token: token).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _Logging.Warn(_Header + "error reclaiming orphaned dock " + dock.Id + ": " + ex.ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error in orphaned dock reclamation: " + ex.ToString());
            }
        }

        /// <summary>
        /// Ids of docks a mission still holds: Pending (re-dispatch), Review (reviewer worktree), LandingFailed and
        /// WorkProduced (unlanded work for retry_landing), and Failed after exhausted stall recovery.
        /// </summary>
        private async Task<HashSet<string>> LoadPreservedDockIdsAsync(CancellationToken token)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            MissionStatusEnum[] holding = new MissionStatusEnum[]
            {
                MissionStatusEnum.Pending,
                MissionStatusEnum.Review,
                MissionStatusEnum.LandingFailed,
                MissionStatusEnum.WorkProduced
            };
            foreach (MissionStatusEnum status in holding)
            {
                List<Mission> missions = await _Database.Missions.EnumerateByStatusAsync(status, token).ConfigureAwait(false);
                foreach (Mission m in missions)
                    if (!String.IsNullOrEmpty(m.DockId)) ids.Add(m.DockId);
            }
            List<Mission> failed = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Failed, token).ConfigureAwait(false);
            foreach (Mission m in failed)
                if (!String.IsNullOrEmpty(m.DockId) && m.FailureKind == MissionFailureKindEnum.StallRecoveryExhausted) ids.Add(m.DockId);
            return ids;
        }

        /// <summary>
        /// Release the captain held by a mission whose review has awaited action past the configured
        /// timeout. The mission stays in Review and its dock is preserved for the reviewer; only the
        /// scarce captain is freed so a forgotten review cannot pin capacity forever. Fires once per
        /// overdue mission (the deadline is cleared after handling).
        /// </summary>
        private async Task RecoverOverdueReviewsAsync(CancellationToken token)
        {
            try
            {
                List<Mission> reviews = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Review, token).ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;

                foreach (Mission mission in reviews)
                {
                    if (!mission.ReviewDeadlineUtc.HasValue || mission.ReviewDeadlineUtc.Value > now) continue;

                    Voyage? approvalVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                    RunApprovalOptions? options = approvalVoyage?.ApprovalOptions;
                    if (options == null && _Settings.ReviewTimeoutMinutes <= 0) continue;
                    if (options != null && mission.RequiresReview)
                    {
                        // Re-read through the review service so a human decision that already won is preserved.
                        try
                        {
                            string comment = "Approval timer expired; applied run default: " + options.TimeoutDecision + ".";
                            if (options.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve)
                                await _Missions.ApproveReviewAsync(mission.Id, null, comment, token: token).ConfigureAwait(false);
                            else
                                await _Missions.DenyReviewAsync(mission.Id, null, comment, ReviewDenyActionEnum.FailPipeline, token).ConfigureAwait(false);
                        }
                        catch (InvalidOperationException) { /* A concurrent reviewer already resolved it. */ }
                        continue;
                    }

                    _Logging.Warn(_Header + "review overdue for mission " + mission.Id +
                        " -- releasing held captain (mission and dock preserved for the reviewer)");

                    if (!String.IsNullOrEmpty(mission.CaptainId))
                    {
                        Captain? captain = await _Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
                        if (captain != null && captain.State == CaptainStateEnum.Working && captain.HoldsMission(mission.Id))
                        {
                            await _Captains.ReleaseAsync(captain.ForMission(mission), token).ConfigureAwait(false);
                        }
                    }

                    // Clear the deadline so the watchdog fires once; the mission remains in Review.
                    mission.ReviewDeadlineUtc = null;
                    mission.LastUpdateUtc = now;
                    await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                    ArmadaMetrics.ReviewsOverdue.Add(1);

                    await EmitEventAsync("mission.review_overdue",
                        "Review overdue: " + mission.Title + " -- held captain released, awaiting reviewer",
                        entityType: "mission", entityId: mission.Id,
                        captainId: mission.CaptainId, missionId: mission.Id,
                        vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error recovering overdue reviews: " + ex.ToString());
            }
        }

        // A restart or an exception after WorkProduced was persisted can lose the landing callback. In merge queue mode the
        // mission's branch is enqueued again; in the other publishing modes its landing is run again. Either happens at
        // most MergeQueueRequeueLimit times (RS-9.1; counted from events so a restart does not reset it); after that, or
        // without a branch, it is flagged LandingFailed for the operator. Found in 1.7.0: an Admiral restarted while a
        // MergeAndPush Judge was fetching under the vessel lock left the mission WorkProduced, holding its voyage open.
        private async Task FlagMissingLandingHandoffsAsync(DateTime utcNow, CancellationToken token)
        {
            List<Mission> produced = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.WorkProduced, token).ConfigureAwait(false);
            foreach (Mission mission in produced)
            {
                if (utcNow - mission.LastUpdateUtc < TimeSpan.FromMinutes(5)
                    || _Missions.IsCompletionInFlight(mission.Id)
                    || MissionModeContract.IsReadOnly(mission.Mode) || mission.RequiresReview) continue;
                Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                LandingModeEnum landingMode = voyage?.LandingMode ?? vessel?.LandingMode ?? _Settings.LandingMode ?? LandingModeEnum.MergeAndPush;
                if (landingMode == LandingModeEnum.None) continue;
                bool mergeQueue = landingMode == LandingModeEnum.MergeQueue;
                // A stage with a downstream stage hands off instead of landing (StageCompletionHandler); it rests here.
                if (voyage != null && (await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false))
                    .Any(m => m.DependsOnMissionId == mission.Id)) continue;
                if (mergeQueue)
                {
                    EnumerationResult<MergeEntry> entries = await _Database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = mission.Id, PageSize = 1 }, token).ConfigureAwait(false);
                    if (entries.Objects.Count > 0) continue;
                }
                EnumerationResult<ArmadaEvent> checks = await _Database.Events.EnumerateAsync(new EnumerationQuery
                {
                    MissionId = mission.Id, EventType = StageCheckEvents.EventType, PageSize = 1,
                    Order = EnumerationOrderEnum.CreatedDescending
                }, token).ConfigureAwait(false);
                StageCheckResult? check = StageCheckEvents.Read(checks.Objects.FirstOrDefault());
                if (check == null || check.IsBlocking) continue;
                if (mergeQueue
                    ? await RequeueLostMergeHandoffAsync(mission, vessel, token).ConfigureAwait(false)
                    : await ResumeLostLandingAsync(mission, landingMode, token).ConfigureAwait(false)) continue;
                DateTime version = mission.LastUpdateUtc;
                mission.FailureKind = FailureKindMapper.FromLostLandingHandoff();
                mission.FailureReason = mergeQueue
                    ? "Stage check was nonblocking, but no merge queue entry was recorded within five minutes. Inspect the preserved branch and enqueue landing manually."
                    : "Stage check was nonblocking, but the " + landingMode + " landing did not finish within five minutes and could not be run again. Inspect the preserved branch and retry landing.";
                MissionTransitionRequest handoffMissing = new MissionTransitionRequest { To = MissionStatusEnum.LandingFailed, ExpectedLastUpdateUtc = version };
                handoffMissing.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                if (await Transitions.TryTransitionAsync(mission, handoffMissing, token).ConfigureAwait(false))
                {
                    await EmitEventAsync("mission.landing_handoff_missing", mission.FailureReason,
                        entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId,
                        voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, token: token).ConfigureAwait(false);
                    await BlackBox.RecordMissionFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.MissingMergeHandoff, context =>
                    {
                        context.Vessel = vessel;
                        context.Voyage = voyage;
                        context.CheckResults.Add(check);
                    }, token).ConfigureAwait(false);
                }
            }
        }

        // Run the landing of a mission whose handoff was lost again, unless it has been run again MergeQueueRequeueLimit
        // times already. The event is recorded first, so a landing that takes the Admiral down again still counts.
        // Returns true when a landing ran (it records its own outcome, failed or not).
        private async Task<bool> ResumeLostLandingAsync(Mission mission, LandingModeEnum landingMode, CancellationToken token)
        {
            if (OnResumeLanding == null || String.IsNullOrEmpty(mission.BranchName) || _Settings.MergeQueueRequeueLimit <= 0) return false;
            EnumerationResult<ArmadaEvent> resumes = await _Database.Events.EnumerateAsync(new EnumerationQuery
            {
                MissionId = mission.Id, EventType = LandingHandoffResumedEventType, PageSize = 1
            }, token).ConfigureAwait(false);
            if (resumes.TotalRecords >= _Settings.MergeQueueRequeueLimit) return false;

            string message = "The " + landingMode + " landing did not finish within five minutes of a passing stage check (an Admiral restart "
                + "loses it); running it again (" + (resumes.TotalRecords + 1) + " of " + _Settings.MergeQueueRequeueLimit + ").";
            _Logging.Info(_Header + "mission " + mission.Id + ": " + message);
            await EmitEventAsync(LandingHandoffResumedEventType, message,
                entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId,
                voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, token: token).ConfigureAwait(false);
            try
            {
                return await OnResumeLanding(mission.Id, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "running the lost landing of mission " + mission.Id + " again failed: " + ex.Message);
                return true;
            }
        }

        // Enqueue the branch of a mission whose merge queue handoff was lost, unless it has been requeued
        // MergeQueueRequeueLimit times already. Returns true when an entry was created.
        private async Task<bool> RequeueLostMergeHandoffAsync(Mission mission, Vessel? vessel, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.BranchName) || _Settings.MergeQueueRequeueLimit <= 0) return false;
            EnumerationResult<ArmadaEvent> requeues = await _Database.Events.EnumerateAsync(new EnumerationQuery
            {
                MissionId = mission.Id, EventType = LandingHandoffRequeuedEventType, PageSize = 1
            }, token).ConfigureAwait(false);
            if (requeues.TotalRecords >= _Settings.MergeQueueRequeueLimit) return false;

            string targetBranch = String.IsNullOrWhiteSpace(vessel?.DefaultBranch) ? "main" : vessel!.DefaultBranch!;
            MergeEntry entry = new MergeEntry(mission.BranchName!, targetBranch)
            {
                MissionId = mission.Id,
                VesselId = mission.VesselId,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                Status = MergeStatusEnum.Queued,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };
            await _Database.MergeEntries.CreateAsync(entry, token).ConfigureAwait(false);
            string message = "No merge queue entry was recorded within five minutes of a passing stage check; enqueued "
                + mission.BranchName + " -> " + targetBranch + " as " + entry.Id + " (" + (requeues.TotalRecords + 1) + " of " + _Settings.MergeQueueRequeueLimit + ").";
            _Logging.Info(_Header + "mission " + mission.Id + ": " + message);
            await EmitEventAsync(LandingHandoffRequeuedEventType, message,
                entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId,
                voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, token: token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Reconcile missions in PullRequestOpen status by checking if their PRs have been merged.
        /// This replaces the fire-and-forget 5-minute poller with a persistent, restart-safe check.
        /// Rate-limited to at most 10 missions per health check cycle.
        /// </summary>
        private async Task ReconcilePullRequestMissionsAsync(CancellationToken token)
        {
            if (OnReconcilePullRequest == null) return;

            try
            {
                List<Mission> prMissions = await _Database.Missions.EnumerateByStatusAsync(
                    MissionStatusEnum.PullRequestOpen, token).ConfigureAwait(false);

                if (prMissions.Count == 0) return;

                // Rate-limit: check at most 10 per cycle to avoid hammering the git host API
                int checked_count = 0;
                foreach (Mission mission in prMissions)
                {
                    if (checked_count >= 10) break;

                    try
                    {
                        await OnReconcilePullRequest.Invoke(mission).ConfigureAwait(false);
                        checked_count++;
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error reconciling PR for mission " + mission.Id + ": " + ex.ToString());
                    }
                }

                if (checked_count > 0)
                    _Logging.Debug(_Header + "reconciled " + checked_count + " PullRequestOpen mission(s)");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error in PR reconciliation: " + ex.ToString());
            }
        }

        /// <summary>
        /// Detect and recover orphaned missions: missions stuck in InProgress, Assigned,
        /// Review, or Testing whose captain has moved on to a different mission. This handles
        /// the edge case where a captain was reassigned before the health check could detect
        /// the old process exit.
        /// </summary>
        private async Task RecoverOrphanedMissionsAsync(CancellationToken token)
        {
            List<Mission> inProgressMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.InProgress, token).ConfigureAwait(false);
            List<Mission> assignedMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Assigned, token).ConfigureAwait(false);
            List<Mission> reviewMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Review, token).ConfigureAwait(false);
            List<Mission> testingMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Testing, token).ConfigureAwait(false);
            List<Mission> activeMissions = inProgressMissions.Concat(assignedMissions).Concat(reviewMissions).Concat(testingMissions).ToList();

            foreach (Mission mission in activeMissions)
            {
                try
                {
                    await RecoverOrphanedMissionAsync(mission, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error checking mission " + mission.Id + " for orphan recovery: " + ex.ToString());
                }
            }
        }

        private async Task RecoverOrphanedMissionAsync(Mission mission, CancellationToken token)
        {
            {
                // A claimed exit clears ProcessId before checking the stage or relaunching. It is not evidence
                // of a completed agent. In particular, do not race the gap before a resume attaches its new PID.
                if (_ResumingMissions.ContainsKey(mission.Id)) return;
                Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (current == null || current.Status != mission.Status || current.ProcessId != mission.ProcessId) return;
                if (mission.ProcessId.HasValue && _ExitsInProgress.ContainsKey(mission.ProcessId.Value)) return;
                if (!mission.ProcessId.HasValue && mission.StartedUtc.HasValue) return;

                if (mission.Status == MissionStatusEnum.Review &&
                    mission.RequiresReview &&
                    mission.ReviewRequestedUtc.HasValue &&
                    !mission.ProcessId.HasValue)
                {
                    return;
                }

                if (String.IsNullOrEmpty(mission.CaptainId)) return;

                Captain? captain = await _Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
                if (captain == null) return;

                // If the captain's current mission is different, this mission is orphaned
                if (!captain.HoldsMission(mission.Id))
                {
                    bool assignmentLaunchStillPending =
                        mission.Status == MissionStatusEnum.Assigned &&
                        !mission.ProcessId.HasValue &&
                        !mission.StartedUtc.HasValue;

                    if (assignmentLaunchStillPending)
                    {
                        TimeSpan assignmentAge = DateTime.UtcNow - mission.LastUpdateUtc;
                        if (assignmentAge < _AssignedOrphanRecoveryGracePeriod)
                        {
                            _Logging.Debug(_Header + "skipping orphan recovery for freshly assigned mission " + mission.Id +
                                " (" + assignmentAge.TotalSeconds.ToString("F1") + "s since assignment)");
                            return;
                        }
                    }

                    _Logging.Warn(_Header + "orphaned mission detected: " + mission.Id + " is " + mission.Status +
                        " but captain " + captain.Id + " is working on " + (captain.Assignment?.Id ?? "nothing") +
                        ", checking if work was completed");

                    // Only recover missions that actually launched an agent process.
                    // Assigned-but-never-started missions can be legitimately re-routed while still pending.
                    if (!mission.ProcessId.HasValue && !mission.StartedUtc.HasValue)
                    {
                        _Logging.Warn(_Header + "orphaned mission " + mission.Id +
                            " never started an agent process -- reverting to Pending instead of completing");
                        MissionStatusEnum observedStatus = mission.Status;
                        mission.CaptainId = null;
                        mission.DockId = null;
                        mission.ProcessId = null;
                        await Transitions.TryTransitionAsync(mission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false);
                        return;
                    }

                    // Check if the mission's process exited (work may already be done)
                    bool processAlive = false;
                    if (mission.ProcessId.HasValue && OnIsProcessTracked != null && OnIsProcessTracked(mission.ProcessId.Value))
                    {
                        // Still running under its runtime's exit callback, which owns its outcome.
                        processAlive = true;
                    }
                    else if (mission.ProcessId.HasValue)
                    {
                        try
                        {
                            System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(mission.ProcessId.Value);
                            processAlive = !process.HasExited && !IsReusedRecordedProcess(mission.ProcessId.Value, mission);
                        }
                        catch (ArgumentException)
                        {
                            // Process no longer exists
                        }
                    }

                    if (!processAlive)
                    {
                        // Process exited: check if there are commits on the branch (work was done)
                        Dock? dock = null;
                        if (!String.IsNullOrEmpty(mission.DockId))
                        {
                            dock = await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
                        }

                        if (mission.ProcessId.HasValue &&
                            !await _Database.Missions.TryClaimProcessExitAsync(mission.Id, mission.ProcessId.Value, token).ConfigureAwait(false))
                        {
                            _Logging.Debug(_Header + "orphaned mission " + mission.Id + " exit is already handled -- skipping");
                            return;
                        }

                        // A pi launch whose exit was never handled may have left its generated .pi/mcp.json in the dock
                        // (it is git-excluded and holds no token, but it must not linger). A pi or Codex launch may have
                        // left its generated AGENTS.override.md, which either runtime would load ahead of the repository's
                        // AGENTS.md and the next mission generation would read back as the dock's own instructions.
                        if ((captain.Runtime == AgentRuntimeEnum.Pi || captain.Runtime == AgentRuntimeEnum.Codex) && dock != null && !String.IsNullOrEmpty(dock.WorktreePath))
                        {
                            if (captain.Runtime == AgentRuntimeEnum.Pi && PiProjectMcpConfig.RemoveGenerated(dock.WorktreePath))
                                _Logging.Info(_Header + "removed the generated .pi/mcp.json left in orphaned mission " + mission.Id + "'s dock");
                            if (RemoveGeneratedInstructionsFile(dock.WorktreePath, MissionPromptBuilder.GetInstructionsFileName(captain.Runtime.ToString())))
                                _Logging.Info(_Header + "removed the generated mission instructions left in orphaned mission " + mission.Id + "'s dock");
                        }

                        // A vanished process has no confirmed exit result or stage check. Preserve its work for
                        // operator recovery, rather than treating it as a clean exit and starting landing.
                        Mission? recovered = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                        if (recovered == null || recovered.Status != mission.Status || recovered.ProcessId.HasValue) return;
                        recovered.FailureKind = MissionFailureKindEnum.Infra;
                        recovered.FailureReason = "Orphaned agent exit was not verified; stage checks and landing remain outstanding.";
                        recovered.CompletedUtc = null;
                        if (!await Transitions.TryTransitionAsync(recovered, new[] { mission.Status }, MissionStatusEnum.WorkProduced, null, token).ConfigureAwait(false)) return;
                        // Non-terminal: held as WorkProduced for an operator to verify.
                        await BlackBox.RecordMissionFailureAsync(recovered, mission.Status, BlackBoxStepEnum.OrphanedExit, context =>
                        {
                            context.Captain = captain;
                            context.Dock = dock;
                            context.Note = "Captain " + captain.Id + " had moved on to " + (captain.Assignment?.Id ?? "nothing") + "; agent process " + (mission.ProcessId?.ToString() ?? "(none)") + " was gone.";
                        }, token).ConfigureAwait(false);

                        await EmitEventAsync("mission.orphan_recovered",
                            "Orphaned mission held as WorkProduced with unverified work: " + mission.Title + " (captain " + captain.Id + " had moved on)",
                            entityType: "mission", entityId: mission.Id,
                            captainId: captain.Id, missionId: mission.Id,
                            vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
                    }
                }
            }
        }

        private static bool RemoveGeneratedInstructionsFile(string worktreePath, string fileName)
        {
            // Only a file Armada generated (it carries the mission instructions heading); never the repository's own.
            try
            {
                string path = System.IO.Path.Combine(worktreePath, fileName);
                if (!System.IO.File.Exists(path)) return false;
                if (!System.IO.File.ReadAllText(path).Contains("# Mission Instructions", StringComparison.Ordinal)) return false;
                System.IO.File.Delete(path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private async Task RunHealthPhaseAsync(string phase, Func<Task> action, CancellationToken token)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "health check phase '" + phase + "' failed; continuing with the remaining phases: " + ex.ToString());
            }
        }

        private async Task RunDispatcherAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await _DispatchWake.WaitAsync(token).ConfigureAwait(false);
                    await DispatchPendingMissionsAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // A failed pass is retried on the next wake or heartbeat; the loop itself never stops early.
                    _Logging.Warn(_Header + "dispatch pass error: " + ex.ToString());
                }
            }
        }

        // The one dispatch pass (RS-4.5), serialized by _DispatchGate. The heartbeat passes its pending snapshot and
        // collects the typed result of every mission the pass attempted but did not assign (RS-4.6).
        private async Task<bool> DispatchPendingMissionsAsync(CancellationToken token, List<Mission>? snapshot = null, List<MissionAdmissionResult>? attempted = null)
        {
            await _DispatchGate.WaitAsync(token).ConfigureAwait(false);
            try { return await DispatchPassAsync(token, snapshot, attempted).ConfigureAwait(false); }
            finally { _DispatchGate.Release(); }
        }

        private async Task<bool> DispatchPassAsync(CancellationToken token, List<Mission>? snapshot, List<MissionAdmissionResult>? attempted)
        {
            List<Mission> pendingMissions = snapshot ?? await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending, token).ConfigureAwait(false);
            if (pendingMissions.Count == 0)
            {
                _RetryDispatchNeeded = false;
                return false;
            }

            if (_RetryDispatchNeeded)
            {
                _Logging.Debug(_Header + "retrying dispatch for pending missions that previously could not be assigned");
            }

            // One capacity model for the whole pass (RS-4.8): when no captain has room under any cap, no mission is tried.
            using IDisposable pass = _Missions.BeginDispatchPass();
            bool hasCapacity = await HasAvailableCapacityAsync(token).ConfigureAwait(false);
            if (!hasCapacity)
            {
                await RecordMemoryDeferralsAsync(pendingMissions, token).ConfigureAwait(false);
                return false;
            }

            bool anyFailed = false;
            Dictionary<string, Vessel?> vessels = new Dictionary<string, Vessel?>(StringComparer.Ordinal);

            foreach (Mission mission in pendingMissions)
            {
                hasCapacity = await HasAvailableCapacityAsync(token).ConfigureAwait(false);
                if (!hasCapacity) break;

                if (string.IsNullOrEmpty(mission.VesselId)) continue;

                // One mission that throws (a bad record, a provider error) is logged and retried next cycle; it must
                // not keep every mission behind it from being dispatched.
                try
                {
                    if (!vessels.TryGetValue(mission.VesselId, out Vessel? vessel))
                        vessels[mission.VesselId] = vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                    if (vessel == null) continue;

                    bool assigned = await _Missions.TryAssignAsync(mission, vessel, LaunchInBackground, token).ConfigureAwait(false);
                    if (!assigned)
                    {
                        MissionAdmissionResult? result = _Missions.GetAdmissionResult(mission.Id);
                        _Logging.Info(_Header + "pending mission " + mission.Id + " not yet assigned: "
                            + (result != null ? result.Blocker.Reason + ": " + result.Blocker.Summary : "it left Pending or another attempt holds it")
                            + " - will retry on the next dispatch cycle");
                        if (result != null) attempted?.Add(result);
                        anyFailed = true;
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error dispatching pending mission " + mission.Id + ": " + ex.ToString() + " - will retry on the next health check cycle");
                    MissionAdmissionResult? result = _Missions.GetAdmissionResult(mission.Id);
                    if (result != null) attempted?.Add(result);
                    anyFailed = true;
                }
            }

            _RetryDispatchNeeded = anyFailed;
            return true;
        }

        private async Task RecordMemoryDeferralsAsync(List<Mission> pendingMissions, CancellationToken token)
        {
            // One mission.dispatch_deferred per Pending mission and reason while the memory gate holds, not one per cycle.
            MissionDispatchDeferredPayload? deferral = _LastMemoryDeferral;
            if (deferral == null) return;
            foreach (Mission mission in pendingMissions.Take(CollectionLimits.MaxRequestItems))
            {
                if (_DeferralsRecorded.TryGetValue(mission.Id, out string? recorded) && String.Equals(recorded, deferral.Reason, StringComparison.Ordinal)) continue;
                _DeferralsRecorded[mission.Id] = deferral.Reason;
                try
                {
                    MissionDispatchDeferredPayload payload = new MissionDispatchDeferredPayload
                    {
                        MissionId = mission.Id,
                        Reason = deferral.Reason,
                        AvailableBytes = deferral.AvailableBytes,
                        TotalBytes = deferral.TotalBytes,
                        MinimumAvailableBytes = deferral.MinimumAvailableBytes
                    };
                    ArmadaEvent evt = new ArmadaEvent("mission.dispatch_deferred", "Dispatch deferred for " + mission.Id + ": " + deferral.Reason);
                    evt.TenantId = mission.TenantId;
                    evt.UserId = mission.UserId;
                    evt.EntityType = "mission";
                    evt.EntityId = mission.Id;
                    evt.MissionId = mission.Id;
                    evt.VesselId = mission.VesselId;
                    evt.VoyageId = mission.VoyageId;
                    evt.Payload = System.Text.Json.JsonSerializer.Serialize(payload);
                    await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "could not record mission.dispatch_deferred for " + mission.Id + ": " + ex.Message);
                }
            }
            if (_DeferralsRecorded.Count > 10000) _DeferralsRecorded.Clear();
        }

        private async Task<bool> HasAvailableCapacityAsync(CancellationToken token)
        {
            _LastMemoryDeferral = null;
            // The same capacity model admission uses (RS-4.8): the global limit counted from execution slots, then the
            // memory gate, then some captain with room under its own, its runtime's and its endpoint's caps.
            DispatchCapacity capacity = await _Missions.ReadDispatchCapacityAsync(token).ConfigureAwait(false);
            if (capacity.GlobalLimitReached) return false;

            // Resource-pressure admission: defer rather than launch a captain onto a memory-starved host,
            // where it would be OOM-killed mid-mission and burn a redispatch. Disabled when the floor is 0,
            // and fails open when host memory cannot be measured.
            if (_Settings.MinAvailableMemoryBytesForLaunch > 0)
            {
                long available = _ResourceProbe.GetAvailablePhysicalBytes();
                long total = _ResourceProbe.GetTotalPhysicalBytes();
                AdmissionDecision admission = ResourceAdmission.Evaluate(available, total, _Settings.MinAvailableMemoryBytesForLaunch);
                if (!admission.Admit)
                {
                    System.Threading.Interlocked.Increment(ref _MemoryPressureDeferrals);
                    _Logging.Info(_Header + "capacity gate " + (admission.DeferReason ?? "deferred for memory pressure"));
                    _LastMemoryDeferral = new MissionDispatchDeferredPayload
                    {
                        Reason = admission.DeferReason ?? "deferred for memory pressure",
                        AvailableBytes = available >= 0 ? available : (long?)null,
                        TotalBytes = total >= 0 ? total : (long?)null,
                        MinimumAvailableBytes = _Settings.MinAvailableMemoryBytesForLaunch
                    };
                    return false;
                }
            }

            _LastMemoryDeferral = null;
            _DeferralsRecorded.Clear();
            return capacity.AnyCaptainHasRoom;
        }

        /// <summary>
        /// Reclaim the dock associated with a captain and/or mission.
        /// Clears the mission DockId after a successful reclaim; captain records have no dock pointer.
        /// Handles gracefully if the dock or worktree is already gone.
        /// </summary>
        private async Task ReclaimDockAsync(Captain captain, Mission? mission, CancellationToken token,
            [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            string? dockId = captain.Assignment?.DockId;
            if (String.IsNullOrEmpty(dockId) && mission != null)
            {
                dockId = mission.DockId;
            }

            if (String.IsNullOrEmpty(dockId)) return;
            // A stalled captain may have valuable edits even after an earlier commit. Retain the entire dock,
            // including untracked files, rather than relying on the best-effort leftover-work commit path.
            if (mission?.FailureKind == MissionFailureKindEnum.StallRecoveryExhausted)
            {
                _Logging.Warn(_Header + "retaining dock " + dockId + " for stalled mission " + mission.Id + "; recover work before deleting the dock");
                return;
            }

            bool reclaimed = true;
            try
            {
                reclaimed = await _Docks.ReclaimAsync(dockId, token: token, caller: caller).ConfigureAwait(false);
                if (reclaimed) _Logging.Info(_Header + "reclaimed dock " + dockId + " for captain " + captain.Id);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error reclaiming dock " + dockId + " for captain " + captain.Id + ": " + ex.ToString());
            }

            // A refused reclaim means the dock still holds unlanded work (its lease); the mission keeps pointing at it.
            if (reclaimed && mission != null && !String.IsNullOrEmpty(mission.DockId))
            {
                // Conditional on the status this caller holds: a stale copy must never move the mission back.
                mission.DockId = null;
                if (!await _Database.Missions.TryUpdateIfStatusAsync(mission, new MissionStatusEnum[] { mission.Status }, token).ConfigureAwait(false))
                    _Logging.Debug(_Header + "mission " + mission.Id + " changed status while its dock was reclaimed -- not overwriting it");
            }
        }

        /// <summary>
        /// Handle an interrupted (cancelled/vanished) captain process by re-dispatching its mission instead of
        /// terminally failing it. Used for negative exit codes (a stop/shutdown cancellation or a missing PID),
        /// which are not genuine agent failures. The dock and captain are reclaimed, the mission is reset to
        /// Pending for a fresh assignment, and the voyage is left running. Bounded by the caller against
        /// <see cref="ArmadaSettings.MaxNoOpRedispatchAttempts"/>.
        /// </summary>
        internal async Task<bool> WithinTransientOutageGraceAsync(string missionId, int? graceMinutesOverride = null)
        {
            int graceMinutes = graceMinutesOverride ?? _Settings.TransientOutageGraceMinutes;
            if (graceMinutes <= 0) return false;
            DateTime now = DateTime.UtcNow;
            DateTime started = _TransientOutageStarts.GetOrAdd(missionId, now);
            // The start is kept across a restart, so restarting the Admiral during an outage does not grant a new grace.
            if (started == now)
                await _RecoveryState.SaveAsync(RecoveryStateKinds.TransientOutage, missionId, new TransientOutageRecord { StartedUtc = started },
                    started.AddMinutes(graceMinutes).AddDays(1), CancellationToken.None).ConfigureAwait(false);
            if (now - started < TimeSpan.FromMinutes(graceMinutes)) return true;
            await ForgetTransientOutageAsync(missionId).ConfigureAwait(false);
            return false;
        }

        private async Task<RecoveryDecision> DecideRuntimeExitAsync(Captain captain, Mission? mission, string missionId, int? exitCode,
            RuntimeExitInfo exitInfo, RecoveryPolicy policy, CancellationToken token)
        {
            RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.RuntimeExit)
            {
                HasMission = mission != null,
                MissionCancelled = mission?.Status == MissionStatusEnum.Cancelled,
                RuntimeFailureKind = exitInfo.FailureKind,
                ExitCode = exitCode,
                Redispatches = mission?.RedispatchAttempts ?? 0,
                RedispatchLimit = InterruptedRedispatchLimit,
                Resumes = captain.RecoveryAttempts
            };
            RecoveryDecision interrupted = RecoveryPolicyEngine.Decide(facts, policy);
            if (interrupted.First.Action == RecoveryActionEnum.Redispatch) return interrupted;

            // The rest of the facts cost a read or update tracking state, so they are gathered only for a real failure.
            bool transient = exitInfo.FailureKind == RuntimeFailureKindEnum.Transient;
            if (!transient) await ForgetTransientOutageAsync(missionId).ConfigureAwait(false);
            facts.RepeatedMalformedToolCalls = TrackRepeatedExit(_MalformedToolCallExits, missionId,
                String.Equals(exitInfo.ProviderError?.ErrorType, OpenModelErrorPatterns.ToolCallParseError, StringComparison.OrdinalIgnoreCase));
            facts.RepeatedIterationLimit = TrackRepeatedExit(_IterationLimitExits, missionId, RuntimeFailureClassifier.IsIterationLimit(exitInfo.ProviderError));
            if (mission != null && transient)
            {
                facts.WithinOutageGrace = await WithinTransientOutageGraceAsync(mission.Id, policy.TransientGraceMinutes).ConfigureAwait(false);
                facts.EndpointBreakerOpen = _Settings.EscalateOnOpenEndpointBreaker && await _Missions.IsEndpointBreakerOpenAsync(captain, token).ConfigureAwait(false);
            }
            RecoveryDecision decision = RecoveryPolicyEngine.Decide(facts, policy);
            _Logging.Debug(_Header + "recovery for mission " + missionId + " after " + exitInfo.FailureKind + ": " + decision);
            return decision;
        }

        private static bool TrackRepeatedExit(System.Collections.Concurrent.ConcurrentDictionary<string, int> exits, string missionId, bool matches)
        {
            if (!matches)
            {
                exits.TryRemove(missionId, out int _);
                return false;
            }
            return exits.AddOrUpdate(missionId, 1, (_, count) => count + 1) >= 2;
        }

        private async Task ForgetTransientOutageAsync(string missionId)
        {
            if (_TransientOutageStarts.TryRemove(missionId, out DateTime _))
                await _RecoveryState.DeleteAsync(RecoveryStateKinds.TransientOutage, missionId, CancellationToken.None).ConfigureAwait(false);
        }

        private TimeSpan TransientResumeDelay(int recoveryAttempts, int? retryAfterSeconds = null)
        {
            int baseSeconds = _Settings.TransientResumeDelaySeconds;
            TimeSpan backoff = TimeSpan.Zero;
            if (baseSeconds > 0)
            {
                double seconds = Math.Min(60, baseSeconds * Math.Pow(2, Math.Max(0, recoveryAttempts)));
                backoff = TimeSpan.FromSeconds(seconds * (0.75 + Random.Shared.NextDouble() * 0.5));
            }

            // RS-5.4: a rate-limited endpoint's Retry-After is honored, up to the cap past which the exit is a usage limit.
            if (!retryAfterSeconds.HasValue || retryAfterSeconds.Value <= 0) return backoff;
            TimeSpan stated = TimeSpan.FromSeconds(Math.Min(retryAfterSeconds.Value, RuntimeFailureClassifier.MaxTransientRetryAfterSeconds));
            return stated > backoff ? stated : backoff;
        }

        private async Task<bool> TryResumeInPlaceAsync(Captain captain, Mission mission, string failureReason, CancellationToken token, TimeSpan delay = default)
        {
            // One resume per mission at a time: two paths (a stage-check result and an exit observed by the health check)
            // reaching here for the same stop must not launch two agents into one dock.
            if (!_ResumingMissions.TryAdd(mission.Id, 0))
            {
                _Logging.Info(_Header + "mission " + mission.Id + " is already being resumed; not resuming again (" + failureReason + ")");
                return true;
            }

            try
            {
                return await ResumeInPlaceAsync(captain, mission, failureReason, token, delay).ConfigureAwait(false);
            }
            finally
            {
                _ResumingMissions.TryRemove(mission.Id, out _);
            }
        }

        private async Task<bool> ResumeInPlaceAsync(Captain captain, Mission mission, string failureReason, CancellationToken token, TimeSpan delay)
        {
            if (delay > TimeSpan.Zero)
            {
                // Back off before hitting the endpoint again. The captain keeps holding the mission meanwhile (its old
                // process is recorded as handled, so health checks do not relaunch it), and the resume stands down if the
                // mission was cancelled, stopped or reassigned during the wait.
                _Logging.Info(_Header + "mission " + mission.Id + " resumes in " + delay.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s after a transient failure");
                await Task.Delay(delay, token).ConfigureAwait(false);

                Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                Captain? holder = await _Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false);
                if (current == null || holder == null
                    || (current.Status != MissionStatusEnum.InProgress && current.Status != MissionStatusEnum.Assigned)
                    || !holder.HoldsMission(mission.Id))
                {
                    _Logging.Info(_Header + "mission " + mission.Id + " moved on while waiting to resume; not relaunching");
                    return true;
                }

                mission = current;
                captain = holder.ForMission(mission);
            }

            // A resume that finished just before this one already attached a new agent (a process other than the one this
            // call is replacing): the stop this call reports is handled, so launching again would put a second agent into
            // the dock.
            Mission? latest = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (latest == null || MissionStateMachine.IsTerminalOrPostWork(latest.Status)) return true;
            if (latest.ProcessId.HasValue && latest.ProcessId != mission.ProcessId)
            {
                _Logging.Info(_Header + "mission " + mission.Id + " already has agent process " + latest.ProcessId.Value + "; not resuming again (" + failureReason + ")");
                return true;
            }

            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);
            if (dock == null || String.IsNullOrEmpty(dock.WorktreePath)) return false;

            int attempt = captain.RecoveryAttempts + 1;
            string note = "## Earlier attempt " + attempt + " stopped\n" + failureReason.Trim()
                + "\nYour work so far is still in the working tree. Run git status and git diff to see it, keep what is right, and continue the mission from there. Do not start over."
                + " Every line in git diff was written by you during this mission: you may change or remove it, even where the instructions say not to change existing lines (that means lines that were there before the mission started)."
                + " Write files with plain content only, never with the line numbers that read_file shows.";
            // An outage ridden out over many resumes repeats one failure; record it once instead of once per attempt.
            string? earlier = MissionNotes.Get(mission, MissionNoteKindEnum.Resume);
            if (earlier == null || !earlier.Contains(failureReason.Trim(), StringComparison.Ordinal))
                MissionNotes.Set(mission, MissionNoteKindEnum.Resume, earlier == null ? note : earlier + "\n\n" + note);
            DateTime resumeVersion = mission.LastUpdateUtc;
            mission.ProcessId = null;
            mission.LastUpdateUtc = DateTime.UtcNow;
            if (!await _Database.Missions.TryUpdateIfUnchangedAsync(mission, resumeVersion, new[] { MissionStatusEnum.InProgress, MissionStatusEnum.Assigned, MissionStatusEnum.Testing }, token).ConfigureAwait(false)) return true;

            try
            {
                await _Missions.RegenerateInstructionsAsync(mission, captain, dock, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
            {
                _Logging.Warn(_Header + "could not rewrite the instructions for mission " + mission.Id + " before resuming: " + ex.Message);
            }

            _Logging.Warn(_Header + "mission " + mission.Id + " stopped (" + failureReason + "); resuming captain " + captain.Id + " in the same dock (attempt " + attempt + ")");
            await EmitEventAsync("mission.resumed", "Mission resumed in place after: " + failureReason,
                entityType: "mission", entityId: mission.Id, captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);

            await _Captains.TryRecoverAsync(captain, token).ConfigureAwait(false);
            Mission? after = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            return after != null && after.Status != MissionStatusEnum.Failed;
        }

        private static EscalationMemory EscalationTrigger(string reason, RuntimeExitInfo exitInfo)
        {
            return new EscalationMemory(reason, BlackBoxSiteFacts.ExecutionStepOf(exitInfo.FailureKind))
            {
                RuntimeFailureKind = exitInfo.FailureKind,
                ExitCode = exitInfo.ExitCode
            };
        }

        private async Task<bool> TryEscalateAsync(Captain captain, Mission mission, EscalationMemory memory, StageAttemptCapture capture, CancellationToken token)
        {
            // RS-5.6: the next rung of the persona's escalation ladder, or a strictly stronger captain; standalone missions
            // escalate too, up to MaxEscalations hops.
            EscalationChoice? choice = await _Missions.ChooseEscalationAsync(mission, captain.Id, token).ConfigureAwait(false);
            if (choice == null) return false;

            // Keep the work so far on the branch before the dock goes.
            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);
            if (dock != null)
            {
                try
                {
                    await _Missions.CommitDockWorkAsync(mission, captain, dock, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
                {
                    _Logging.Warn(_Header + "could not commit mission " + mission.Id + "'s work before escalating: " + ex.Message);
                }

                // The escalation record compares this commit with the finished branch (kept or replaced).
                capture.EscalatedCommit = await TryReadDockHeadAsync(dock, token).ConfigureAwait(false);
            }

            if (!await _Missions.ApplyEscalationAsync(mission, captain, choice, memory, token).ConfigureAwait(false))
                return true;

            await ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);

            capture.EscalatedToCaptainId = choice.Captain.Id;
            await EmitEventAsync("mission.escalated", "Mission escalated to " + choice.Captain.Name + " (" + choice.Describe() + ") after " + captain.Name + " could not finish: " + mission.Title,
                entityType: "mission", entityId: mission.Id, captainId: choice.Captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
            try
            {
                OnMissionEscalated?.Invoke(mission, choice.Captain);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "escalation notification for mission " + mission.Id + " failed: " + ex.Message);
            }

            return true;
        }

        private IHostCommandExecutor? ProvenanceCommandsFor(string? harborId)
        {
            DockHostResolver? hosts = (_Missions as MissionService)?.DockHosts;
            if (String.IsNullOrEmpty(harborId)) return hosts != null ? hosts.Local.Commands : new LocalHostCommandExecutor();
            if (hosts?.Harbors == null) return null;
            return hosts.ForHarbor(harborId!).Commands;
        }

        private async Task<string?> TryReadDockHeadAsync(Dock dock, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath)) return null;
            DockHostResolver? hosts = (_Missions as MissionService)?.DockHosts;
            if (hosts == null) return null;
            try
            {
                return await hosts.ForDock(dock).Git.GetHeadCommitHashAsync(dock.WorktreePath!, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not read the head of dock " + dock.Id + ": " + ex.Message);
                return null;
            }
        }

        private async Task<bool> TryRerouteAfterLoginSignOutAsync(Captain captain, Mission mission, string missionId, RuntimeExitInfo exitInfo, CancellationToken token)
        {
            if (!RuntimeLoginLaunchFailure.ShouldVerify(captain, exitInfo.FailureKind)) return false;
            Func<Captain, CancellationToken, Task<RuntimeLogin?>>? verify = OnVerifyCaptainLogin;
            if (verify == null) return false;
            if (mission.RedispatchAttempts >= InterruptedRedispatchLimit) return false;

            RuntimeLogin? login;
            try
            {
                login = await verify(captain, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not verify runtime login " + captain.LoginId + " after mission " + missionId + " failed: " + ex.GetType().Name);
                return false;
            }

            if (login == null || !RuntimeLoginLaunchFailure.IsSignedOut(login.Status)) return false;

            MissionStatusEnum observedStatus = mission.Status;
            await ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);

            mission.RedispatchAttempts++;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.TotalRuntimeMs = null;
            if (!await Transitions.TryTransitionAsync(mission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + missionId + " left " + observedStatus + " while its signed-out login was handled -- not re-dispatching");
                return true;
            }

            // The probe's gate skipped this captain while it held the mission; now that it is idle, hold it with the
            // login's other captains until the login verifies again.
            await RuntimeLoginCaptainGate.ApplyAsync(_Database, login, token).ConfigureAwait(false);

            _Logging.Warn(_Header + "mission " + missionId + " failed on captain " + captain.Id + " because runtime login " + login.Id + " is " + login.Status
                + "; returned it to routing (attempt " + mission.RedispatchAttempts + "/" + InterruptedRedispatchLimit + ") and left the voyage running");
            await EmitEventAsync("mission.redispatched",
                "Mission re-dispatched because runtime login " + login.Name + " is " + login.Status + ": " + mission.Title,
                entityType: "mission", entityId: mission.Id,
                captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
            return true;
        }

        private async Task HandleInterruptedProcessExitAsync(
            Captain captain,
            Mission mission,
            string missionId,
            int exitCode,
            CancellationToken token)
        {
            Dock? interruptedDock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
            if (interruptedDock != null && interruptedDock.Active && !String.IsNullOrEmpty(interruptedDock.WorktreePath))
            {
                // Bounded: CaptainService.TryRecoverAsync counts the relaunch in the persisted RedispatchAttempts, and
                // every caller checks InterruptedRedispatchLimit before entering this path.
                await TryResumeInPlaceAsync(captain, mission, "The agent process ended without reporting an exit (exit " + exitCode + "), for example after a server or Harbor restart", token).ConfigureAwait(false);
                return;
            }

            // Reclaim the dock and release the captain before resetting the mission (ReclaimDockAsync keys off
            // the explicit mission dock, so do it before clearing that reference).
            MissionStatusEnum observedStatus = mission.Status;
            await ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);

            mission.RedispatchAttempts++;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.TotalRuntimeMs = null;
            if (!await Transitions.TryTransitionAsync(mission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + missionId + " left " + observedStatus + " while its interrupted exit was handled -- not re-dispatching");
                return;
            }

            _Logging.Warn(_Header + "mission " + missionId + " interrupted (process exit code " + exitCode +
                ", treated as a stop/restart cancellation rather than a failure); re-dispatching (attempt " +
                mission.RedispatchAttempts + "/" + InterruptedRedispatchLimit + ") and leaving the voyage running");

            await EmitEventAsync("mission.redispatched",
                "Mission re-dispatched after interruption (exit code " + exitCode + "): " + mission.Title,
                entityType: "mission", entityId: mission.Id,
                captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
        }

        private async Task HandleTerminalProcessExitFailureAsync(
            Captain captain,
            Mission? mission,
            string missionId,
            string failureReason,
            RuntimeFailureKindEnum runtimeFailureKind,
            CancellationToken token,
            MissionFailureKindEnum? missionFailureKind = null,
            bool quarantineCaptain = false,
            RuntimeProviderError? providerError = null,
            BlackBoxStepEnum? step = null,
            StageCheckResult? check = null,
            int? exitCode = null)
        {
            bool missionFailed = false;
            MissionStatusEnum terminalStatusBefore = mission?.Status ?? MissionStatusEnum.InProgress;
            if (mission != null)
            {
                if (String.IsNullOrEmpty(mission.AgentOutput) && _Missions.OnGetMissionOutput != null)
                {
                    string? agentOutput = _Missions.OnGetMissionOutput(mission.Id);
                    if (!String.IsNullOrEmpty(agentOutput)) mission.AgentOutput = agentOutput;
                }

                MissionStatusEnum observedStatus = mission.Status;
                DateTime observedVersion = mission.LastUpdateUtc;
                mission.FailureReason = failureReason;
                mission.FailureKind = missionFailureKind ?? FailureKindMapper.FromRuntimeExit(runtimeFailureKind, exitCode);
                mission.ProcessId = null;
                mission.CompletedUtc = DateTime.UtcNow;
                MissionTransitionRequest exitFailure = new MissionTransitionRequest { To = MissionStatusEnum.Failed, ExpectedLastUpdateUtc = observedVersion };
                exitFailure.AllowedFrom.Add(observedStatus);
                missionFailed = await Transitions.TryTransitionAsync(mission, exitFailure, token).ConfigureAwait(false);
                if (!missionFailed)
                {
                    _Logging.Warn(_Header + "mission " + missionId + " left " + observedStatus + " before its failed process exit was recorded -- keeping the newer state");
                    await EmitEventAsync("mission.exit_handler_stale", "Ignored a stale failure result for " + missionId,
                        entityType: "mission", entityId: missionId, missionId: missionId, token: token).ConfigureAwait(false);
                    return;
                }
            }

            if (mission != null && missionFailed)
            {
                _Logging.Warn(_Header + "mission " + missionId + " marked failed after process exit");
                await BlackBox.RecordMissionFailureAsync(mission, terminalStatusBefore, step ?? BlackBoxSiteFacts.ExecutionStepOf(runtimeFailureKind), context =>
                {
                    context.Captain = captain;
                    context.ExitCode = exitCode;
                    context.RuntimeFailureKind = runtimeFailureKind;
                    if (check != null)
                    {
                        context.CheckResults.Add(check);
                        context.FailingCommand = check.FailedCommand;
                        context.CommandExitCode = check.ExitCode;
                    }
                    if (providerError != null) context.Note = "Provider error: HTTP " + (providerError.HttpStatusCode?.ToString() ?? "?") + " " + (providerError.ErrorType ?? "") + " " + (providerError.Message ?? "");
                    if (quarantineCaptain) context.Note = (context.Note == null ? "" : context.Note + " ") + "Captain " + captain.Id + " was quarantined.";
                }, token).ConfigureAwait(false);

                await EmitEventAsync("mission.failed", "Mission failed: " + mission.Title + " (" + failureReason + ")",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id,
                    vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);

                if (!String.IsNullOrEmpty(mission.VoyageId))
                {
                    await HaltVoyageAsync(mission.VoyageId, mission.Id, failureReason, token).ConfigureAwait(false);
                }
            }

            await ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);

            // Decide the captain's next state first and write it once. Releasing to Idle and then marking it Stalled or
            // Quarantined left a gap in which dispatch could hand the broken captain another mission.
            bool captainUnavailable = RuntimeFailureClassifier.IsCaptainUnavailable(runtimeFailureKind);
            if (quarantineCaptain)
            {
                await QuarantineCaptainAsync(captain.Id, runtimeFailureKind, token, providerError).ConfigureAwait(false);
            }
            else if (captainUnavailable)
            {
                captain.State = CaptainStateEnum.Stalled;
                captain.Assignment = null;
                captain.ProcessId = null;
                captain.RecoveryAttempts = 0;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "captain " + captain.Id + " marked Stalled after non-retryable runtime failure on mission " + missionId);
            }
            else
            {
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                _Logging.Info(_Header + "captain " + captain.Id + " released to Idle after mission failure " + missionId);
            }

            await _Database.Captains.TryReleaseFromMissionAsync(captain.Id, missionId, token,
                emptyState: captainUnavailable ? CaptainStateEnum.Stalled : null).ConfigureAwait(false);

            if (_Escalation != null)
            {
                // Every terminal failure is MissionFailed, keyed by the mission. RecoveryExhausted fires only when the
                // recovery coordinator uses up an incident's rescue budget (RS-5.9).
                await _Escalation.FireAsync(EscalationTriggerEnum.MissionFailed, missionId,
                    "Captain " + captain.Id + " failed mission " + missionId + " (" + failureReason + ")", token).ConfigureAwait(false);
            }

            string signalMessage = "Mission " + missionId + " failed: " + failureReason;
            if (captainUnavailable)
            {
                signalMessage += " (captain stalled)";
            }

            Signal signal = new Signal(SignalTypeEnum.Error, signalMessage);
            signal.FromCaptainId = captain.Id;
            await _Database.Signals.CreateAsync(signal, token).ConfigureAwait(false);
        }

        private async Task HaltVoyageAsync(string voyageId, string failedMissionId, string failureReason, CancellationToken token)
        {
            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null) return;
            if (voyage.Status == VoyageStatusEnum.Cancelled || voyage.Status == VoyageStatusEnum.Complete) return;
            VoyageStatusEnum voyageStatusBefore = voyage.Status;

            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);

            // A pipeline voyage (stages chained by dependency, Architect fan-out) halts only the failed stage's own
            // chain: sibling chains keep running, and the voyage settles as Failed once nothing is left active. A
            // voyage of independent missions halts as a whole, as before.
            bool pipelineVoyage = voyageMissions.Any(m => !String.IsNullOrEmpty(m.DependsOnMissionId));
            HashSet<string>? chain = null;
            if (pipelineVoyage)
            {
                chain = new HashSet<string>(StringComparer.Ordinal) { failedMissionId };
                bool grew = true;
                while (grew)
                {
                    grew = false;
                    foreach (Mission candidate in voyageMissions)
                    {
                        if (chain.Contains(candidate.Id) || String.IsNullOrEmpty(candidate.DependsOnMissionId) || !chain.Contains(candidate.DependsOnMissionId!)) continue;
                        chain.Add(candidate.Id);
                        grew = true;
                    }
                }
            }
            else
            {
                voyage.Status = VoyageStatusEnum.Cancelled;
                voyage.CompletedUtc = DateTime.UtcNow;
                voyage.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
            }

            foreach (Mission otherMission in voyageMissions)
            {
                if (otherMission.Id == failedMissionId) continue;
                if (chain != null && !chain.Contains(otherMission.Id)) continue;

                // Work waiting for a person's review is kept for that person to decide.
                if (otherMission.Status == MissionStatusEnum.Review) continue;

                bool isTerminal =
                    otherMission.Status == MissionStatusEnum.Complete ||
                    otherMission.Status == MissionStatusEnum.Failed ||
                    otherMission.Status == MissionStatusEnum.Cancelled ||
                    otherMission.Status == MissionStatusEnum.LandingFailed ||
                    otherMission.Status == MissionStatusEnum.PullRequestOpen ||
                    otherMission.Status == MissionStatusEnum.WorkProduced;

                if (isTerminal) continue;

                bool running = (otherMission.Status == MissionStatusEnum.InProgress || otherMission.Status == MissionStatusEnum.Assigned)
                    && !String.IsNullOrEmpty(otherMission.CaptainId);
                if (otherMission.Status == MissionStatusEnum.Blocked) continue;
                if (running)
                {
                    try
                    {
                        await CancelMissionAsync(otherMission, new MissionCancelOptions
                        {
                            FailureKind = MissionFailureKindEnum.DependencyFailed,
                            FailureReason = "Voyage halted after mission " + failedMissionId + " failed: " + failureReason,
                            BlackBoxStep = BlackBoxStepEnum.DependencyCancelled,
                            ConfigureCapture = context => { context.Voyage = voyage; context.Note = "Cancelled after stopping this mission's owned process."; }
                        }, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                    {
                        _Logging.Warn(_Header + "could not stop halted mission " + otherMission.Id + "; retaining its execution ownership: " + ex.Message);
                    }
                    continue;
                }
                // A pipeline stage still waiting on the failed one is held as Blocked when that is configured.
                bool block = pipelineVoyage && _Settings.BlockDependentsOfFailedStages && otherMission.Status == MissionStatusEnum.Pending;
                MissionStatusEnum haltedStatusBefore = otherMission.Status;
                otherMission.FailureReason = block
                    ? "Blocked by failed dependency " + failedMissionId + " (" + failureReason + "). Restart that mission to continue, or cancel the voyage."
                    : "Voyage halted after mission " + failedMissionId + " failed: " + failureReason;
                otherMission.FailureKind = MissionFailureKindEnum.DependencyFailed;
                otherMission.ProcessId = null;
                otherMission.CompletedUtc = block ? null : DateTime.UtcNow;
                if (!await Transitions.TryTransitionAsync(otherMission, new[] { haltedStatusBefore }, block ? MissionStatusEnum.Blocked : MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false)) continue;
                await BlackBox.RecordMissionFailureAsync(otherMission, haltedStatusBefore, BlackBoxStepEnum.DependencyCancelled, context =>
                {
                    context.Voyage = voyage;
                    context.Note = (block ? "Non-terminal: held as Blocked" : "Cancelled") + " when the voyage halted after mission " + failedMissionId + " failed.";
                }, token).ConfigureAwait(false);


            }

            if (pipelineVoyage)
            {
                List<Mission> after = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
                bool anyActive = after.Any(m => m.Status == MissionStatusEnum.Pending || m.Status == MissionStatusEnum.Blocked || m.Status == MissionStatusEnum.Assigned
                    || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying || m.Status == MissionStatusEnum.WorkProduced || m.Status == MissionStatusEnum.Review
                    || m.Status == MissionStatusEnum.PullRequestOpen || m.Status == MissionStatusEnum.Testing);
                if (!anyActive)
                {
                    voyage.Status = after.Any(m => m.Status == MissionStatusEnum.Complete) ? VoyageStatusEnum.Complete : VoyageStatusEnum.Failed;
                    if (after.Any(m => m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.LandingFailed)) voyage.Status = VoyageStatusEnum.Failed;
                    voyage.CompletedUtc = DateTime.UtcNow;
                    voyage.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
                    if (voyage.Status == VoyageStatusEnum.Failed)
                    {
                        await BlackBox.RecordVoyageFailureAsync(voyage, voyageStatusBefore, BlackBoxStepEnum.StageFailed,
                            "Pipeline stage " + failedMissionId + " failed and nothing else is active: " + failureReason, context =>
                            {
                                context.RootMissionId = failedMissionId;
                                context.HaltReason = failureReason;
                                context.SettlementRule = "A failed pipeline stage halts its own chain; the voyage settles once no mission is active.";
                            }, token).ConfigureAwait(false);
                    }
                }

                await EmitEventAsync("voyage.stage_failed", "Pipeline stage " + failedMissionId + " failed; its following stages were cancelled",
                    entityType: "voyage", entityId: voyage.Id, missionId: failedMissionId, voyageId: voyage.Id, token: token).ConfigureAwait(false);
                return;
            }

            await EmitEventAsync("voyage.cancelled", "Voyage halted after mission " + failedMissionId + " failed",
                entityType: "voyage", entityId: voyage.Id, missionId: failedMissionId, voyageId: voyage.Id, token: token).ConfigureAwait(false);
            await BlackBox.RecordVoyageFailureAsync(voyage, voyageStatusBefore, BlackBoxStepEnum.Halted,
                "Voyage halted after mission " + failedMissionId + " failed: " + failureReason, context =>
                {
                    context.RootMissionId = failedMissionId;
                    context.HaltReason = failureReason;
                }, token).ConfigureAwait(false);
        }

        private async Task MaintainCaptainPoolAsync(CancellationToken token)
        {
            List<Captain> allCaptains = await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false);
            int idleCount = allCaptains.Count(c => c.State == CaptainStateEnum.Idle);
            int totalCount = allCaptains.Count;

            int needed = _Settings.MinIdleCaptains - idleCount;
            if (needed <= 0) return;

            // Respect max captains cap
            if (_Settings.MaxCaptains > 0)
            {
                int headroom = _Settings.MaxCaptains - totalCount;
                if (headroom <= 0) return;
                needed = Math.Min(needed, headroom);
            }

            _Logging.Debug(_Header + "captain pool: " + idleCount + " idle, need " + needed + " more to reach minimum of " + _Settings.MinIdleCaptains);

            for (int i = 0; i < needed; i++)
            {
                // Name captains sequentially based on total count
                string name = "captain-" + (totalCount + i + 1);
                Captain captain = new Captain(name);
                captain.State = CaptainStateEnum.Idle;
                await _Database.Captains.CreateAsync(captain, token).ConfigureAwait(false);
                _Logging.Info(_Header + "auto-spawned captain " + captain.Id + " (" + name + ")");
            }
        }

        DateTime ICaptainLinkHost.UtcNow() => UtcNow();

        Task ICaptainLinkHost.EmitCaptainEventAsync(string eventType, string message, Captain captain, Mission? mission, string? missionId, string payload, CancellationToken token)
            => EmitEventAsync(eventType, message, entityType: "captain", entityId: captain.Id, captainId: captain.Id,
                missionId: mission?.Id ?? missionId, vesselId: mission?.VesselId, voyageId: mission?.VoyageId,
                token: token, tenantId: mission?.TenantId ?? captain.TenantId, userId: mission?.UserId ?? captain.UserId,
                payload: payload);

        private DateTime UtcNow()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        private string StallReason(double idleMinutes, int? thresholdMinutes = null, bool firstOutput = false)
        {
            int threshold = thresholdMinutes ?? _Settings.StallThresholdMinutes;
            if (firstOutput)
                return "No output for " + idleMinutes.ToString("F1") + " min since launch (first-output limit for this model: " + threshold + " min).";
            return "No activity for " + idleMinutes.ToString("F1") + " min (configured stall threshold: " + threshold + " min).";
        }

        // A mission has had no output in this run when its output heartbeat is unset or older than its start.
        private static bool AwaitingFirstOutput(Mission? mission)
        {
            if (mission == null || !mission.StartedUtc.HasValue) return false;
            return !mission.LastHeartbeatUtc.HasValue || mission.LastHeartbeatUtc.Value < mission.StartedUtc.Value;
        }

        private async Task ContinueAfterConfirmedStopAsync(Captain captain, Mission? mission, CaptainStopPurposeEnum purpose, CancellationToken token)
        {
            if (purpose == CaptainStopPurposeEnum.MaxRuntime)
            {
                if (mission != null) await FailMaxRuntimeAsync(captain, mission, token).ConfigureAwait(false);
                return;
            }

            if (purpose == CaptainStopPurposeEnum.Recovery && captain.RecoveryAttempts > 0)
            {
                // The attempt was counted when its stop could not be confirmed; TryRecoverAsync counts it again as it
                // relaunches, so it is handed the count from before that attempt.
                captain.RecoveryAttempts--;
                await _Captains.TryRecoverAsync(captain, token).ConfigureAwait(false);
                return;
            }

            DateTime? heartbeat = captain.LastHeartbeatUtc ?? mission?.StartedUtc;
            double idle = heartbeat.HasValue ? (UtcNow() - heartbeat.Value).TotalMinutes : 0;
            await FailStallRecoveryExhaustedAsync(captain, mission, StallReason(idle), heartbeat, token).ConfigureAwait(false);
        }

        private async Task<List<Captain>> ExpandAssignmentsAsync(Captain captain, CancellationToken token)
        {
            List<Mission> missions = await _Database.Missions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false);
            List<Captain> result = new List<Captain>();
            foreach (Mission mission in missions.Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying))
            {
                Captain scoped = captain.ForMission(mission);
                if (mission.Status == MissionStatusEnum.Verifying && !scoped.ProcessId.HasValue)
                    scoped.ProcessId = await _Database.Captains.ReadMissionProcessAsync(captain.Id, mission.Id, token).ConfigureAwait(false);
                result.Add(scoped);
            }
            return result.Count == 0 ? new List<Captain> { captain } : result;
        }

        private async Task HealthCheckAssignmentsAsync(Captain captain, CancellationToken token)
        {
            List<Captain> assignments = await ExpandAssignmentsAsync(captain, token).ConfigureAwait(false);
            foreach (Captain assignment in assignments)
            {
                try { await HealthCheckCaptainAsync(assignment, token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception ex) { _Logging.Warn(_Header + "mission health check " + assignment.Assignment?.Id + " failed: " + ex.Message); }
            }
            if (assignments.Count > 1 && assignments.All(c => c.State == CaptainStateEnum.Stalled))
                await _Database.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Stalled, token).ConfigureAwait(false);
        }

        private async Task FinishVerificationAsync(Captain captain, Mission mission, int processId, StageAttemptCapture capture, CancellationToken token)
        {
            if (!_VerificationsInProgress.TryAdd(mission.Id, 0)) { capture.Claimed = false; return; }
            try
            {
                DateTime version = mission.LastUpdateUtc;
                if (!await _Database.Captains.ReleaseVerificationCapacityAsync(captain.Id, mission.Id, processId, version, token).ConfigureAwait(false))
                { capture.Claimed = false; return; }
                captain = captain.ForMission(mission);
                captain.RecoveryAttempts = mission.StallRecoveryAttempts;
                EnumerationResult<ArmadaEvent> prior = await _Database.Events.EnumerateAsync(new EnumerationQuery
                { MissionId = mission.Id, EventType = StageCheckEvents.EventType, PageSize = 1, Order = EnumerationOrderEnum.CreatedDescending }, token).ConfigureAwait(false);
                StageCheckResult? check = null;
                ArmadaEvent? saved = prior.Objects.FirstOrDefault();
                if (saved?.Payload != null)
                {
                    DateTime? stamp = StageCheckEvents.ReadVerificationVersion(saved);
                    if (stamp.HasValue && stamp.Value == version)
                        check = StageCheckEvents.Read(saved);
                }
                if (check == null)
                {
                    await EmitEventAsync("mission.stage_check_started", "Stage check queued or running for " + mission.Id,
                        entityType: "mission", entityId: mission.Id, captainId: captain.Id, missionId: mission.Id,
                        vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
                    check = await _Missions.CheckStageWorkAsync(mission, captain, token).ConfigureAwait(false);
                    await RecordStageCheckAsync(mission, captain, check, token).ConfigureAwait(false);
                }
                capture.StageCheck = check;
                Mission? after = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (after == null || after.Status != MissionStatusEnum.Verifying || after.ProcessId.HasValue
                    || after.LastUpdateUtc != version || after.StartedUtc != mission.StartedUtc)
                {
                    await EmitEventAsync("mission.stage_check_stale", "Ignoring a late stage check result for " + mission.Id,
                        entityType: "mission", entityId: mission.Id, missionId: mission.Id, token: token).ConfigureAwait(false);
                    return;
                }
                capture.StartedUtc = mission.StartedUtc;
                capture.DockId = mission.DockId;
                capture.OutputRepairAttemptsBefore = mission.OutputRepairAttempts;
                capture.RedispatchAttemptsBefore = mission.RedispatchAttempts;
                capture.Claimed = true;
                capture.Captain = captain;
                if (check.IsBlocking)
                {
                    string failure = check.FailureMessage ?? "The stage check failed (" + check.Status + "/" + check.Reason + "). Rerun the configured checks.";
                    if (captain.RecoveryAttempts < _Settings.MaxRecoveryAttempts)
                    {
                        if (!await _Missions.TryAdmitVerificationResumeAsync(after, captain, token).ConfigureAwait(false))
                        { capture.Claimed = false; return; }
                        Mission? resumed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                        if (resumed == null) return;
                        after = resumed;
                        if (await TryResumeInPlaceAsync(captain, resumed, failure, token).ConfigureAwait(false)) return;
                    }
                    EscalationMemory checkMemory = new EscalationMemory(failure, BlackBoxStepEnum.StageCheck) { RuntimeFailureKind = RuntimeFailureKindEnum.TaskFailure, ExitCode = check.ExitCode };
                    if (await TryEscalateAsync(captain, after, checkMemory, capture, token).ConfigureAwait(false))
                    { RequestDispatch(); return; }
                    await HandleTerminalProcessExitFailureAsync(captain, after, after.Id, failure, RuntimeFailureKindEnum.TaskFailure, token,
                        step: BlackBoxStepEnum.StageCheck, check: check, exitCode: 0).ConfigureAwait(false);
                    return;
                }
                await ForgetTransientOutageAsync(mission.Id).ConfigureAwait(false);
                await _Missions.HandleClaimedCompletionAsync(captain, mission.Id, version, token).ConfigureAwait(false);
            }
            finally { _VerificationsInProgress.TryRemove(mission.Id, out _); }
        }

        #endregion
    }
}
