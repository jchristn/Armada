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

        /// <summary>
        /// Hands missions the secrets their employee is granted (AG-8.5), or null when there is no vault.
        /// </summary>
        public MissionSecretDelivery? SecretDelivery { get; set; } = null;

        /// <summary>
        /// Holds Publish stages to their release commands (AG-8.12), or null when there is no release pipeline.
        /// </summary>
        public Armada.Core.Services.Releases.IPublishStageGate? PublishStage { get; set; } = null;

        #region Internal-Members

        /// <summary>Dock placement and launch executors (R17-3.2).</summary>
        internal AgentLaunchPlacement Placement { get; }

        /// <summary>What a launched process is handed, and why (AG-1.18).</summary>
        internal AgentLaunchPlanner LaunchPlanner { get; }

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
        private RunTokenService? _RunTokens = null;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, string> _ProcessRunTokens = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();
        private CliPermissionService? _CliPermissions = null;
        private HarborConnectionManager? _HarborConnections;
        private Func<string, ModelEndpoint?>? _EndpointResolver;
        private MuxHostResolver _MuxHosts;
        private IAdmiralService _Admiral;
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

        private const string _StoppedReason = "the process was stopped";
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
            _WebSocketHub = webSocketHub;
            _EmitEventAsync = emitEventAsync ?? throw new ArgumentNullException(nameof(emitEventAsync));
            Placement = new AgentLaunchPlacement(this);
            LaunchPlanner = new AgentLaunchPlanner(this, templateService, promptTemplateService);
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
        /// Provide the run token service, which mints the token a captain process uses on Armada's MCP endpoint. When null,
        /// captains launch without Armada tools.
        /// </summary>
        /// <param name="tokens">Run token service, or null.</param>
        public void SetRunTokenService(RunTokenService? tokens)
        {
            _RunTokens = tokens;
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
        /// Mint the run token of a captain launch, or null when no token service is configured or the mission has no owner.
        /// The token lives at most as long as a mission may run (plus slack) and stops working as soon as its process exits
        /// or the mission leaves Assigned / InProgress or changes captain.
        /// </summary>
        /// <param name="captain">Captain being launched.</param>
        /// <param name="mission">Mission the captain runs.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Token, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captain or mission is null.</exception>
        public async Task<MintedRunToken?> MintRunTokenAsync(Captain captain, Mission mission, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (_RunTokens == null) return null;
            // A model profile can raise the runtime ceiling up to TimeoutPolicyResolver.MaxScale times the global (RS-8.8).
            int runtimeMinutes = _Settings.MaxMissionRuntimeMinutes > 0 ? (int)Math.Ceiling(_Settings.MaxMissionRuntimeMinutes * TimeoutPolicyResolver.MaxScale) : 7 * 24 * 60;
            MintedRunToken? minted = await _RunTokens.MintForMissionAsync(mission, captain, TimeSpan.FromMinutes(runtimeMinutes + 30), token).ConfigureAwait(false);
            // Known before the process starts: one that ends at once has its exit handled before the launch returns, and a
            // launch that fails from here on ends the token itself.
            if (minted != null && _PendingLaunches.TryGetValue(LaunchKey(captain, mission), out PendingLaunchInfo? pending)) pending.RunTokenId = minted.Token.Id;
            return minted;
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
                HarborJobRecord? job = await ReadMissionJobAsync(mission, captain.Id, dock.HarborId, token).ConfigureAwait(false);
                if (job == null || (job.EndedUtc.HasValue && AgentProcessLiveness.ConfirmsStop(job.StopRequested, job.ExitCode))
                    || (!String.IsNullOrEmpty(job.Runtime) && job.Runtime != captain.Runtime.ToString())) continue;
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
                await LineageTrace.EnsureAsync(_Database, mission.LineageId, token).ConfigureAwait(false);
                StageTrace.Started(mission, captain.Runtime, true);
                Liveness.ObserveMissionRuntime(runtime, captain, mission, out _, out _);
                SecretDelivery?.Observe(runtime, mission.Id);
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
        /// Knows which hosts have the tools of a release, or null to ask none (AG-8.17).
        /// </summary>
        public Armada.Core.Services.Publishing.ToolchainService? Toolchains { get; set; } = null;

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
            using IDisposable logScope = RunLogScope.Push(RunWork.Of(mission));
            LaunchProgress progress = new LaunchProgress();
            try
            {
                await LineageTrace.EnsureAsync(_Database, mission.LineageId).ConfigureAwait(false);
                StageTrace.Started(mission, captain.Runtime, false);
                return await LaunchAgentAsync(captain, mission, dock, progress).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (!progress.MayHaveStarted) LaunchEvidence.MarkNotStarted(ex);
                HeldSpans.End(mission.Id, StageTrace.LaunchFailed, true);
                throw;
            }
        }

        private async Task<int> LaunchAgentAsync(Captain captain, Mission mission, Dock dock, LaunchProgress progress)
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
            string launchKey = LaunchKey(captain, mission);
            _PendingLaunches[launchKey] = new PendingLaunchInfo
            {
                CaptainId = captain.Id,
                MissionId = mission.Id
            };
            runtime.OnProcessStarted += processId =>
            {
                progress.MayHaveStarted = true;
                HandleProcessStarted(processId, launchKey);
            };

            Liveness.ObserveMissionRuntime(runtime, captain, mission, out ChatTurnTelemetryRecorder telemetry,
                out LatestValueThrottle<RuntimeActivity> activityBroadcast);

            Vessel? vessel = null;
            if (!String.IsNullOrEmpty(mission.VesselId))
            {
                vessel = await _Database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);
            }
            string instructions = await LaunchPlanner.BuildInstructionsAsync(captain, mission, vessel, dock).ConfigureAwait(false);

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
            MissionSecretLaunch? secrets = null;
            try
            {
                bool publish = PublishStage != null && await PublishStage.GovernsAsync(mission).ConfigureAwait(false);
                string? keyGrant = publish ? await PublishStage!.PrepareAsync(mission, captain, dock.WorktreePath ?? "", (runtime as RemoteAgentRuntime)?.HarborId).ConfigureAwait(false) : null;
                if (SecretDelivery != null) secrets = await SecretDelivery.PrepareAsync(mission, runtime, captain.Runtime).ConfigureAwait(false);
                if (keyGrant != null && secrets?.Material.Delivered.Any(d => d.GrantId == keyGrant) != true) throw await PublishStage!.WithoutKeyAsync(mission.Id, secrets?.Reason(keyGrant) ?? "No secret was delivered.").ConfigureAwait(false);
                await ReportSecretsAsync(mission, secrets, logFilePath).ConfigureAwait(false);
                AgentLaunchPlan plan = await LaunchPlanner.PlanAsync(new AgentLaunchContext
                {
                    Runtime = runtime,
                    Captain = captain,
                    Mission = mission,
                    Dock = dock,
                    Vessel = vessel,
                    Instructions = instructions,
                    LogFilePath = logFilePath,
                    FinalMessageFilePath = finalMessageFilePath,
                    Secrets = secrets,
                    Publish = publish
                }).ConfigureAwait(false);
                launchLogin = plan.Login;
                secrets?.Attach(runtime);
                if (runtime is RemoteAgentRuntime named) named.LaunchJobId = mission.LaunchJobId;
                try
                {
                    processId = await AgentLaunchPlanStarter.StartAsync(runtime, plan).ConfigureAwait(false);
                    progress.MayHaveStarted = true;
                }
                catch (Exception ex) when (runtime is RemoteAgentRuntime && !(ex is HarborJobFailedException || ex is RuntimeLoginUnavailableException || LaunchEvidence.ProvesNotStarted(ex)))
                {
                    // Only the Harbor's own answer says that it started nothing, or the link manager's that it sent nothing. A
                    // lost request or answer says nothing.
                    progress.MayHaveStarted = true;
                    throw;
                }
                try
                {
                    if (secrets != null) await secrets.StartedAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // No run goes on whose secrets are not on record. A launch that throws is given back and started again,
                    // so it may throw only once its process is gone.
                    if (await StopFailedLaunchAsync(runtime, processId).ConfigureAwait(false)) throw;
                    _Logging.Warn(_Header + "could not record the secrets handed to process " + processId + " of mission " + mission.Id + ": " + ex.Message);
                }
            }
            catch (Exception ex)
            {
                if (secrets != null) await secrets.DisposeAsync().ConfigureAwait(false);
                if (runtime is RemoteAgentRuntime failedRemote)
                {
                    _RemoteMissionRuntimes.TryRemove(new KeyValuePair<string, RemoteAgentRuntime>(mission.Id, failedRemote));
                    failedRemote.Detach();
                }
                if (_PendingLaunches.TryRemove(launchKey, out PendingLaunchInfo? failed) && failed.RunTokenId != null)
                    await RevokeRunTokenAsync(failed.RunTokenId, "the launch failed").ConfigureAwait(false);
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

            // HandleProcessStarted mapped the process; a second write here would bring back one that has already exited.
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

        // The Harbor job of a mission's current run. A mission that names its job has exactly that row or none: the row of an
        // earlier run must never stand in for it. Only a mission launched before the id was stored falls back to the latest row.
        private async Task<HarborJobRecord?> ReadMissionJobAsync(Mission mission, string captainId, string harborId, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(mission.LaunchJobId))
            {
                // A row that was first stored at the exit does not know its mission or captain; the mission's id names it.
                HarborJobRecord? named = await _Database.HarborJobs.ReadByJobIdAsync(mission.LaunchJobId, token).ConfigureAwait(false);
                return named != null && named.HarborId == harborId
                    && (String.IsNullOrEmpty(named.MissionId) || named.MissionId == mission.Id)
                    && (String.IsNullOrEmpty(named.CaptainId) || named.CaptainId == captainId) ? named : null;
            }

            List<HarborJobRecord> jobs = await _Database.HarborJobs.EnumerateAsync(harborId, mission.CreatedUtc, DateTime.MaxValue, token).ConfigureAwait(false);
            return jobs.Where(item => item.MissionId == mission.Id && item.CaptainId == captainId && item.Kind == Armada.Core.Harbor.HarborJobKindEnum.Mission)
                .OrderByDescending(item => item.LaunchedUtc).FirstOrDefault();
        }

        // False when the launch keeps its outcome: the exit of the process was already received, or the process did not stop.
        private async Task<bool> StopFailedLaunchAsync(Armada.Runtimes.Interfaces.IAgentRuntime runtime, int processId)
        {
            _StoppingProcesses[processId] = 0;
            try
            {
                lock (_ProcessToCaptain)
                {
                    if (!_ProcessToCaptain.ContainsKey(processId)) return false;
                }

                await runtime.StopAsync(processId).ConfigureAwait(false);
                lock (_ProcessToCaptain)
                {
                    _ProcessToCaptain.Remove(processId);
                    _ProcessToMission.Remove(processId);
                }

                await RevokeRunTokenAsync(processId, "the launch failed").ConfigureAwait(false);
                return true;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not stop process " + processId + " after its launch failed: " + ex.Message);
                return false;
            }
            finally { _StoppingProcesses.TryRemove(processId, out _); }
        }

        private async Task ReportSecretsAsync(Mission mission, MissionSecretLaunch? secrets, string logFilePath)
        {
            if (secrets == null) return;
            foreach (string line in secrets.Describe()) LaunchPlanner.WriteMissionLogNote(logFilePath, line);
            foreach (SecretWithheld missing in secrets.Missing())
            {
                _WebSocketHub?.BroadcastSecretWithheld(mission, missing);
                if (EmitPayloadEventAsync != null) await EmitPayloadEventAsync(SecretGrant.WithheldEventType, "Secret " + missing.SecretName + " was not given to the run: " + missing.Message, "secret_grant", missing.GrantId,
                    null, mission.Id, mission.VesselId, mission.VoyageId, missing).ConfigureAwait(false);
            }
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
        /// The last activity the runtime of a process reported for its mission, or null.
        /// </summary>
        internal string? GetLastActivity(int processId)
        {
            string? missionId = null;
            lock (_ProcessToCaptain)
            {
                _ProcessToMission.TryGetValue(processId, out missionId);
            }

            return missionId == null ? null : MissionActivity.Get(missionId)?.Summary;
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
                if (launch.RunTokenId != null) _ProcessRunTokens[processId] = launch.RunTokenId;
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
                    Mission? mission = await _Database.Missions.ReadAsync(targetMissionId).ConfigureAwait(false);
                    if (mission != null) await MissionActivityEvents.RecordAsync(_Database, _Logging, MissionActivityEvents.Progress, "[" + signal.Type + "] " + signal.Value, mission, capturedCaptainId).ConfigureAwait(false);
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
            await RevokeRunTokenAsync(processId, "the process exited").ConfigureAwait(false);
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
        /// Stop the agent process for the given captain. Its run token ends once the stop is confirmed, and not before: an agent
        /// whose stop failed works on and hands in its result with it. A stop that could not be sent is taken back.
        /// </summary>
        /// <param name="captain">Captain, scoped to the mission whose agent is stopped.</param>
        /// <exception cref="InvalidOperationException">Thrown when the stop was not possible; <see cref="HarborStopNotSentException"/>
        /// when its request could not be sent.</exception>
        /// <exception cref="TimeoutException">Thrown when the Harbor did not confirm the exit in time.</exception>
        public async Task HandleStopAgentAsync(Captain captain)
        {
            if (!captain.ProcessId.HasValue) return;
            _Logging.Info(_Header + "stopping agent process " + captain.ProcessId.Value + " for captain " + captain.Id);
            int processId = captain.ProcessId.Value;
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
                        HarborJobRecord? last = await ReadMissionJobAsync(assignment!, captain.Id, ownedDock.HarborId!, CancellationToken.None).ConfigureAwait(false);
                        if (last == null || !last.EndedUtc.HasValue)
                            throw new InvalidOperationException("Harbor mission is not tracked; restore its owning Harbor job before requesting a stop. Local PID fallback is prohibited.");
                        // An already-confirmed remote exit makes a repeated stop a no-op.
                    }
                    else
                    {
                        // The exits of a Harbor job need no mark here: the link manager knows which of them a stop waits for.
                        _StoppingProcesses[processId] = 0;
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
                await RevokeRunTokenAsync(processId, _StoppedReason).ConfigureAwait(false);
                ForgetStoppedProcess(processId, false);
            }
            catch (HarborStopNotSentException)
            {
                await WithdrawStopAsync(captain).ConfigureAwait(false);
                throw;
            }
            finally { _StoppingProcesses.TryRemove(processId, out _); }

        }

        /// <summary>
        /// Take back the stop of a captain's agent that works on (<see cref="ICaptainService.OnWithdrawStop"/>).
        /// </summary>
        /// <param name="captain">Captain, scoped to the mission whose agent works on.</param>
        /// <returns>True when no stop stands any more; false when it still stands and the caller should try again later.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the captain is null.</exception>
        public async Task<bool> WithdrawStopAsync(Captain captain)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (captain.Assignment?.Id != null && _RemoteMissionRuntimes.TryGetValue(captain.Assignment.Id, out RemoteAgentRuntime? remote))
                return await remote.WithdrawStopAsync().ConfigureAwait(false);
            if (_HarborConnections == null || !captain.ProcessId.HasValue) return true;
            return await _HarborConnections.WithdrawProcessStopAsync(captain.ProcessId.Value).ConfigureAwait(false);
        }

        /// <summary>
        /// Stop tracking a process that ended because it was stopped: its exit is neither a completion nor a crash.
        /// </summary>
        /// <param name="processId">Process.</param>
        /// <param name="endToken">Whether to end its run token here; false when the caller that waited for the stop does.</param>
        internal void ForgetStoppedProcess(int processId, bool endToken)
        {
            Liveness.StopProcessLivenessHeartbeat(processId);
            lock (_ProcessToCaptain)
            {
                _ProcessToCaptain.Remove(processId);
                _ProcessToMission.Remove(processId);
            }

            if (endToken) _ = Task.Run(() => RevokeRunTokenAsync(processId, _StoppedReason));
        }

        #endregion

        #region Private-Methods

        private static string LaunchKey(Captain captain, Mission mission)
        {
            return captain.Id + ":" + mission.Id;
        }

        // Only the token of this process: the mission may already run again under a new one.
        private async Task RevokeRunTokenAsync(int processId, string reason)
        {
            if (_ProcessRunTokens.TryRemove(processId, out string? runTokenId)) await RevokeRunTokenAsync(runTokenId, reason).ConfigureAwait(false);
        }

        private async Task RevokeRunTokenAsync(string runTokenId, string reason)
        {
            try
            {
                await _Database.RunTokens.RevokeAsync(runTokenId, reason).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // The token also ends with the mission's status, so the caller goes on.
                _Logging.Warn(_Header + "could not revoke run token " + runTokenId + ": " + ex.Message);
            }
        }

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
        /// Record the exact start time of a local agent process, in memory and on the mission; any other launch clears an
        /// earlier record.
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
