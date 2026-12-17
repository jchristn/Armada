namespace Armada.Server
{
    using System.Diagnostics;
    using System.IO;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Handles agent process lifecycle: launching, heartbeats, output parsing, process exit, and stopping.
    /// </summary>
    public class AgentLifecycleHandler
    {
        #region Public-Members

        /// <summary>
        /// Time source. In-process intervals (the mission-heartbeat write throttle and how long a handled process
        /// exit is remembered) are measured on its monotonic clock, never its wall clock, so a wall-clock jump (the
        /// host sleeping and waking, an NTP step) cannot forget a handled exit early or suppress heartbeat writes.
        /// Defaults to <see cref="TimeProvider.System"/>; tests substitute a provider whose wall clock jumps.
        /// </summary>
        internal TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? throw new ArgumentNullException(nameof(Time));
        }

        /// <summary>
        /// The latest activity of each running mission's captain (from its runtime's structured output), read by the
        /// mission REST route and the WebSocket mission events.
        /// </summary>
        public MissionActivityTracker MissionActivity { get; } = new MissionActivityTracker();

        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, RuntimeToolWaitTracker> _ToolWaits = new System.Collections.Concurrent.ConcurrentDictionary<int, RuntimeToolWaitTracker>();

        /// <summary>Oldest outstanding tool for this process launch, or null when it is not waiting on a tool.</summary>
        public DateTime? GetToolWaitStartedUtc(int processId)
        {
            return _ToolWaits.TryGetValue(processId, out RuntimeToolWaitTracker? tracker) ? tracker.StartedUtc : null;
        }

        /// <summary>Bound on one model-validation process after launch; tests may shorten it.</summary>
        internal TimeSpan ModelValidationTimeout
        {
            get => _ModelValidationTimeout;
            set => _ModelValidationTimeout = value > TimeSpan.Zero ? value : throw new ArgumentOutOfRangeException(nameof(value));
        }

        #endregion

        /// <summary>
        /// Mission status transitions (RS-3.5); the server replaces this with the instance shared across services.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        /// <summary>
        /// Records and broadcasts an event with a typed payload (event type, message, entity type, entity id, captain,
        /// mission, vessel, voyage, payload). Used for <c>captain.launched</c> of a captain bound to a runtime login, whose
        /// payload names the login, its account and the harness version observed at launch (ML-2.8). Null falls back to
        /// the plain event without a payload.
        /// </summary>
        public Func<string, string, string?, string?, string?, string?, string?, string?, object?, Task>? EmitPayloadEventAsync { get; set; } = null;

        #region Internal-Members

        /// <summary>Dock placement and launch executors (R17-3.2).</summary>
        internal AgentLaunchPlacement Placement { get; }

        /// <summary>Model reachability checks (R17-3.2).</summary>
        internal AgentModelValidator Models { get; }

        /// <summary>Process liveness and heartbeats (R17-3.2).</summary>
        internal AgentProcessLiveness Liveness { get; }

        /// <summary>Tool-wait trackers by process id.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<int, RuntimeToolWaitTracker> ToolWaits => _ToolWaits;

        /// <summary>Captain id by agent process id. Lock this map (it also guards the mission map) before use.</summary>
        internal Dictionary<int, string> ProcessToCaptain => _ProcessToCaptain;

        /// <summary>Mission id by agent process id; guarded by the lock on <see cref="ProcessToCaptain"/>.</summary>
        internal Dictionary<int, string> ProcessToMission => _ProcessToMission;

        /// <summary>Buffered agent output by mission id.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, BoundedTextBuffer> MissionOutput => _MissionOutput;

        /// <summary>Final message file path by mission id.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, string> MissionFinalMessageFiles => _MissionFinalMessageFiles;

        /// <summary>Process liveness heartbeat loops by process id.</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<int, CancellationTokenSource> ProcessHeartbeatLoops => _ProcessHeartbeatLoops;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal CliPermissionService? CliPermissions => _CliPermissions;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal DatabaseDriver Database => _Database;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal Func<string, ModelEndpoint?>? EndpointResolver => _EndpointResolver;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal HarborConnectionManager? HarborConnections => _HarborConnections;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal static int HarborDockProbeTimeoutMs => _HarborDockProbeTimeoutMs;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal IHostProcessExecutor HostProcessExecutor => _HostProcessExecutor;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> LocalLaunchStarts => _LocalLaunchStarts;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal LoggingModule Logging => _Logging;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal static int MaxPapercutsPerMission => _MaxPapercutsPerMission;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal TimeSpan MissionHeartbeatPersistInterval => _MissionHeartbeatPersistInterval;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, long> MissionHeartbeatWrites => _MissionHeartbeatWrites;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, int> MissionPapercutCounts => _MissionPapercutCounts;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, ChatTurnTelemetryRecorder> MissionTelemetry => _MissionTelemetry;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal MuxHostResolver MuxHosts => _MuxHosts;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal System.Collections.Concurrent.ConcurrentDictionary<string, RemoteAgentRuntime> RemoteMissionRuntimes => _RemoteMissionRuntimes;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal AgentRuntimeFactory RuntimeFactory => _RuntimeFactory;

        /// <summary>Shared with the AgentLifecycleHandler collaborators (R17-3.2).</summary>
        internal ArmadaSettings Settings => _Settings;

        #endregion

        #region Private-Members

        private string _Header = "[AgentLifecycle] ";
        private LoggingModule _Logging;
        private DatabaseDriver _Database;
        private ArmadaSettings _Settings;
        private AgentRuntimeFactory _RuntimeFactory;
        private IHostProcessExecutor _HostProcessExecutor;
        private ISessionTokenService? _SessionTokens = null;
        private CliPermissionService? _CliPermissions = null;
        private HarborConnectionManager? _HarborConnections;
        private Func<string, ModelEndpoint?>? _EndpointResolver;
        private MuxHostResolver _MuxHosts;
        private IAdmiralService _Admiral;
        private IMessageTemplateService _TemplateService;
        private IPromptTemplateService? _PromptTemplateService;
        private ArmadaWebSocketHub? _WebSocketHub;
        private Func<string, string, string?, string?, string?, string?, string?, string?, Task> _EmitEventAsync;
        private TimeSpan _ModelValidationTimeout = TimeSpan.FromSeconds(30);
        private readonly TimeSpan _MissionHeartbeatPersistInterval = TimeSpan.FromSeconds(15);
        private readonly TimeSpan _HandledProcessExitRetention = TimeSpan.FromMinutes(5);
        private TimeProvider _Time = TimeProvider.System;
        private const int _MaxMissionOutputChars = 262144;

        /// <summary>
        /// Bounds how many papercuts one mission can store. A captain is asked for ten at most,
        /// so the store never receives more than the brief requested.
        /// </summary>
        private const int _MaxPapercutsPerMission = 10;

        /// <summary>
        /// Accumulates agent stdout per mission for pipeline handoff.
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<string, BoundedTextBuffer> _MissionOutput = new System.Collections.Concurrent.ConcurrentDictionary<string, BoundedTextBuffer>();

        /// <summary>
        /// Tracks how many papercuts each mission has stored, so a runaway reporter is capped.
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<string, int> _MissionPapercutCounts = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();

        /// <summary>
        /// Throttles mission heartbeat persistence so verbose logs do not rewrite mission/voyage rows on every output line.
        /// Values are monotonic timestamps (<see cref="Time"/>) of the last persisted write.
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<string, long> _MissionHeartbeatWrites = new System.Collections.Concurrent.ConcurrentDictionary<string, long>();
        private System.Collections.Concurrent.ConcurrentDictionary<string, long> _CaptainHeartbeatWrites = new System.Collections.Concurrent.ConcurrentDictionary<string, long>();

        /// <summary>
        /// Tracks per-mission final response artifacts so canonical agent output can be recovered even if live streaming is noisy.
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<string, string> _MissionFinalMessageFiles = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();

        /// <summary>
        /// Per-mission telemetry of the running captain, observed over the CLI's raw stdout (before any structured
        /// decoding), so the runtime's own usage report (Claude Code's result event, Codex's turn.completed, Mux's
        /// run_completed) and model are known when the mission completes. Taken by <see cref="TakeMissionTelemetry"/>.
        /// </summary>
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, byte> _StoppingProcesses = new System.Collections.Concurrent.ConcurrentDictionary<int, byte>();
        // Exact start times of local agent processes launched by this Admiral, by process id (also persisted on the mission).
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, DateTime> _LocalLaunchStarts = new System.Collections.Concurrent.ConcurrentDictionary<int, DateTime>();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, RemoteAgentRuntime> _RemoteMissionRuntimes = new System.Collections.Concurrent.ConcurrentDictionary<string, RemoteAgentRuntime>(StringComparer.Ordinal);

        private System.Collections.Concurrent.ConcurrentDictionary<string, ChatTurnTelemetryRecorder> _MissionTelemetry = new System.Collections.Concurrent.ConcurrentDictionary<string, ChatTurnTelemetryRecorder>(StringComparer.Ordinal);

        /// <summary>
        /// How long to wait for a Harbor to confirm that a mission's dock exists on its host before a launch.
        /// </summary>
        private const int _HarborDockProbeTimeoutMs = 15000;

        private System.Collections.Concurrent.ConcurrentDictionary<string, PendingLaunchInfo> _PendingLaunches = new System.Collections.Concurrent.ConcurrentDictionary<string, PendingLaunchInfo>();

        /// <summary>
        /// Per running mission, the throttle that broadcasts its captain's activity on the WebSocket (at most about once a
        /// second, newest wins).
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<string, LatestValueThrottle<RuntimeActivity>> _ActivityBroadcasts = new System.Collections.Concurrent.ConcurrentDictionary<string, LatestValueThrottle<RuntimeActivity>>(StringComparer.Ordinal);

        private static readonly TimeSpan _ActivityBroadcastInterval = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Maps process IDs to captain IDs for progress tracking.
        /// </summary>
        private Dictionary<int, string> _ProcessToCaptain = new Dictionary<int, string>();

        /// <summary>
        /// Maps process IDs to mission IDs for per-mission progress tracking.
        /// </summary>
        private Dictionary<int, string> _ProcessToMission = new Dictionary<int, string>();

        /// <summary>
        /// Tracks process IDs whose exit has been received via the OnProcessExited callback.
        /// Used by the health check to avoid racing with the async exit handler.
        /// Entries are pruned after 5 minutes. Values are monotonic timestamps (<see cref="Time"/>).
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<int, long> _HandledProcessExits = new System.Collections.Concurrent.ConcurrentDictionary<int, long>();

        /// <summary>
        /// The last structured provider error each running process reported (see IAgentRuntime.OnProviderError).
        /// Consumed when the process exits to decide its typed exit outcome.
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<int, RuntimeProviderError> _ProcessProviderErrors = new System.Collections.Concurrent.ConcurrentDictionary<int, RuntimeProviderError>();

        /// <summary>
        /// Tracks per-process liveness heartbeat loops so silent-but-busy runtimes still refresh telemetry.
        /// </summary>
        private System.Collections.Concurrent.ConcurrentDictionary<int, CancellationTokenSource> _ProcessHeartbeatLoops = new System.Collections.Concurrent.ConcurrentDictionary<int, CancellationTokenSource>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="runtimeFactory">Agent runtime factory.</param>
        /// <param name="admiral">Admiral service.</param>
        /// <param name="templateService">Message template service.</param>
        /// <param name="promptTemplateService">Prompt template service (optional).</param>
        /// <param name="webSocketHub">WebSocket hub (nullable).</param>
        /// <param name="emitEventAsync">Delegate to emit events.</param>
        public AgentLifecycleHandler(
            LoggingModule logging,
            DatabaseDriver database,
            ArmadaSettings settings,
            AgentRuntimeFactory runtimeFactory,
            IAdmiralService admiral,
            IMessageTemplateService templateService,
            IPromptTemplateService? promptTemplateService,
            ArmadaWebSocketHub? webSocketHub,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEventAsync)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Transitions = new MissionTransitions(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _RuntimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
            _HostProcessExecutor = new LocalHostProcessExecutor(_RuntimeFactory);
            _MuxHosts = new MuxHostResolver(_Settings, _Database, () => _HarborConnections, _Logging);
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _TemplateService = templateService ?? throw new ArgumentNullException(nameof(templateService));
            _PromptTemplateService = promptTemplateService;
            _WebSocketHub = webSocketHub;
            _EmitEventAsync = emitEventAsync ?? throw new ArgumentNullException(nameof(emitEventAsync));
            Placement = new AgentLaunchPlacement(this);
            Models = new AgentModelValidator(this);
            Liveness = new AgentProcessLiveness(this);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Provide the Harbor connection manager so captain launches are delegated to a connected Harbor by
        /// default. When set and a Harbor is eligible, launches run on the Harbor host; when null or no Harbor
        /// is eligible, launches fall back to in-process (local) execution, unless requireHarborForLaunch is on
        /// (then the launch is refused).
        /// </summary>
        /// <param name="manager">Harbor connection manager, or null to force local execution.</param>
        public void SetHarborConnections(HarborConnectionManager? manager)
        {
            _HarborConnections = manager;
        }

        /// <summary>
        /// Provide the session token service used to mint mission-scoped MCP tokens for captain launches
        /// (<c>Mcp.MissionScopedTokens</c>). When null, captains launch without a token, as before.
        /// </summary>
        /// <param name="tokens">Session token service, or null.</param>
        public void SetSessionTokenService(ISessionTokenService? tokens)
        {
            _SessionTokens = tokens;
        }

        /// <summary>
        /// Provide the CLI permission service: pending permission prompts of a mission are cancelled when its captain
        /// process exits.
        /// </summary>
        /// <param name="service">Service, or null.</param>
        public void SetCliPermissionService(CliPermissionService? service)
        {
            _CliPermissions = service;
        }

        /// <summary>
        /// Mint a mission-scoped MCP session token for a captain launch, or null when tokens are disabled, no token
        /// service is configured, or the mission has no owner. The token lives at most as long as a mission may run
        /// (plus slack) and stops working as soon as the mission leaves Assigned / InProgress or changes captain.
        /// </summary>
        /// <param name="captain">Captain being launched.</param>
        /// <param name="mission">Mission the captain runs.</param>
        /// <returns>Token, or null.</returns>
        public string? MintMissionToken(Captain captain, Mission mission)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (_SessionTokens == null || !_Settings.Mcp.MissionScopedTokens) return null;
            if (String.IsNullOrEmpty(mission.TenantId) || String.IsNullOrEmpty(mission.UserId)) return null;
            // A model profile can raise the runtime ceiling up to TimeoutPolicyResolver.MaxScale times the global (RS-8.8).
            int runtimeMinutes = _Settings.MaxMissionRuntimeMinutes > 0 ? (int)Math.Ceiling(_Settings.MaxMissionRuntimeMinutes * TimeoutPolicyResolver.MaxScale) : 24 * 60;
            TimeSpan lifetime = TimeSpan.FromMinutes(runtimeMinutes + 30);
            return _SessionTokens.CreateMissionScopedToken(mission.TenantId!, mission.UserId!, mission.Id, captain.Id, lifetime).Token;
        }

        /// <summary>
        /// Provide the model-endpoint resolver so an API-endpoint captain delegated to a Harbor can have its
        /// inference endpoint shipped in the launch (the Harbor has no database to resolve it).
        /// </summary>
        /// <param name="resolver">Resolver mapping a model-endpoint id to a ModelEndpoint, or null.</param>
        public void SetEndpointResolver(Func<string, ModelEndpoint?>? resolver)
        {
            _EndpointResolver = resolver;
        }

        /// <summary>
        /// Read a mission's output without consuming it: the final-message artifact when present, otherwise the
        /// accumulated stdout. Used before completion (the stage check) to see the stage's reported outcome.
        /// </summary>
        /// <param name="missionId">The mission.</param>
        /// <returns>The output, or null.</returns>
        public string? PeekMissionOutput(string missionId)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            if (_MissionFinalMessageFiles.TryGetValue(missionId, out string? finalMessageFilePath) && !String.IsNullOrEmpty(finalMessageFilePath))
            {
                try
                {
                    if (File.Exists(finalMessageFilePath))
                    {
                        string finalMessage = File.ReadAllText(finalMessageFilePath).Trim();
                        if (!String.IsNullOrEmpty(finalMessage)) return finalMessage;
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    _Logging.Debug(_Header + "could not read the final message artifact for mission " + missionId + ": " + ex.Message);
                }
            }
            if (_MissionOutput.TryGetValue(missionId, out BoundedTextBuffer? sb))
            {
                lock (sb)
                {
                    string text = sb.ToString().Trim();
                    return text.Length > 0 ? text : null;
                }
            }
            return null;
        }

        /// <summary>
        /// Retrieve and clear accumulated stdout output for a mission.
        /// Used by pipeline handoff to pass agent output to the next stage.
        /// </summary>
        public string? GetAndClearMissionOutput(string missionId)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            _MissionPapercutCounts.TryRemove(missionId, out _);
            string? streamedOutput = null;
            if (_MissionOutput.TryRemove(missionId, out BoundedTextBuffer? sb))
            {
                streamedOutput = sb.ToString().Trim();
                if (String.IsNullOrEmpty(streamedOutput))
                    streamedOutput = null;
            }

            if (_MissionFinalMessageFiles.TryRemove(missionId, out string? finalMessageFilePath) &&
                !String.IsNullOrEmpty(finalMessageFilePath))
            {
                try
                {
                    if (File.Exists(finalMessageFilePath))
                    {
                        string finalMessage = File.ReadAllText(finalMessageFilePath).Trim();
                        try { File.Delete(finalMessageFilePath); } catch { }
                        if (!String.IsNullOrEmpty(finalMessage))
                            return finalMessage;
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error reading final message artifact for mission " + missionId + ": " + ex.ToString());
                }
            }

            return streamedOutput;
        }

        /// <summary>
        /// Take (and forget) the telemetry recorded for a mission's latest launch: the token counts, cost, and model its
        /// runtime reported in its raw output, observed on the Admiral host and for a Harbor run alike. Null when the
        /// mission has no launch recorded, or it was already taken.
        /// </summary>
        /// <param name="missionId">Mission ID.</param>
        /// <returns>The recorder, or null.</returns>
        public ChatTurnTelemetryRecorder? TakeMissionTelemetry(string missionId)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            return _MissionTelemetry.TryRemove(missionId, out ChatTurnTelemetryRecorder? recorder) ? recorder : null;
        }

        /// <summary>
        /// Check whether a process exit has already been received for the given PID.
        /// The health check uses this to avoid triggering recovery for a process
        /// whose exit is already being handled by the async exit callback.
        /// </summary>
        /// <param name="processId">OS process ID to check.</param>
        /// <returns>True if the exit callback has already fired for this PID.</returns>
        public bool IsProcessExitHandled(int processId)
        {
            // Prune entries older than 5 minutes, on the monotonic clock: on the wall clock a sleep/wake jump forgot a
            // just-handled exit, and the health check could then race the exit handler.
            long now = _Time.GetTimestamp();
            foreach (System.Collections.Generic.KeyValuePair<int, long> kvp in _HandledProcessExits)
            {
                if (_Time.GetElapsedTime(kvp.Value, now) > _HandledProcessExitRetention)
                    _HandledProcessExits.TryRemove(kvp.Key, out _);
            }

            return _HandledProcessExits.ContainsKey(processId);
        }

        /// <summary>
        /// Check whether a process was launched by this handler and is still awaiting its runtime's exit callback.
        /// Such a process is owned by that callback; the health check treats it as alive instead of probing the
        /// operating system, which cannot see an in-process ApiEndpoint loop (synthetic process id) or a Harbor-hosted
        /// process and would misreport either as vanished.
        /// </summary>
        /// <param name="processId">Process ID (OS, synthetic, or Harbor-mapped) returned by the runtime at launch.</param>
        /// <returns>True while the process is mapped to a captain and its exit has not been received.</returns>
        public bool IsProcessTracked(int processId)
        {
            lock (_ProcessToCaptain)
            {
                return _ProcessToCaptain.ContainsKey(processId);
            }
        }

        /// <summary>
        /// Set or update the WebSocket hub reference (created after this handler).
        /// </summary>
        /// <param name="hub">WebSocket hub instance, or null.</param>
        public void SetWebSocketHub(ArmadaWebSocketHub? hub)
        {
            _WebSocketHub = hub;
        }

        /// <summary>
        /// Whether a merged captain update changes the model binding.
        /// The binding is <see cref="Captain.Model"/>, <see cref="Captain.Runtime"/>, and
        /// <see cref="Captain.ModelEndpointId"/>.
        /// </summary>
        /// <param name="stored">Captain currently stored.</param>
        /// <param name="updated">Captain after the update is merged.</param>
        /// <returns>True when any of the three fields differ.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="stored"/> or <paramref name="updated"/> is null.</exception>
        public static bool ModelBindingChanged(Captain stored, Captain updated)
        {
            if (stored == null) throw new ArgumentNullException(nameof(stored));
            if (updated == null) throw new ArgumentNullException(nameof(updated));
            if (stored.Runtime != updated.Runtime) return true;
            if (!String.Equals(stored.Model, updated.Model, StringComparison.Ordinal)) return true;
            if (!String.Equals(stored.ModelEndpointId, updated.ModelEndpointId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Release local observers while leaving Harbor mission processes running.</summary>
        public void DetachHarborMissions()
        {
            foreach (KeyValuePair<string, RemoteAgentRuntime> pair in _RemoteMissionRuntimes)
            {
                if (_RemoteMissionRuntimes.TryRemove(pair)) pair.Value.Detach();
            }
        }

        /// <summary>
        /// Recover Harbor mission ownership before the REST listener accepts reconnects. Runtime callbacks, log artifacts,
        /// process maps and completion handling are restored; no launch request is sent to the Harbor.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of restored jobs.</returns>
        public async Task<int> RestoreHarborMissionsAsync(CancellationToken token = default)
        {
            if (_HarborConnections == null) return 0;
            int restored = 0;
            List<Captain> captains = (await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false))
                .Where(c => c.State == CaptainStateEnum.Working || c.ActiveMissionCount > 0).ToList();
            foreach (Captain owner in captains)
            foreach (Mission assignment in (await _Database.Missions.EnumerateByCaptainAsync(owner.Id, token).ConfigureAwait(false)).Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress))
            {
                Captain captain = owner.ForMission(assignment);
                int? recordedProcess = await _Database.Captains.ReadMissionProcessAsync(owner.Id, assignment.Id, token).ConfigureAwait(false);
                if (recordedProcess.HasValue && assignment.ProcessId.HasValue && recordedProcess != assignment.ProcessId) continue;
                if (!captain.ProcessId.HasValue && recordedProcess.HasValue) captain.ProcessId = recordedProcess;
                if (!captain.ProcessId.HasValue || String.IsNullOrEmpty(captain.Assignment?.Id) || _RemoteMissionRuntimes.ContainsKey(captain.Assignment!.Id!)) continue;
                Mission? mission = await _Database.Missions.ReadAsync(captain.Assignment!.Id!, token).ConfigureAwait(false);
                if (mission == null || (mission.Status != MissionStatusEnum.InProgress && mission.Status != MissionStatusEnum.Assigned)
                    || mission.CaptainId != captain.Id || (mission.ProcessId.HasValue && mission.ProcessId != captain.ProcessId) || String.IsNullOrEmpty(mission.DockId)) continue;
                Dock? dock = await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
                if (dock == null || !dock.Active || String.IsNullOrEmpty(dock.HarborId)) continue;
                List<HarborJobRecord> jobs = await _Database.HarborJobs.EnumerateAsync(dock.HarborId, mission.CreatedUtc, DateTime.MaxValue, token).ConfigureAwait(false);
                HarborJobRecord? job = jobs.Where(item => item.MissionId == mission.Id && item.CaptainId == captain.Id
                    && item.Kind == Armada.Core.Harbor.HarborJobKindEnum.Mission).OrderByDescending(item => item.LaunchedUtc).FirstOrDefault();
                if (job == null || (job.StopRequested && job.EndedUtc.HasValue) || job.Runtime != captain.Runtime.ToString()) continue;
                // The old callback may have claimed the exit (clearing ProcessId) before shutdown interrupted
                // completion. Re-arm that claim only for a recorded exit on this still-active assignment.
                if (!mission.ProcessId.HasValue)
                {
                    if (!job.EndedUtc.HasValue) continue;
                    MissionStatusEnum observed = mission.Status;
                    mission.ProcessId = captain.ProcessId;
                    if (!await _Database.Missions.TryUpdateIfStatusAsync(mission, new[] { observed }, token).ConfigureAwait(false)) continue;
                }

                RemoteAgentRuntime runtime = new RemoteAgentRuntime(_HarborConnections, dock.HarborId, captain.Runtime)
                {
                    MissionId = mission.Id,
                    JobKind = Armada.Core.Harbor.HarborJobKindEnum.Mission,
                    StructuredProgress = true
                };
                Liveness.ObserveMissionRuntime(runtime, captain, mission, out _, out _);
                string finalMessage = Path.Combine(_Settings.LogDirectory, "final-messages", mission.Id + ".txt");
                _MissionFinalMessageFiles[mission.Id] = finalMessage;
                int restoredProcess = runtime.Reattach(job.JobId, captain.ProcessId.Value, Path.Combine(_Settings.LogDirectory, "missions", mission.Id + ".log"), finalMessage, alreadyExited: job.EndedUtc.HasValue, stopRequested: job.StopRequested);
                if (restoredProcess != captain.ProcessId.Value)
                {
                    captain.ProcessId = restoredProcess;
                    mission.ProcessId = restoredProcess;
                    await _Database.Captains.TrySetProcessAsync(captain.Id, mission.Id, restoredProcess, token).ConfigureAwait(false);
                    await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
                    await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                }
                lock (_ProcessToCaptain)
                {
                    _ProcessToCaptain[restoredProcess] = captain.Id;
                    _ProcessToMission[restoredProcess] = mission.Id;
                }
                Liveness.StartProcessLivenessHeartbeat(captain.ProcessId.Value, captain.Id, mission.Id);
                restored++;
                // An exit may have been durably recorded immediately before the old Admiral stopped, but its
                // asynchronous mission completion was not committed. Replay it through the normal claimed-exit path.
                if (job.EndedUtc.HasValue)
                    _ = ReplayRecordedExitAsync(runtime, dock.HarborId!, mission.Id, job.ExitCode ?? -1);
            }
            return restored;
        }

        /// <summary>
        /// How long the replay of a Harbor job's recorded exit waits for that Harbor to reconnect after an Admiral restart.
        /// </summary>
        public TimeSpan RecordedExitReplayWait { get; set; } = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Replay a Harbor job's exit that was recorded before the Admiral stopped, once its Harbor is connected again.
        /// Completion checks the stage on the Harbor, commits there and hands off; run before the Harbor is back, it
        /// would find nothing to talk to and treat the work as unverified. Without the Harbor after the wait, the
        /// completion runs anyway so the mission is not left in limbo.
        /// </summary>
        private async Task ReplayRecordedExitAsync(RemoteAgentRuntime runtime, string harborId, string missionId, int exitCode)
        {
            try
            {
                DateTime deadline = DateTime.UtcNow + RecordedExitReplayWait;
                while (_HarborConnections != null && !_HarborConnections.IsConnected(harborId) && DateTime.UtcNow < deadline)
                    await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
                _Logging.Info(_Header + "replaying the recorded exit of mission " + missionId + " on Harbor " + harborId);
                runtime.OnExited(exitCode);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not replay the recorded exit of mission " + missionId + ": " + ex.ToString());
            }
        }

        /// <summary>
        /// Launch an agent process for the given captain, mission, and dock.
        /// </summary>
        public async Task<int> HandleLaunchAgentAsync(Captain captain, Mission mission, Dock dock)
        {
            Captain currentEligibility = await _Database.Captains.ReadAsync(captain.Id).ConfigureAwait(false) ?? captain;
            CaptainEligibility.RequireActive(currentEligibility);
            _Logging.Info(_Header + "launching " + captain.Runtime + " agent for captain " + captain.Id);
            if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
            {
                CaptainModelValidationFailure? configuration = await Models.ValidateApiEndpointCaptainAsync(captain, forMission: true).ConfigureAwait(false);
                if (configuration != null) throw new MissionLaunchConfigurationException(configuration.Message);
            }
            LaunchExecutorResolution resolution = await Placement.ResolveLaunchExecutorAsync(captain, mission, dock).ConfigureAwait(false);
            Armada.Runtimes.Interfaces.IAgentRuntime runtime = resolution.Executor.CreateRuntime(captain.Runtime);
            string launchKey = captain.Id + ":" + mission.Id;
            _PendingLaunches[launchKey] = new PendingLaunchInfo
            {
                CaptainId = captain.Id,
                MissionId = mission.Id
            };
            runtime.OnProcessStarted += processId => HandleProcessStarted(processId, launchKey);

            Liveness.ObserveMissionRuntime(runtime, captain, mission, out ChatTurnTelemetryRecorder telemetry,
                out LatestValueThrottle<RuntimeActivity> activityBroadcast);

            Vessel? vessel = null;
            if (!String.IsNullOrEmpty(mission.VesselId))
            {
                vessel = await _Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);
            }
            Vessel launchVessel = vessel ?? new Vessel
            {
                Name = "Unknown Vessel",
                DefaultBranch = dock.BranchName ?? mission.BranchName ?? "main"
            };
            string prompt = await MissionPromptBuilder.BuildLaunchPromptAsync(
                mission,
                launchVessel,
                captain,
                dock,
                _PromptTemplateService).ConfigureAwait(false);

            // Commit message guidance always applies; the Armada trailers are added only when commit metadata is on.
            Dictionary<string, string> templateContext = _TemplateService.BuildContext(mission, captain, null, null, dock);
            string commitInstructions = await _TemplateService.RenderCommitInstructionsAsync(_Settings.MessageTemplates, templateContext).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(commitInstructions))
                prompt += "\n\n" + commitInstructions;
            prompt = MissionPromptBuilder.AppendContractReminder(prompt, mission.Persona, (await ReadLaunchProfileAsync(captain).ConfigureAwait(false))?.Rendering);

            string missionLogDir = Path.Combine(_Settings.LogDirectory, "missions");
            string logFilePath = Path.Combine(missionLogDir, mission.Id + ".log");
            string finalMessageDir = Path.Combine(_Settings.LogDirectory, "final-messages");
            Directory.CreateDirectory(finalMessageDir);
            string finalMessageFilePath = Path.Combine(finalMessageDir, mission.Id + ".txt");
            try
            {
                if (File.Exists(finalMessageFilePath))
                    File.Delete(finalMessageFilePath);
            }
            catch { }
            _MissionFinalMessageFiles[mission.Id] = finalMessageFilePath;
            string captainLogDir = Path.Combine(_Settings.LogDirectory, "captains");
            Directory.CreateDirectory(captainLogDir);
            string captainLogPointer = Path.Combine(captainLogDir, captain.Id + ".current");
            File.WriteAllText(captainLogPointer, logFilePath);

            int processId;
            RuntimeLogin? launchLogin = null;
            try
            {
                // O-20 / O-04: a mission-scoped MCP token binds the captain's Armada MCP connection to the mission's
                // owner, so the captain no longer relies on the unauthenticated loopback identity.
                string? missionToken = MintMissionToken(captain, mission);
                // CLI tool permissions: vessel auto-approve override, then the captain's policy (or legacy autoApprove),
                // then Permissions.MissionDefaultPolicy. Bypass maps to the runtime's bypass flag; ApproveInArmada routes
                // Claude Code's and Mux's permission prompts to Armada (it needs the mission token; a Harbor launch falls back
                // unless that Harbor advertises the prompt capability for the runtime).
                RemoteAgentRuntime? remoteLaunch = runtime as RemoteAgentRuntime;
                bool harborCanPrompt = remoteLaunch != null && _HarborConnections != null && _HarborConnections.CanPrompt(remoteLaunch.HarborId, captain.Runtime);
                Voyage? approvalVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId).ConfigureAwait(false);
                CliPermissionResolution permission = CliPermissionPolicyResolver.ResolveForMission(_Settings, captain, vessel, missionToken != null, remoteLaunch != null, harborCanPrompt, approvalVoyage?.ApprovalOptions);
                Captain launchCaptain = CaptainRuntimeOptions.WithEffectiveAutoApprove(captain, permission.Effective == CliPermissionPolicyEnum.Bypass);
                CliPermissionService? permissions = _CliPermissions;
                Func<string, string, CancellationToken, Task<CliPermissionPromptOutcome>>? inProcessPrompt = null;
                if (permissions != null)
                {
                    CliPermissionPromptContext promptContext = new CliPermissionPromptContext
                    {
                        TenantId = mission.TenantId,
                        UserId = mission.UserId,
                        CaptainId = captain.Id,
                        Runtime = captain.Runtime,
                        MissionId = mission.Id,
                        VoyageId = mission.VoyageId,
                        VesselId = mission.VesselId,
                        WorkingDirectory = dock.WorktreePath
                    };
                    inProcessPrompt = (tool, input, cancel) => permissions.PromptAsync(promptContext, tool, input, cancel);
                }

                CliPermissionLaunch.Apply(runtime, permission.Effective, approvalVoyage?.ApprovalOptions?.TimeoutSeconds ?? _Settings.Permissions.PromptTimeoutSeconds, inProcessPrompt);

                WriteMissionLogNote(logFilePath, permission.Note);
                _Logging.Info(_Header + "mission " + mission.Id + " " + permission.Note);
                bool isolateLaunch = _Settings.IsolateCaptainLaunch;
                Dictionary<string, string>? environment = null;
                if (missionToken != null)
                {
                    environment = new Dictionary<string, string>
                    {
                        ["ARMADA_MCP_URL"] = Armada.Core.Services.ArmadaMcpConfigBuilder.GetMcpUrl(_Settings.McpPort, Armada.Core.Services.ArmadaMcpConfigBuilder.ClientHostFor(_Settings.Rest.Hostname)),
                        [Armada.Core.Services.CaptainThreadMcpPlanner.TokenEnvironmentVariable] = missionToken
                    };
                }

                if (runtime is BaseAgentRuntime hostedRuntime)
                {
                    // Stream the captain's structured output (Claude Code, Codex) so its activity is visible while it runs;
                    // the runtime decodes it into the readable output text mode prints, so the final message is unchanged.
                    hostedRuntime.StructuredProgress = true;

                    // Isolated launches write an Armada MCP URL; it must use the host the MCP listener is bound with.
                    hostedRuntime.McpHost = Armada.Core.Services.ArmadaMcpConfigBuilder.ClientHostFor(_Settings.Rest.Hostname);
                    if (missionToken != null)
                    {
                        // With IsolateCaptainLaunch the existing isolation plan carries the token; otherwise the token is
                        // bound per invocation (never by writing client files into the repository worktree).
                        hostedRuntime.McpSessionToken = missionToken;
                        hostedRuntime.McpTokenWithFullIsolation = _Settings.IsolateCaptainLaunch;
                        hostedRuntime.McpAllowWorkingDirectoryFiles = false;
                        isolateLaunch = true;
                    }
                }
                else if (runtime is RemoteAgentRuntime remoteRuntime)
                {
                    // Tell the Harbor what it runs, for its job list and logs.
                    remoteRuntime.JobKind = Armada.Core.Harbor.HarborJobKindEnum.Mission;
                    remoteRuntime.MissionId = mission.Id;
                    remoteRuntime.StructuredProgress = true;
                    remoteRuntime.Display = await BuildMissionDisplayAsync(mission, captain, vessel, dock).ConfigureAwait(false);
                    if (missionToken != null)
                    {
                        // The Harbor binds the token against the MCP URL it was given in the handshake.
                        remoteRuntime.McpSessionToken = missionToken;
                        environment = null;
                    }

                    // CliPermissionLaunch.Apply already carries every resolved policy, including Bypass and Refuse,
                    // so the Harbor's API runtime enforces the policy reported in this mission's log.
                }

                if (captain.Runtime == AgentRuntimeEnum.Codex && !String.IsNullOrEmpty(mission.VesselId)
                    && mission.VesselId == Environment.GetEnvironmentVariable("ARMADA_CODEX_OUTPUT_VESSEL"))
                {
                    string? budget = Environment.GetEnvironmentVariable(CodexRuntime.OutputBudgetVariable);
                    if (CodexRuntime.ToolOutputOverride(budget) != null)
                    {
                        environment ??= new Dictionary<string, string>();
                        environment[CodexRuntime.OutputBudgetVariable] = budget!;
                    }
                }

                // Tell the runtime explicitly whether this persona must end with the completion line (the API endpoint
                // runtime reads it; a Harbor receives it in the launch environment).
                if (Armada.Core.Services.CompletionLine.IsRequiredFor(mission.Persona))
                {
                    environment ??= new Dictionary<string, string>();
                    environment[Armada.Core.Services.CompletionLine.RequiredEnvironmentVariable] = "1";
                }

                // Name the Armada MCP tools this persona is shown up front (the API endpoint runtime defers the rest of the
                // catalog behind discovery). Exposure only: the mission token still decides what may be called. CLI
                // runtimes load MCP schemas on their own and are not given a scope.
                if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                {
                    environment ??= new Dictionary<string, string>();
                    environment[Armada.Core.Services.PersonaToolScope.EnvironmentVariable] =
                        Armada.Core.Services.PersonaToolScope.Format(Armada.Core.Services.PersonaToolScope.ForPersona(mission.Persona));

                    // R17-4.3: the runtime honors the resolved first-response timeout (stage, persona, captain, endpoint,
                    // server) rather than reading only the endpoint. Nothing set anywhere adds nothing, as in 1.6.0.
                    Armada.Core.Models.StageTimeSettings stageTime = await new Armada.Core.Services.StageTimeLookup(_Database, _Settings, _Logging)
                        .ResolveAsync(mission, captain).ConfigureAwait(false);
                    if (stageTime.FirstResponseTimeoutMs.HasValue)
                    {
                        environment[Armada.Core.Services.StageTimeLookup.FirstResponseTimeoutEnvironmentVariable] =
                            stageTime.FirstResponseTimeoutMs.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        _Logging.Debug(_Header + "mission " + mission.Id + " stage time: " + stageTime);
                    }
                }

                // RS-6.3: name the submit tool this stage calls, so the API endpoint runtime offers it natively (CLI runtimes see
                // the MCP submit tools directly).
                string? submitTool = Armada.Core.Services.StageSubmissionTools.ToolForPersona(mission.Persona);
                if (submitTool != null && captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                {
                    environment ??= new Dictionary<string, string>();
                    environment[Armada.Core.Services.StageSubmissionTools.ToolEnvironmentVariable] = submitTool;
                    environment[Armada.Core.Services.StageSubmissionTools.PersonaEnvironmentVariable] = String.IsNullOrWhiteSpace(mission.Persona)
                        ? Armada.Core.PersonaCatalog.Worker
                        : Armada.Core.PersonaCatalog.NormalizeName(mission.Persona);
                }

                launchLogin = await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _RuntimeFactory.LoginResolver, CancellationToken.None).ConfigureAwait(false);
                processId = await runtime.StartAsync(
                    dock.WorktreePath ?? throw new InvalidOperationException("Dock worktree path is null"),
                    prompt,
                    environment,
                    logFilePath: logFilePath,
                    finalMessageFilePath: finalMessageFilePath,
                    model: captain.Model,
                    captain: launchCaptain,
                    isolateLaunch: isolateLaunch,
                    mcpPort: _Settings.McpPort).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (runtime is RemoteAgentRuntime failedRemote)
                {
                    _RemoteMissionRuntimes.TryRemove(new KeyValuePair<string, RemoteAgentRuntime>(mission.Id, failedRemote));
                    failedRemote.Detach();
                }
                _PendingLaunches.TryRemove(launchKey, out _);
                _MissionFinalMessageFiles.TryRemove(mission.Id, out _);
                _MissionTelemetry.TryRemove(new KeyValuePair<string, ChatTurnTelemetryRecorder>(mission.Id, telemetry));
                EndMissionActivity(mission.Id, activityBroadcast);

                // The launch fell back to the Admiral host only because the Harbor does not have the dock, and the
                // Admiral host cannot run the runtime either: the mission cannot run anywhere until a setting changes.
                if (ex is AgentRuntimeNotInstalledException notInstalled && resolution.DockMissingReason != null && resolution.DockMissingHarborId != null)
                {
                    string message = resolution.DockMissingReason
                        + " The launch fell back to the Admiral host, where the " + notInstalled.Runtime + " CLI ('" + notInstalled.Executable + "') is not installed."
                        + " Install that CLI on the Admiral host, or run the Admiral on the Harbor's machine.";
                    _Logging.Warn(_Header + message);
                    throw new HarborDockNotFoundException(resolution.DockMissingHarborId, dock.WorktreePath ?? String.Empty, message, notInstalled);
                }

                throw;
            }

            // Record the exact start time of a local agent process, so a local stop and liveness checks can tell it from a
            // later process that reuses its id. A Harbor or in-process launch clears any earlier local record.
            await RecordProcessLaunchAsync(runtime, mission.Id, processId).ConfigureAwait(false);

            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain[processId] = captain.Id;
                _ProcessToMission[processId] = mission.Id;
            }
            _PendingLaunches.TryRemove(launchKey, out _);

            _Logging.Info(_Header + "agent process " + processId + " started for captain " + captain.Id + " (log: " + logFilePath + ")");
            Liveness.StartProcessLivenessHeartbeat(processId, captain.Id, mission.Id);

            // ML-2.8: a bound captain's launch record names the login, its account (per IdentityDisplay) and the harness
            // version the launch observed, so the account a mission ran under is provable afterwards.
            CaptainLaunchedPayload? launchPayload = LaunchPayload(launchLogin, runtime);
            Func<string, string, string?, string?, string?, string?, string?, string?, object?, Task>? payloadEmitter = EmitPayloadEventAsync;
            if (launchPayload != null && payloadEmitter != null)
            {
                await payloadEmitter("captain.launched", "Agent process started for captain " + captain.Name + " as runtime login " + LaunchLoginLabel(launchPayload),
                    "captain", captain.Id,
                    captain.Id, mission.Id, mission.VesselId, mission.VoyageId, launchPayload).ConfigureAwait(false);
            }
            else
            {
                await _EmitEventAsync("captain.launched", "Agent process started for captain " + captain.Name,
                    "captain", captain.Id,
                    captain.Id, mission.Id, mission.VesselId, mission.VoyageId).ConfigureAwait(false);
            }

            if (_WebSocketHub != null)
            {
                _WebSocketHub.BroadcastCaptainChange(captain);
                _WebSocketHub.BroadcastMissionChange(mission, mission.Status.ToString());
            }

            return processId;
        }

        /// <summary>
        /// Handle an activity a mission's captain reported (a tool call, text, or reasoning from its structured output):
        /// record it as the mission's current activity, count it as output for stall detection, and broadcast it.
        /// </summary>
        /// <param name="processId">Process ID.</param>
        /// <param name="activity">The activity.</param>
        public void HandleAgentActivity(int processId, RuntimeActivity activity)
        {
            if (activity == null) return;
            string? missionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToMission.TryGetValue(processId, out missionId);
            }

            if (String.IsNullOrEmpty(missionId)) return;
            MissionActivity.Update(missionId, activity);

            // A captain that streams its work is producing output even before it prints anything readable.
            HandleAgentHeartbeat(processId, activity.Summary);

            if (_ActivityBroadcasts.TryGetValue(missionId, out LatestValueThrottle<RuntimeActivity>? broadcast))
                broadcast.Submit(activity);
        }

        /// <summary>
        /// Start tracking a mission's activity for a launch: forget any left from an earlier run and set up its broadcast.
        /// </summary>
        internal LatestValueThrottle<RuntimeActivity> BeginMissionActivity(Mission mission)
        {
            if (_ActivityBroadcasts.TryRemove(mission.Id, out LatestValueThrottle<RuntimeActivity>? earlier)) earlier.Dispose();
            MissionActivity.Clear(mission.Id);
            string missionId = mission.Id;
            string? tenantId = mission.TenantId;
            string? userId = mission.UserId;
            string? voyageId = mission.VoyageId;
            LatestValueThrottle<RuntimeActivity> broadcast = new LatestValueThrottle<RuntimeActivity>(_ActivityBroadcastInterval, _Time,
                activity => _WebSocketHub?.BroadcastMissionActivity(tenantId, missionId, voyageId, activity, userId));
            _ActivityBroadcasts[missionId] = broadcast;
            return broadcast;
        }

        /// <summary>
        /// Stop tracking a mission's activity: the captain of this launch stopped. A later launch of the same mission
        /// (a relaunch) keeps its own tracking.
        /// </summary>
        internal void EndMissionActivity(string missionId, LatestValueThrottle<RuntimeActivity> broadcast)
        {
            broadcast.Dispose();
            if (_ActivityBroadcasts.TryRemove(new KeyValuePair<string, LatestValueThrottle<RuntimeActivity>>(missionId, broadcast)))
                MissionActivity.Clear(missionId);
        }

        /// <summary>
        /// The display fields a Harbor shows for a mission launch: the mission, vessel, voyage and position, captain, stage,
        /// and branch. A lookup that fails leaves its fields out; it never stops the launch.
        /// </summary>
        private async Task<Armada.Core.Harbor.HarborLaunchDisplay> BuildMissionDisplayAsync(Mission mission, Captain captain, Vessel? vessel, Dock dock)
        {
            Voyage? voyage = null;
            List<MissionSummary>? voyageMissions = null;
            if (!String.IsNullOrEmpty(mission.VoyageId))
            {
                try
                {
                    voyage = await _Database.Voyages.ReadAsync(mission.VoyageId!).ConfigureAwait(false);
                    voyageMissions = await _Database.Missions.EnumerateSummariesByVoyageAsync(mission.VoyageId!).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Debug(_Header + "could not read voyage " + mission.VoyageId + " for the launch display of mission " + mission.Id + ": " + ex.Message);
                }
            }

            return HarborLaunchDisplayBuilder.ForMission(mission, captain, vessel, voyage, voyageMissions, dock.BranchName);
        }

        /// <summary>
        /// Append an Armada note (for example the CLI tool permission policy and where to change it) to a mission log
        /// before the captain starts, so a refused tool in the log has its explanation above it.
        /// </summary>
        private void WriteMissionLogNote(string logFilePath, string note)
        {
            if (String.IsNullOrEmpty(logFilePath) || String.IsNullOrEmpty(note)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
                File.AppendAllText(logFilePath, "[" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + "] " + CliPermissionPolicyResolver.MissionLogNoteLabel + note + Environment.NewLine);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not write the mission log note: " + ex.Message);
            }
        }

        /// <summary>
        /// Register PID-to-captain/mission mapping as soon as a launched process exposes a PID.
        /// </summary>
        private void HandleProcessStarted(int processId, string launchKey)
        {
            if (!_PendingLaunches.TryGetValue(launchKey, out PendingLaunchInfo? launch) || launch == null)
                return;

            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain[processId] = launch.CaptainId;
                _ProcessToMission[processId] = launch.MissionId;
            }
        }

        /// <summary>
        /// Handle heartbeat from an agent process output line.
        /// </summary>
        public void HandleAgentHeartbeat(int processId, string line)
        {
            string? captainId = null;
            string? missionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain.TryGetValue(processId, out captainId);
                _ProcessToMission.TryGetValue(processId, out missionId);
            }
            if (String.IsNullOrEmpty(captainId)) return;

            bool persistMissionHeartbeat = !String.IsNullOrEmpty(missionId) && Liveness.ShouldPersistMissionHeartbeat(missionId);

            // The captain heartbeat is throttled like the mission's: a chatty model prints many lines a second, and a
            // database write per line contends for the write lock under many concurrent captains.
            bool persistCaptainHeartbeat = Liveness.ShouldPersistHeartbeat(_CaptainHeartbeatWrites, captainId);
            if (!persistCaptainHeartbeat && !persistMissionHeartbeat) return;

            string capturedCaptainId = captainId;
            _ = Task.Run(async () =>
            {
                if (persistCaptainHeartbeat)
                {
                    try { await _Database.Captains.UpdateHeartbeatAsync(captainId).ConfigureAwait(false); }
                    catch { _CaptainHeartbeatWrites.TryRemove(captainId, out _); }
                }

                if (!persistMissionHeartbeat || String.IsNullOrEmpty(missionId)) return;

                try
                {
                    await _Database.Missions.UpdateHeartbeatAsync(missionId).ConfigureAwait(false);
                }
                catch
                {
                    _MissionHeartbeatWrites.TryRemove(missionId, out _);
                }
            });
        }

        /// <summary>
        /// Handle output from an agent process, parsing progress signals.
        /// </summary>
        public void HandleAgentOutput(int processId, string line)
        {
            // Accumulate stdout for pipeline handoff
            string? outputMissionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToMission.TryGetValue(processId, out outputMissionId);
            }
            if (!String.IsNullOrEmpty(outputMissionId))
            {
                BoundedTextBuffer sb = _MissionOutput.GetOrAdd(outputMissionId, _ => new BoundedTextBuffer(_MaxMissionOutputChars));
                lock (sb) sb.AppendLine(line);
            }

            ProgressParser.ProgressSignal? signal = ProgressParser.TryParse(line);
            if (signal == null) return;

            string? captainId = null;
            string? missionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain.TryGetValue(processId, out captainId);
                _ProcessToMission.TryGetValue(processId, out missionId);
            }

            if (String.IsNullOrEmpty(captainId)) return;

            // A papercut is a report about the work, not a report of progress. It takes its own path so
            // it never transitions a mission and never lands in the progress signal stream.
            if (String.Equals(signal.Type, PapercutParser.SignalType, StringComparison.OrdinalIgnoreCase))
            {
                Liveness.HandlePapercutSignal(captainId, missionId, signal.Value);
                return;
            }

            _Logging.Debug(_Header + "progress signal from captain " + captainId + ": [" + signal.Type + "] " + signal.Value);

            string capturedCaptainId = captainId;
            string? capturedMissionId = missionId;
            _ = Task.Run(async () =>
            {
                try
                {
                    string? targetMissionId = capturedMissionId;
                    if (String.IsNullOrEmpty(targetMissionId))
                    {
                        Captain? captain = await _Database.Captains.ReadAsync(capturedCaptainId).ConfigureAwait(false);
                        targetMissionId = captain?.ActiveMissionIds.Count == 1 ? captain.ActiveMissionIds[0] : null;
                    }

                    if (String.IsNullOrEmpty(targetMissionId)) return;

                    // Status lines are recorded here as informational progress only. A mission status change is
                    // applied by HandleAgentStdout, from the agent's own stdout, and only for the agent-reportable
                    // InProgress/Testing phase toggle (MissionStateMachine.IsAgentReportableTransition).
                    Signal dbSignal = new Signal(SignalTypeEnum.Progress, "[" + signal.Type + "] " + signal.Value);
                    dbSignal.FromCaptainId = capturedCaptainId;
                    await _Database.Signals.CreateAsync(dbSignal).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error processing progress signal: " + ex.ToString());
                }
            });
        }

        /// <summary>
        /// Handle one stdout line from an agent process: apply an <c>[ARMADA:STATUS]</c> protocol line as a mission
        /// status change. Only stdout counts, because agent CLIs print tool and command output (for example a file the
        /// agent printed with cat) on stderr in text mode, and only the informational InProgress/Testing phase toggle
        /// is honored (see <see cref="MissionStateMachine.IsAgentReportableTransition"/>). Review, completion, failure,
        /// and cancellation are never taken from output; Armada decides them from the process exit and the completion
        /// pipeline. The combined-output handler records the line as an informational progress signal.
        /// </summary>
        /// <param name="processId">Process ID.</param>
        /// <param name="line">One stdout record.</param>
        public void HandleAgentStdout(int processId, string line)
        {
            ProgressParser.ProgressSignal? signal = ProgressParser.TryParse(line);
            if (signal == null || signal.Type != "status" || !signal.MissionStatus.HasValue) return;

            string? captainId = null;
            string? missionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain.TryGetValue(processId, out captainId);
                _ProcessToMission.TryGetValue(processId, out missionId);
            }

            if (String.IsNullOrEmpty(captainId) || String.IsNullOrEmpty(missionId)) return;

            MissionStatusEnum requested = signal.MissionStatus.Value;
            string capturedMissionId = missionId;
            _ = Task.Run(async () =>
            {
                try
                {
                    await ApplyAgentReportedStatusAsync(capturedMissionId, requested).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error applying agent status signal: " + ex.ToString());
                }
            });
        }

        /// <summary>
        /// Apply an agent-reported mission status when it is an agent-reportable transition from the mission's
        /// current status. Returns whether the status changed.
        /// </summary>
        /// <param name="missionId">Mission ID.</param>
        /// <param name="requested">Status named by the agent.</param>
        /// <returns>True when the mission status changed.</returns>
        public async Task<bool> ApplyAgentReportedStatusAsync(string missionId, MissionStatusEnum requested)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));

            Mission? mission = await _Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
            if (mission == null) return false;

            // Testing is a progress hint, not a separate execution state. Persisting it would remove a live
            // process from Assigned/InProgress capacity accounting and lose its exit/restore ownership.
            if (requested == MissionStatusEnum.Testing)
            {
                _Logging.Debug(_Header + "mission " + mission.Id + " reports testing progress; execution remains " + mission.Status);
                return false;
            }
            if (!MissionStateMachine.IsAgentReportableTransition(mission.Status, requested))
            {
                _Logging.Debug(_Header + "ignoring agent status " + requested + " for mission " + mission.Id + " in " + mission.Status);
                return false;
            }

            if (!await Transitions.TryTransitionAsync(mission, new[] { mission.Status }, requested, null, CancellationToken.None).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + "mission " + mission.Id + " transitioned to " + requested + " via agent signal");
            return true;
        }

        /// <summary>
        /// Record a structured provider error reported by a running agent process. The last error wins; it is
        /// combined with the exit code when the process exits.
        /// </summary>
        /// <param name="processId">Process ID.</param>
        /// <param name="error">Structured provider error.</param>
        public void HandleAgentProviderError(int processId, RuntimeProviderError error)
        {
            if (error == null) return;
            _ProcessProviderErrors.AddOrUpdate(processId, error, (_, current) => RuntimeFailureClassifier.KeepMoreSignificant(current, error));
            _Logging.Debug(_Header + "process " + processId + " reported " + error.ToString());
        }

        /// <summary>
        /// Handle agent process exit event.
        /// </summary>
        public void HandleAgentProcessExited(int processId, int? exitCode)
        {
            if (_StoppingProcesses.ContainsKey(processId)) return;
            Liveness.StopProcessLivenessHeartbeat(processId);

            string? captainId = null;
            string? missionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain.TryGetValue(processId, out captainId);
                _ProcessToMission.TryGetValue(processId, out missionId);
            }

            // The process exit event can fire before HandleLaunchAgentAsync finishes registering the PID-to-captain/mission
            // mapping (race between process.Start() returning and the mapping being written). Wait for it briefly off this
            // thread (an exit event must never block a thread-pool thread), then continue the same way.
            if (String.IsNullOrEmpty(captainId) || String.IsNullOrEmpty(missionId))
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        string? lateCaptainId = null;
                        string? lateMissionId = null;
                        for (int attempt = 0; attempt < 20; attempt++)
                        {
                            await Task.Delay(100).ConfigureAwait(false);
                            lock (_ProcessToCaptain)
                            {
                                _ProcessToCaptain.TryGetValue(processId, out lateCaptainId);
                                _ProcessToMission.TryGetValue(processId, out lateMissionId);
                            }
                            if (!String.IsNullOrEmpty(lateCaptainId) && !String.IsNullOrEmpty(lateMissionId))
                            {
                                _Logging.Debug(_Header + "process " + processId + " exit handler resolved mapping after " + (attempt + 1) + " retries");
                                CompleteProcessExit(processId, exitCode, lateCaptainId!, lateMissionId!);
                                return;
                            }
                        }

                        _Logging.Warn(_Header + "process " + processId + " exited (code " + (exitCode?.ToString() ?? "unknown") + ") but no captain/mission mapping found after retries -- exit may be lost");
                        _ProcessProviderErrors.TryRemove(processId, out _);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error resolving the exit of process " + processId + ": " + ex.ToString());
                    }
                });
                return;
            }

            CompleteProcessExit(processId, exitCode, captainId!, missionId!);
        }

        /// <summary>
        /// Async handler for agent process exit, delegating to the admiral service.
        /// </summary>
        public async Task HandleAgentProcessExitedAsync(int processId, int? exitCode, string captainId, string missionId)
        {
            _ProcessProviderErrors.TryRemove(processId, out RuntimeProviderError? providerError);
            RuntimeExitInfo exitInfo = RuntimeFailureClassifier.Decide(exitCode, providerError);

            // The completion flow takes this launch's telemetry; whatever it left (a failed or interrupted exit) is
            // dropped afterwards, unless the mission was relaunched meanwhile and the entry is the new launch's.
            _MissionTelemetry.TryGetValue(missionId, out ChatTurnTelemetryRecorder? launchTelemetry);
            try
            {
                await _Admiral.HandleProcessExitAsync(processId, exitInfo, captainId, missionId).ConfigureAwait(false);
            }
            finally
            {
                if (launchTelemetry != null)
                    _MissionTelemetry.TryRemove(new KeyValuePair<string, ChatTurnTelemetryRecorder>(missionId, launchTelemetry));
            }
        }

        /// <summary>
        /// Stop the agent process for the given captain.
        /// </summary>
        public async Task HandleStopAgentAsync(Captain captain)
        {
            if (!captain.ProcessId.HasValue) return;
            _Logging.Info(_Header + "stopping agent process " + captain.ProcessId.Value + " for captain " + captain.Id);
            int processId = captain.ProcessId.Value;
            _StoppingProcesses[processId] = 0;
            try
            {
                if (captain.Assignment?.Id != null && _RemoteMissionRuntimes.TryGetValue(captain.Assignment!.Id!, out RemoteAgentRuntime? remote))
                    await remote.StopAndConfirmAsync().ConfigureAwait(false);
                else if (_HarborConnections != null && _HarborConnections.IsProcessTracked(processId))
                    await _HarborConnections.StopProcessAndConfirmAsync(processId).ConfigureAwait(false);
                else
                {
                    // A missing transient process map does not turn a Harbor PID into a local PID.
                    Mission? assignment = captain.Assignment?.Id == null ? null
                        : await _Database.Missions.ReadAsync(captain.Assignment!.Id!).ConfigureAwait(false);
                    Dock? ownedDock = assignment?.DockId == null ? null
                        : await _Database.Docks.ReadAsync(assignment.DockId).ConfigureAwait(false);
                    if (!String.IsNullOrWhiteSpace(ownedDock?.HarborId))
                    {
                        List<HarborJobRecord> records = await _Database.HarborJobs.EnumerateAsync(ownedDock.HarborId!, assignment!.CreatedUtc, DateTime.MaxValue).ConfigureAwait(false);
                        HarborJobRecord? last = records.Where(job => job.MissionId == assignment.Id && job.CaptainId == captain.Id)
                            .OrderByDescending(job => job.LaunchedUtc).FirstOrDefault();
                        if (last == null || !last.EndedUtc.HasValue)
                            throw new InvalidOperationException("Harbor mission is not tracked; restore its owning Harbor job before requesting a stop. Local PID fallback is prohibited.");
                        // An already-confirmed remote exit makes a repeated stop a no-op.
                    }
                    else
                    {
                        IHostProcessExecutor stopExecutor = Placement.ResolveStopExecutor(processId);
                        Armada.Runtimes.Interfaces.IAgentRuntime runtime = stopExecutor.CreateRuntime(captain.Runtime);
                        if (runtime is BaseAgentRuntime && Liveness.IsReusedLocalProcess(processId, assignment))
                        {
                            // The id now belongs to a later process: the agent already exited. Never signal or kill it.
                            _Logging.Warn(_Header + "process " + processId + " for captain " + captain.Id + " is not the launched agent (its start time does not match the launch); leaving it running");
                        }
                        else
                        {
                            await runtime.StopAsync(processId).ConfigureAwait(false);
                        }

                        _LocalLaunchStarts.TryRemove(processId, out _);
                    }
                }
                lock (_ProcessToCaptain)
                {
                    _ProcessToCaptain.Remove(processId);
                    _ProcessToMission.Remove(processId);
                }
                Liveness.StopProcessLivenessHeartbeat(processId);
            }
            finally { _StoppingProcesses.TryRemove(processId, out _); }

        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// How the captain.launched message names the login: its name with the id in parentheses, or the id alone.
        /// </summary>
        /// <param name="payload">Launch payload.</param>
        /// <returns>Label.</returns>
        internal static string LaunchLoginLabel(CaptainLaunchedPayload payload)
        {
            if (String.IsNullOrWhiteSpace(payload.LoginName)) return payload.LoginId ?? String.Empty;
            return payload.LoginName.Trim() + (String.IsNullOrEmpty(payload.LoginId) ? String.Empty : " (" + payload.LoginId + ")");
        }

        private CaptainLaunchedPayload? LaunchPayload(RuntimeLogin? login, Armada.Runtimes.Interfaces.IAgentRuntime runtime)
        {
            return BuildLaunchPayload(login, runtime, _Settings.RuntimeLogins.IdentityDisplay);
        }

        internal static CaptainLaunchedPayload? BuildLaunchPayload(RuntimeLogin? login, Armada.Runtimes.Interfaces.IAgentRuntime runtime, RuntimeLoginIdentityDisplayEnum display)
        {
            if (login == null) return null;
            Armada.Runtimes.Interfaces.IRuntimeLoginAware? aware = runtime as Armada.Runtimes.Interfaces.IRuntimeLoginAware;
            return new CaptainLaunchedPayload
            {
                LoginId = login.Id,
                LoginName = login.Name,
                LoginMode = login.Mode,
                AccountEmail = RuntimeLoginIdentity.Display(login.AccountEmail, display),
                HarnessVersion = aware?.LaunchedHarnessVersion,
                HarborId = login.HarborId
            };
        }

        private void CompleteProcessExit(int processId, int? exitCode, string captainId, string missionId)
        {
            _LocalLaunchStarts.TryRemove(processId, out _);
            _Logging.Info(_Header + "process " + processId + " exited (code " + (exitCode?.ToString() ?? "unknown") + ") for captain " + captainId + " mission " + missionId);

            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain.Remove(processId);
                _ProcessToMission.Remove(processId);
            }
            _MissionHeartbeatWrites.TryRemove(missionId, out _);

            // Track this PID as handled BEFORE the async work begins.
            // The health check consults this set to avoid racing with the async exit handler
            // (e.g. triggering recovery for a process that exited cleanly but whose completion
            // handler hasn't finished yet).
            _HandledProcessExits[processId] = _Time.GetTimestamp();

            string capturedCaptainId = captainId;
            string capturedMissionId = missionId;
            _ = Task.Run(async () =>
            {
                try
                {
                    await HandleAgentProcessExitedAsync(processId, exitCode, capturedCaptainId, capturedMissionId).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error handling process exit for captain " + capturedCaptainId + " mission " + capturedMissionId + ": " + ex.ToString());
                }
            });
        }

        /// <summary>
        /// Resolve the process executor for a launch. Prefers a connected, eligible Harbor (making Harbor the
        /// default execution path); falls back to local in-process execution when no Harbor is connected, no
        /// Harbor is eligible, or routing fails. A dock pinned to a Harbor relaunches on that Harbor when it is
        /// available; otherwise it falls back to the Admiral host (the worktree is created on the Admiral) with a
        /// warning. When requireHarborForLaunch is on, the launch is refused with
        /// <see cref="HarborLaunchUnavailableException"/> instead of running on the Admiral host.
        /// Docks are provisioned on the Admiral host, so before a launch goes to a Harbor the Harbor is asked whether
        /// the dock's worktree exists there. A Harbor that does not have it never receives the launch: with the policy
        /// off the launch runs on the Admiral host (where the dock is); with it on the launch is refused with
        /// <see cref="HarborDockNotFoundException"/>, which fails the mission, because retrying cannot help.
        /// </summary>
        private async Task<ModelProfile?> ReadLaunchProfileAsync(Captain captain)
        {
            // Best effort: the launch prompt renders without the profile's rendering overrides when it cannot be read.
            if (String.IsNullOrEmpty(captain.ModelProfileId)) return null;
            try
            {
                return await _Database.ModelProfiles.ReadAsync(captain.ModelProfileId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not read model profile " + captain.ModelProfileId + " for the launch prompt: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Resolve the process executor for a stop. When the process id maps to a delegated Harbor job, stop
        /// on that Harbor; otherwise stop the local process.
        /// </summary>
        private async Task RecordProcessLaunchAsync(Armada.Runtimes.Interfaces.IAgentRuntime runtime, string missionId, int processId)
        {
            DateTime? startedUtc = null;
            if (runtime is BaseAgentRuntime && ProcessSupervisor.TryReadStartTimeUtc(processId, out DateTime started)) startedUtc = started;
            if (startedUtc.HasValue) _LocalLaunchStarts[processId] = startedUtc.Value;
            else _LocalLaunchStarts.TryRemove(processId, out _);

            try
            {
                await _Database.Missions.SetProcessLaunchAsync(missionId, startedUtc.HasValue ? processId : null, startedUtc).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // The in-memory record still guards stops by this Admiral; after a restart the launch-time check applies.
                _Logging.Warn(_Header + "could not record the start time of process " + processId + " for mission " + missionId + ": " + ex.Message);
            }
        }

        #endregion
    }
}
