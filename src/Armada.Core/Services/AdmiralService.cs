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
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Routing;
    using Armada.Core.Settings;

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

        /// <summary>
        /// The captain service this Admiral runs captains through (agent launch and stop hooks live there).
        /// </summary>
        public ICaptainService Captains => _Captains;

        /// <summary>
        /// The mission service this Admiral runs missions through (diff capture and completion hooks live there).
        /// </summary>
        public IMissionService Missions => _Missions;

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

        /// <summary>
        /// Places and enforces freezes, or null when this process serves none. The health check then only lets go of what released
        /// freezes held.
        /// </summary>
        public FreezeService? Freezes { get; set; } = null;

        /// <summary>
        /// Trials and shadow runs, or null when this process runs none. The health check counts them and ends those that are done.
        /// </summary>
        public TrialService? Trials { get; set; } = null;

        /// <summary>
        /// Landings that wait for the release of a freeze.
        /// </summary>
        public LandingHolds LandingHolds { get; }

        /// <summary>
        /// Landings that wait for someone who may allow them.
        /// </summary>
        public HeldLandings HeldLandings { get; }

        /// <summary>
        /// The host services this Admiral was constructed with (R17-3.1).
        /// </summary>
        public AdmiralHosts Hosts => _Hosts;

        /// <summary>
        /// Starts the turns of employees in the same passes that start missions (2.0.0).
        /// </summary>
        public TurnDispatcher Turns => _Turns;

        /// <summary>
        /// Memory and disk probe consulted before a launch (tests substitute a starved probe).
        /// </summary>
        internal ISystemResourceProbe ResourceProbe
        {
            get => _ResourceProbe;
            set => _ResourceProbe = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Whether the next health check retries dispatch of Pending work.
        /// </summary>
        internal bool RetryDispatchNeeded
        {
            get => _RetryDispatchNeeded;
            set => _RetryDispatchNeeded = value;
        }

        /// <summary>
        /// The captain link monitor (stop confirmation and unreachable captains).
        /// </summary>
        internal CaptainLinkMonitor LinkMonitor => _LinkMonitor;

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

        #region Internal-Members

        /// <summary>Process-exit handling (R17-3.2).</summary>
        internal AdmiralProcessExitHandler ProcessExits { get; }

        /// <summary>The per-captain health phase (R17-3.2).</summary>
        internal AdmiralCaptainHealthCheck CaptainHealth { get; }

        /// <summary>The recovery health phases (R17-3.2).</summary>
        internal AdmiralRecoveryPhases Recovery { get; }

        /// <summary>Startup cleanup of captains whose agent did not survive the Admiral (AG-1.18).</summary>
        internal AdmiralStaleCaptainCleanup StaleCaptains { get; }

        /// <summary>
        /// The single owner of recovery decisions for interrupted and unlanded work (R17-2.3).
        /// </summary>
        /// <summary>
        /// Carries out stage time overruns: budget checks from the health loop, first-response timeouts from process exits
        /// (R17-4.4, R17-4.5).
        /// </summary>
        internal StageOverrunHandler StageOverruns { get; }

        /// <summary>Parks missions on command prompts and resumes them (AG-2.24).</summary>
        public ICliPermissionParking ApprovalParking { get; }

        /// <summary>
        /// Parks missions that wait for the answer to a proposal.
        /// </summary>
        public IProposalParking ProposalParking { get; }

        /// <summary>
        /// Puts missions into a waiting status and starts them again.
        /// </summary>
        public IMissionWaiting Waiting => WaitingMissions;

        internal MissionWaiting WaitingMissions { get; }

        internal UnlandedWorkRecovery WorkRecovery { get; }

        /// <summary>
        /// Asks a person about missions that wait for a change that will not land. Null until the escalations start.
        /// </summary>
        public IDependencyQuestions? DependencyQuestions
        {
            get => EndedDependencies.Questions;
            set => EndedDependencies.Questions = value;
        }

        internal EndedDependencyRelease EndedDependencies { get; }

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal LoggingModule Logging => _Logging;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal ConcurrencyInvariantMonitor ConcurrencyInvariants => _ConcurrencyInvariants;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal AdmissionStuckMonitor AdmissionStuck => _AdmissionStuck;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal DatabaseDriver Database => _Database;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal ArmadaSettings Settings => _Settings;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal TimeoutPolicyCache Timeouts => _Timeouts;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<int, int> ExitsInProgress => _ExitsInProgress;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, byte> ResumingMissions => _ResumingMissions;

        /// <summary>
        /// Whether an exit of this mission's agent is being handled, or the mission is being resumed in place. That handler decides
        /// what runs next. It clears the stored process id first, so this asks by mission and not by process.
        /// </summary>
        internal bool IsExitBeingHandled(string? missionId)
        {
            return !String.IsNullOrEmpty(missionId) && (_ExitingMissions.ContainsKey(missionId) || _ResumingMissions.ContainsKey(missionId));
        }

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> TransientOutageStarts => _TransientOutageStarts;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal RecoveryStateStore RecoveryState => _RecoveryState;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, int> MalformedToolCallExits => _MalformedToolCallExits;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, int> IterationLimitExits => _IterationLimitExits;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, List<long>> CaptainCrashTimes => _CaptainCrashTimes;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal ConcurrentDictionary<string, byte> VerificationsInProgress => _VerificationsInProgress;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal IAgentProcessMonitor? Processes => _Processes;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal ILandingHost? Landing => _Landing;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal IAdmiralNotifications? Notifications => _Notifications;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal ICaptainLoginVerifier? LoginVerifier => _LoginVerifier;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal IRemoteTunnelStatusSource? RemoteTunnel => _RemoteTunnel;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal IVoyageService Voyages => _Voyages;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal IDockService Docks => _Docks;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal IPlaybookService Playbooks => _Playbooks;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal StageOutcomeService StageOutcomes => _StageOutcomes;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, string> DeferralsRecorded => _DeferralsRecorded;

        /// <summary>Shared with the Admiral collaborators.</summary>
        internal DispatchWakeSignal DispatchWake => _DispatchWake;

        #endregion

        #region Private-Members

        internal static readonly TimeSpan StalledCaptainRetryAfter = TimeSpan.FromMinutes(15);

        private string _Header = "[AdmiralService] ";
        internal static readonly TimeSpan AssignedOrphanRecoveryGracePeriod = TimeSpan.FromSeconds(30);
        internal static readonly TimeSpan WorkProducedReleaseGracePeriod = TimeSpan.FromMinutes(2);
        private LoggingModule _Logging;
        private readonly ConcurrencyInvariantMonitor _ConcurrencyInvariants;
        private readonly OrganizationTelemetry _OrganizationTelemetry;
        private readonly ControlTelemetry _ControlTelemetry;
        private readonly OrgAlertService _OrgAlerts;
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
        // The same by mission id, for the time after the exit was claimed, when the mission has no process id.
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _ExitingMissions =
            new System.Collections.Concurrent.ConcurrentDictionary<string, int>(StringComparer.Ordinal);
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
        internal const string StallRemediation = "Remediation: inspect provider/tool progress and pending background work; correct blocked configuration or job lifetime before restarting.";
        private IMissionService _Missions;
        private ScratchWorkspaceService? _ScratchWorkspaces => (_Missions as MissionService)?.ScratchWorkspaces;
        private readonly AdmiralHosts _Hosts;
        private readonly TurnDispatcher _Turns;
        private readonly IAgentProcessMonitor? _Processes;
        private readonly ILandingHost? _Landing;
        private readonly IAdmiralNotifications? _Notifications;
        private readonly ICaptainLoginVerifier? _LoginVerifier;
        private readonly IRemoteTunnelStatusSource? _RemoteTunnel;
        private IVoyageService _Voyages;
        private IDockService _Docks;
        private IPlaybookService _Playbooks;
        private VoyageCreationService _VoyageCreation;
        private readonly PoolExhaustionWatcher _PoolExhaustion;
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
        /// <param name="hosts">Host services (process tracking, landing, notifications, login verification, tunnel status), or null for none (R17-3.1).</param>
        public AdmiralService(
            LoggingModule logging,
            DatabaseDriver database,
            ArmadaSettings settings,
            ICaptainService captains,
            IMissionService missions,
            IVoyageService voyages,
            IDockService docks,
            AdmiralHosts? hosts = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Transitions = new MissionTransitions(database, logging);
            _RecoveryState = new RecoveryStateStore(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            LandingHolds = new LandingHolds(_Database, _Logging);
            HeldLandings = new HeldLandings(_Database, _Logging, _Settings);
            _ConcurrencyInvariants = new ConcurrencyInvariantMonitor(_Database, _Settings, _Logging);
            _OrganizationTelemetry = new OrganizationTelemetry(_Database);
            _ControlTelemetry = new ControlTelemetry(_Database);
            _OrgAlerts = new OrgAlertService(_Database, _Settings, _Logging, new GuardPolicy(_Database, _Settings));
            _Timeouts = new TimeoutPolicyCache(_Database, _Settings);
            _AdmissionStuck = new AdmissionStuckMonitor(_Database);
            _Captains = captains ?? throw new ArgumentNullException(nameof(captains));
            _LinkMonitor = new CaptainLinkMonitor(this, _Database, _Settings, _Captains, _Logging);
            _Missions = missions ?? throw new ArgumentNullException(nameof(missions));
            _Voyages = voyages ?? throw new ArgumentNullException(nameof(voyages));
            _Docks = docks ?? throw new ArgumentNullException(nameof(docks));
            _Playbooks = new PlaybookService(_Database, _Logging);
            _VoyageCreation = new VoyageCreationService(_Logging, _Database, _Settings, _Missions, _Playbooks);
            _PoolExhaustion = new PoolExhaustionWatcher(_Database);
            // DockHosts is assigned after construction, so the provenance probe resolves the host on each probe.
            _StageOutcomes = new StageOutcomeService(_Database, _Logging, new StageProvenanceProbe(_Logging, ProvenanceCommandsFor) { OutboundGuard = new OutboundUrlGuard(_Settings) }, () => (_Missions as MissionService)?.DockHosts, (_Missions as MissionService)?.Findings);
            if (_Missions is MissionService wired) wired.DispatchRequested = RequestDispatch;
            if (_Docks is DockService releases) releases.ReleaseConfirmed = RequestDispatch;
            _VoyageCreation.DispatchRequested = RequestDispatch;
            _Hosts = hosts ?? new AdmiralHosts();
            _Turns = new TurnDispatcher(RequestDispatch);
            _Processes = _Hosts.Processes;
            _Landing = _Hosts.Landing;
            _Notifications = _Hosts.Notifications;
            _LoginVerifier = _Hosts.LoginVerifier;
            _RemoteTunnel = _Hosts.RemoteTunnel;
            ProcessExits = new AdmiralProcessExitHandler(this);
            CaptainHealth = new AdmiralCaptainHealthCheck(this);
            Recovery = new AdmiralRecoveryPhases(this);
            StaleCaptains = new AdmiralStaleCaptainCleanup(this);
            WorkRecovery = new UnlandedWorkRecovery(_Settings);
            EndedDependencies = new EndedDependencyRelease(_Database, Transitions, () => DispatchAdvisor, RequestDispatch, _Logging);
            StageOverruns = new StageOverrunHandler(this);
            WaitingMissions = new MissionWaiting(this);
            MissionApprovalParking parking = new MissionApprovalParking(Database, WaitingMissions);
            ApprovalParking = parking;
            ProposalParking = parking;
            if (_Notifications != null)
            {
                IAdmiralNotifications notifications = _Notifications;
                _ConcurrencyInvariants.EventRecorded = evt => notifications.ConcurrencyEventRecorded(evt);
            }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the transient outage starts a previous run left (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-3.7). Call once at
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
        public Task<Mission> DispatchMissionAsync(Mission mission, CancellationToken token = default)
        {
            return DispatchMissionAsync(null, mission, token);
        }

        /// <inheritdoc />
        public async Task<Mission> DispatchMissionAsync(AuthContext? caller, Mission mission, CancellationToken token = default)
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
            mission.RoutingAdvice = null;
            DispatchRoute route = await _VoyageCreation.RouteMissionAsync(caller, mission, token).ConfigureAwait(false);
            Vessel? dispatchVessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            mission.WorkerEnvelope = WorkerEnvelopeRules.ValidateMissionEnvelope(dispatchVessel?.WorkerEnvelope, mission.WorkerEnvelope);
            await new MissionHierarchyValidator(_Database, _Settings).NormalizeAsync(mission, false, null, token).ConfigureAwait(false);
            MissionDispatchAdvice? advice = dispatchVessel != null ? await _VoyageCreation.AdviseAsync(mission, dispatchVessel, token).ConfigureAwait(false) : null;
            // A review can only follow inside a voyage, so rerouted work that needs one gets a voyage when it joins none.
            if (route.Review != null && String.IsNullOrEmpty(mission.VoyageId))
                mission.VoyageId = (await _VoyageCreation.CreateAsync(caller, new VoyageCreationRequest { Title = mission.Title, Description = mission.Description, VesselId = mission.VesselId, AllowBareVoyage = true }, token).ConfigureAwait(false)).Id;
            Voyage? joined = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            if (joined != null) await _VoyageCreation.Terms.RequireOwnLineageAsync(caller, joined.LineageId, "Voyage " + joined.Id, token).ConfigureAwait(false);
            (await _VoyageCreation.Terms.SettleAsync(caller, joined, dispatchVessel, token).ConfigureAwait(false)).ApplyTo(mission);
            LineageContext.Apply(await _VoyageCreation.Lineages.AttachAsync(new LineageAttachment
            {
                Caller = caller, TenantId = mission.TenantId, UserId = mission.UserId, Voyage = LineageContext.Of(joined)
            }, token).ConfigureAwait(false), mission);
            WorkspaceKindDefaults.Settle(mission);
            ScratchWorkspaceRequest? workspaceRequest = mission.Workspace;
            if (_ScratchWorkspaces != null) await _ScratchWorkspaces.ValidateRequestAsync(mission, token).ConfigureAwait(false);
            mission = await _Database.Missions.CreateAsync(mission, token).ConfigureAwait(false);
            if (route.Review != null) await _VoyageCreation.AddReviewAsync(mission, route.Review, token).ConfigureAwait(false);
            await _VoyageCreation.Router.RecordAsync(mission, route.Advice, token).ConfigureAwait(false);
            if (advice?.SerializedAfterMissionId != null) await EndedDependencyRelease.RecordChainAsync(_Database, mission, token).ConfigureAwait(false);
            if (workspaceRequest != null && _ScratchWorkspaces != null)
            {
                mission.Workspace = workspaceRequest;
                await _ScratchWorkspaces.RecordRequestAsync(mission, token).ConfigureAwait(false);
            }
            await _VoyageCreation.PersistMissionPlaybooksAsync(mission, mission.SelectedPlaybooks, token).ConfigureAwait(false);
            _Logging.Info(_Header + "created mission " + mission.Id + ": " + mission.Title);

            if (!String.IsNullOrEmpty(mission.VesselId) || mission.WorkspaceKind != WorkspaceKindEnum.Dock)
            {
                Vessel? vessel = dispatchVessel ?? (String.IsNullOrEmpty(mission.VesselId) ? WorkspaceVessel.For(mission) : null);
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
            mission.RoutingAdvice = route.Advice;
            return mission;
        }

        /// <inheritdoc />
        public async Task<ArmadaStatus> GetStatusAsync(CancellationToken token = default)
        {
            return await BuildStatusAsync(null, null, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ArmadaStatus> GetStatusAsync(AuthContext caller, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (caller.IsAdmin) return await BuildStatusAsync(null, null, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(caller.TenantId))
            {
                // No tenant means no tenant data; only the server-wide fields are reported.
                ArmadaStatus empty = new ArmadaStatus();
                empty.MemoryPressureDeferrals = System.Threading.Interlocked.Read(ref _MemoryPressureDeferrals);
                if (_RemoteTunnel != null) empty.RemoteTunnel = _RemoteTunnel.GetRemoteTunnelStatus() ?? new RemoteTunnelStatus();
                return empty;
            }

            // A member's lists hold their own work only, so the counts and the events beside them do too. Captains are everybody's.
            return await BuildStatusAsync(caller.TenantId, caller.IsTenantAdmin ? null : caller.UserId ?? "", token).ConfigureAwait(false);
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
            if (cancelStatusBefore != MissionStatusEnum.Cancelled && cancelStatusBefore != MissionStatusEnum.Complete
                && !await Transitions.TryTransitionAsync(mission, new[] { cancelStatusBefore }, MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false))
            {
                // The mission moved on while the cancel ran, for example the dispatcher started it. Cancel it as it is now,
                // with the captain it has now, instead of reporting a cancel that did not happen.
                Mission? moved = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (moved != null && moved.Status != cancelStatusBefore)
                {
                    if (MissionStateMachine.IsTerminal(moved.Status)) return moved;
                    return await CancelMissionAsync(moved, options, token).ConfigureAwait(false);
                }
            }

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
        public async Task StopAllAgentProcessesAsync(CancellationToken token = default)
        {
            if (_Captains.OnStopAgent == null) return;

            List<Captain> workingCaptains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false))
                .Where(c => c.State == CaptainStateEnum.Working || c.ActiveMissionCount > 0).ToList();
            if (workingCaptains.Count == 0) return;

            _Logging.Warn(_Header + "shutdown: stopping " + workingCaptains.Count + " agent process(es) so none are orphaned");
            foreach (Captain owner in workingCaptains)
            foreach (Captain captain in await CaptainHealth.ExpandAssignmentsAsync(owner, token).ConfigureAwait(false))
            {
                if (!captain.ProcessId.HasValue) continue;
                if (_Processes?.IsRemoteProcessTracked(captain.ProcessId.Value) == true)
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
            await RunHealthPhaseAsync("organization telemetry", () => _OrganizationTelemetry.RefreshAsync(DateTime.UtcNow, token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("control telemetry", () => _ControlTelemetry.RefreshAsync(DateTime.UtcNow, token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("organization alerts", () => _OrgAlerts.SweepAsync(DateTime.UtcNow, token), token).ConfigureAwait(false);
            if (Freezes != null) await RunHealthPhaseAsync("freezes that cancel", () => Freezes.EnforceAsync(token), token).ConfigureAwait(false);
            if (Trials != null) await RunHealthPhaseAsync("trials", () => Trials.EvaluateAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("lineages", () => _VoyageCreation.Lineages.SweepAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("lift expired quarantines", () => Recovery.LiftExpiredQuarantinesAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("fail interrupted voyage creations", () => Recovery.FailInterruptedVoyageCreationsAsync(token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("release recovered stalled captains", () => Recovery.ReleaseRecoveredStalledCaptainsAsync(token), token).ConfigureAwait(false);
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
                            await CaptainHealth.HealthCheckAssignmentsAsync(captain, token).ConfigureAwait(false);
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
            await RunHealthPhaseAsync("orphaned mission recovery", () => Recovery.RecoverOrphanedMissionsAsync(token), token).ConfigureAwait(false);

            // A stage that failed or was cancelled by a path that did not cascade (stopping its captain) must not leave the
            // stages after it Pending forever.
            await RunHealthPhaseAsync("stages behind failed dependencies", async () =>
            {
                int settled = await _Missions.SettleStagesBehindFailedDependenciesAsync(token).ConfigureAwait(false);
                if (settled > 0) _Logging.Info(_Header + "settled the waiting stages of " + settled + " failed or cancelled mission(s)");
            }, token).ConfigureAwait(false);

            await RunHealthPhaseAsync("missions behind ended work", () => EndedDependencies.SweepAsync(token), token).ConfigureAwait(false);

            await RunHealthPhaseAsync("interrupted completions", async () =>
            {
                int resumed = await _Missions.ResumeInterruptedCompletionsAsync(token).ConfigureAwait(false);
                if (resumed > 0) _Logging.Info(_Header + "finished " + resumed + " completion(s) that were cut off");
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

            await RunHealthPhaseAsync("held landings", () => LandingHolds.ResumeAsync(_Hosts.Landing, token), token).ConfigureAwait(false);
            await RunHealthPhaseAsync("missing landing handoff recovery", () => Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow, token), token).ConfigureAwait(false);

            // Check for completed voyages
            await RunHealthPhaseAsync("voyage completion", async () =>
            {
                List<Voyage> completedVoyages = await _Voyages.CheckCompletionsAsync(_Missions.IsCompletionInFlight, token).ConfigureAwait(false);
                if (_Notifications == null) return;
                foreach (Voyage completedVoyage in completedVoyages)
                {
                    try { await _Notifications.VoyageCompleteAsync(completedVoyage).ConfigureAwait(false); }
                    catch (Exception ex) { _Logging.Warn(_Header + "voyage completion notification failed: " + ex.ToString()); }
                }
            }, token).ConfigureAwait(false);

            // Reconcile PullRequestOpen missions: check if their PRs have been merged
            await RunHealthPhaseAsync("pull request reconciliation", () => Recovery.ReconcilePullRequestMissionsAsync(token), token).ConfigureAwait(false);

            // One landing reconciliation sweep (RS-9.2): one scan of unlanded missions, then each case.
            if (_Landing != null)
            {
                await RunHealthPhaseAsync("landing reconciliation", async () =>
                {
                    int changed = await _Landing.ReconcileLandingsAsync(token).ConfigureAwait(false);
                    if (changed > 0) _Logging.Info(_Header + "landing reconciliation changed " + changed + " mission(s) or dock(s)");
                }, token).ConfigureAwait(false);
            }

            // Release captains held by missions whose review has gone overdue (dock preserved).
            await RunHealthPhaseAsync("overdue review recovery", () => Recovery.RecoverOverdueReviewsAsync(token), token).ConfigureAwait(false);

            // Reclaim docks stuck in Provisioned state with no active captain
            await RunHealthPhaseAsync("orphaned dock reclamation", () => Recovery.ReclaimOrphanedDocksAsync(token), token).ConfigureAwait(false);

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

            // An Event trigger on pool.exhausted replaces the PoolExhausted escalation rule (AG-5.17).
            await RunHealthPhaseAsync("pool exhaustion", () => _PoolExhaustion.ObserveAsync(token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<int> CloseInterruptedWaitsAsync(CancellationToken token = default) => _Missions.CloseInterruptedWaitsAsync(token);

        /// <inheritdoc />
        public Task CleanupStaleCaptainsAsync(CancellationToken token = default) => StaleCaptains.CleanupAsync(token);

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

            StageTrace.Exited(missionId, exitInfo);
            StageAttemptCapture capture = new StageAttemptCapture { MissionId = missionId, ExitCode = exitInfo.ExitCode, RuntimeFailureKind = exitInfo.FailureKind };
            // While this runs (it can verify the stage for many minutes) the health check leaves the process and its mission alone.
            _ExitsInProgress.AddOrUpdate(processId, 1, (_, count) => count + 1);
            _ExitingMissions.AddOrUpdate(missionId, 1, (_, count) => count + 1);
            try
            {
                // An unreachable or stop-pending captain is settled by its exit.
                await _LinkMonitor.CloseEpisodeOnExitAsync(captainId, missionId, processId, token).ConfigureAwait(false);
                await ProcessExits.HandleProcessExitCoreAsync(processId, exitInfo, captainId, missionId, capture, token).ConfigureAwait(false);
            }
            finally
            {
                if (_ExitsInProgress.AddOrUpdate(processId, 0, (_, count) => count - 1) <= 0) _ExitsInProgress.TryRemove(processId, out _);
                if (_ExitingMissions.AddOrUpdate(missionId, 0, (_, count) => count - 1) <= 0) _ExitingMissions.TryRemove(missionId, out _);
                // One outcome per claimed exit, recorded after Armada has acted on it so the disposition is known.
                if (capture.Claimed && !token.IsCancellationRequested)
                    await _StageOutcomes.RecordAttemptAsync(capture, token).ConfigureAwait(false);
            }
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Build the status summary across every tenant (null) or for one tenant.
        /// </summary>
        private async Task<ArmadaStatus> BuildStatusAsync(string? tenantId, string? userId, CancellationToken token)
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
            Dictionary<MissionStatusEnum, int> missionCounts = userId != null
                ? await _Database.Missions.CountByStatusAsync(tenantId!, userId, token).ConfigureAwait(false)
                : scoped
                ? await _Database.Missions.CountByStatusAsync(tenantId!, token).ConfigureAwait(false)
                : await _Database.Missions.CountByStatusAsync(token).ConfigureAwait(false);
            foreach (KeyValuePair<MissionStatusEnum, int> kvp in missionCounts)
            {
                if (kvp.Value > 0) status.MissionsByStatus[kvp.Key.ToString()] = kvp.Value;
            }

            // Active voyage counts, counted in the database (a one-row page carries the exact total). The voyages
            // themselves are read one page at a time through IVoyageService.EnumerateProgressAsync.
            status.InProgressVoyages = await CountVoyagesAsync(tenantId, userId, VoyageStatusEnum.InProgress, token).ConfigureAwait(false);
            status.OpenVoyages = await CountVoyagesAsync(tenantId, userId, VoyageStatusEnum.Open, token).ConfigureAwait(false);
            status.ActiveVoyages = status.InProgressVoyages + status.OpenVoyages;
            status.MemoryPressureDeferrals = System.Threading.Interlocked.Read(ref _MemoryPressureDeferrals);

            status.RecentEvents = userId != null
                ? (await _Database.Events.EnumerateAsync(tenantId!, userId, new EnumerationQuery { MaxResults = ArmadaStatus.RecentEventCount }, token).ConfigureAwait(false)).Objects
                : scoped
                ? await _Database.Events.EnumerateRecentAsync(tenantId!, ArmadaStatus.RecentEventCount, token).ConfigureAwait(false)
                : await _Database.Events.EnumerateRecentAsync(ArmadaStatus.RecentEventCount, token).ConfigureAwait(false);

            if (_RemoteTunnel != null)
            {
                status.RemoteTunnel = _RemoteTunnel.GetRemoteTunnelStatus() ?? new RemoteTunnelStatus();
            }

            return status;
        }

        private async Task<int> CountVoyagesAsync(string? tenantId, string? userId, VoyageStatusEnum voyageStatus, CancellationToken token)
        {
            EnumerationQuery query = new EnumerationQuery { MaxResults = CollectionLimits.MinPageSize, Status = voyageStatus.ToString() };
            EnumerationResult<Voyage> page = userId != null
                ? await _Database.Voyages.EnumerateAsync(tenantId!, userId, query, token).ConfigureAwait(false)
                : !String.IsNullOrEmpty(tenantId)
                ? await _Database.Voyages.EnumerateAsync(tenantId!, query, token).ConfigureAwait(false)
                : await _Database.Voyages.EnumerateAsync(query, token).ConfigureAwait(false);
            return (int)Math.Min(int.MaxValue, page.TotalRecords);
        }

        internal async Task EmitEventAsync(string eventType, string message,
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
            // One capacity model for the whole pass (RS-4.8): when no captain has room under any cap, no mission is tried.
            using IDisposable pass = _Missions.BeginDispatchPass();
            if (_Turns.HasWaiting) await _Missions.AdmitTurnsAsync(_Turns, MemoryHold()?.Reason, token).ConfigureAwait(false);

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

            bool hasCapacity = await HasAvailableCapacityAsync(token).ConfigureAwait(false);
            if (!hasCapacity)
            {
                await RecordMemoryDeferralsAsync(pendingMissions, token).ConfigureAwait(false);
                return false;
            }

            bool anyFailed = false;
            Dictionary<string, Vessel?> vessels = new Dictionary<string, Vessel?>(StringComparer.Ordinal);

            // AG-6.12: within a priority, waiting work is tried in turn by lineage root.
            foreach (Mission mission in await Armada.Core.Services.Routing.FairQueue.OrderAsync(_Database, pendingMissions, token).ConfigureAwait(false))
            {
                hasCapacity = await HasAvailableCapacityAsync(token).ConfigureAwait(false);
                if (!hasCapacity) break;

                // A mission without a vessel runs only when it needs no repository (workspace kind Scratch or None, AG-6.7).
                if (string.IsNullOrEmpty(mission.VesselId) && mission.WorkspaceKind == WorkspaceKindEnum.Dock) continue;

                // One mission that throws (a bad record, a provider error) is logged and retried next cycle; it must
                // not keep every mission behind it from being dispatched.
                try
                {
                    Vessel? vessel;
                    if (String.IsNullOrEmpty(mission.VesselId)) vessel = WorkspaceVessel.For(mission);
                    else if (!vessels.TryGetValue(mission.VesselId, out vessel))
                        vessels[mission.VesselId] = vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                    if (vessel == null && mission.WorkspaceKind != WorkspaceKindEnum.Dock) vessel = WorkspaceVessel.For(mission);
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

            _LastMemoryDeferral = MemoryHold();
            if (_LastMemoryDeferral != null)
            {
                System.Threading.Interlocked.Increment(ref _MemoryPressureDeferrals);
                _Logging.Info(_Header + "capacity gate " + _LastMemoryDeferral.Reason);
                return false;
            }

            _DeferralsRecorded.Clear();
            return capacity.AnyCaptainHasRoom;
        }

        // Resource-pressure admission: defer rather than launch a captain onto a memory-starved host, where it would be
        // OOM-killed mid-run. Null when the floor is 0 (disabled), when there is enough memory, and when host memory cannot
        // be measured.
        private MissionDispatchDeferredPayload? MemoryHold()
        {
            if (_Settings.MinAvailableMemoryBytesForLaunch <= 0) return null;
            long available = _ResourceProbe.GetAvailablePhysicalBytes();
            long total = _ResourceProbe.GetTotalPhysicalBytes();
            AdmissionDecision admission = ResourceAdmission.Evaluate(available, total, _Settings.MinAvailableMemoryBytesForLaunch);
            if (admission.Admit) return null;
            return new MissionDispatchDeferredPayload
            {
                Reason = admission.DeferReason ?? "deferred for memory pressure",
                AvailableBytes = available >= 0 ? available : (long?)null,
                TotalBytes = total >= 0 ? total : (long?)null,
                MinimumAvailableBytes = _Settings.MinAvailableMemoryBytesForLaunch
            };
        }

        private IHostCommandExecutor? ProvenanceCommandsFor(string? harborId)
        {
            DockHostResolver? hosts = (_Missions as MissionService)?.DockHosts;
            // A hosted Admiral (2.0.0) never runs a runtime on its own host to read its version.
            if (String.IsNullOrEmpty(harborId) && _Settings.HostedMode) return null;
            if (String.IsNullOrEmpty(harborId)) return hosts != null ? hosts.Local.Commands : new LocalHostCommandExecutor();
            if (hosts?.Harbors == null) return null;
            return hosts.ForHarbor(harborId!).Commands;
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
                await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, captain.TenantId, TenantLimitKindEnum.Captains, token).ConfigureAwait(false);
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

        internal DateTime UtcNow()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        #endregion
    }
}
