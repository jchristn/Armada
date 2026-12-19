namespace Armada.Core.Harbor
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request to launch a captain process. Carries the fully resolved launch plan the
    /// Admiral built (runtime, arguments, environment, working directory, prompt); the Harbor spawns the
    /// process and streams its lifecycle back keyed by <see cref="JobId"/>.
    /// </summary>
    public class HarborLaunchRequest : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Harbor-scoped job identifier assigned by the server for this launch. All later messages about
        /// the process reference it.
        /// </summary>
        public string JobId { get; set; } = string.Empty;

        /// <summary>
        /// Runtime: an <see cref="AgentRuntimeEnum"/> member name (for example "ClaudeCode", "Codex"). Kept as a
        /// string on the wire for compatibility; read it through <see cref="RuntimeType"/>.
        /// </summary>
        public string Runtime { get; set; } = string.Empty;

        /// <summary>
        /// <see cref="Runtime"/> as a defined <see cref="AgentRuntimeEnum"/> name (case-insensitive), or null when it
        /// is empty, numeric, or unknown. Not serialized.
        /// </summary>
        [JsonIgnore]
        public AgentRuntimeEnum? RuntimeType
        {
            get { return EnumNames.ParseOrNull<AgentRuntimeEnum>(Runtime, true); }
        }

        /// <summary>
        /// Absolute working directory (a dock worktree) on the Harbor host.
        /// </summary>
        public string WorkingDirectory { get; set; } = string.Empty;

        /// <summary>
        /// What the launch is for: a <see cref="HarborJobKindEnum"/> member name (for example "Mission", "AskTurn").
        /// Informational, for the Harbor's job list and logs. Kept as a string on the wire so a Harbor that does not
        /// know a newer value still accepts the launch; read it through <see cref="JobKindType"/>. Null from an
        /// Admiral that predates it.
        /// </summary>
        public string? JobKind { get; set; } = null;

        /// <summary>
        /// <see cref="JobKind"/> as a defined <see cref="HarborJobKindEnum"/> name (case-insensitive), or
        /// <see cref="HarborJobKindEnum.Unknown"/> when it is empty or unknown. Not serialized.
        /// </summary>
        [JsonIgnore]
        public HarborJobKindEnum JobKindType
        {
            get { return EnumNames.ParseOrNull<HarborJobKindEnum>(JobKind, true) ?? HarborJobKindEnum.Unknown; }
        }

        /// <summary>
        /// The mission this launch runs, when it is a mission; informational. Null otherwise.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The captain this launch runs as; informational. Null from an Admiral that predates it.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Optional model identifier to pass to the runtime.
        /// </summary>
        public string? Model { get; set; } = null;

        /// <summary>
        /// The prompt to deliver to the captain.
        /// </summary>
        public string? Prompt { get; set; } = null;

        /// <summary>
        /// Whether the prompt is delivered on stdin (true) or as an argument (false).
        /// </summary>
        public bool PromptViaStdin { get; set; } = true;

        /// <summary>
        /// Command-line arguments for the runtime, in order.
        /// </summary>
        public List<string> Arguments { get; set; } = new List<string>();

        /// <summary>
        /// Additional environment variables to set for the process. Secrets should be avoided; the Harbor
        /// uses its own host login for provider auth.
        /// </summary>
        public Dictionary<string, string> Environment { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// For an API-endpoint captain (<see cref="Runtime"/> == "ApiEndpoint"), the fully resolved inference
        /// endpoint the Harbor should drive. The Harbor has no database, so the Admiral ships the endpoint
        /// (including its API key) here over the authenticated link. Null for CLI-harness runtimes.
        /// </summary>
        public HarborInferenceEndpoint? InferenceEndpoint { get; set; } = null;

        /// <summary>
        /// Whether the CLI runtime runs with its auto-approve or permission-bypass flag, which follows from
        /// the policy the Admiral resolved. Null (an older Admiral) keeps the runtime default (on).
        /// </summary>
        public bool? AutoApprove { get; set; } = null;

        /// <summary>
        /// The captain's runtime options JSON (for example a Mux captain's endpoint, config directory, temperature, max
        /// tokens, approval policy, and system prompt). The Harbor has no database, so the options travel here; null (an
        /// older Admiral, or a captain without options) launches with the runtime defaults.
        /// </summary>
        public string? RuntimeOptionsJson { get; set; } = null;

        /// <summary>
        /// The captain's reasoning effort, or null for the runtime default.
        /// </summary>
        public Armada.Core.Enums.ReasoningEffortEnum? ReasoningEffort { get; set; } = null;

        /// <summary>
        /// Run token for the captain's Armada MCP connection (sent as X-Token to the MCP URL the
        /// Admiral advertised in the handshake), or null when none was minted. Valid only while the mission runs.
        /// </summary>
        public string? McpSessionToken { get; set; } = null;

        /// <summary>
        /// The CLI tool permission policy resolved by the Admiral. API-endpoint Harbors enforce Bypass or Refuse
        /// explicitly; a missing policy fails closed. ApproveInArmada requires a supported prompt bridge and a scoped
        /// MCP token. CLI runtimes also receive the corresponding AutoApprove value.
        /// </summary>
        public Armada.Core.Enums.CliPermissionPolicyEnum? CliPermissionPolicy { get; set; } = null;

        /// <summary>
        /// Run the harness in its own read-only mode (a shadow run, AG-3.7). A Harbor whose runtime has none refuses the
        /// launch. False when absent, so older Admirals send nothing new.
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// Put every tool call to Armada before it runs (a Publish stage, AG-8.22). A Harbor that cannot hold the runtime to it
        /// refuses the launch. Sent only to a Harbor with the capability release-publish-v1.
        /// </summary>
        public bool AskEveryTool { get; set; } = false;

        /// <summary>
        /// Seconds Armada waits for a decision on a permission prompt (Permissions.PromptParkSeconds), so the CLI's
        /// own wait can be set above it. Null uses 600.
        /// </summary>
        public int? PermissionPromptTimeoutSeconds { get; set; } = null;

        /// <summary>
        /// Whether the job may run in a Harbor-owned scratch directory. When true and <see cref="WorkingDirectory"/> is
        /// empty or does not exist on the Harbor host, the Harbor creates a per-job scratch directory, runs the job
        /// there, and removes it when the job ends. Interactive launches (chat turns, planning, refinement) set it,
        /// because the Admiral's own paths do not exist on the Harbor host. Default false (missions): the working
        /// directory must exist. Added in 1.0 additively; an older Harbor ignores it.
        /// </summary>
        public bool ScratchWorkingDirectory { get; set; } = false;

        /// <summary>
        /// Whether a Claude Code captain runs in streaming-JSON output mode, or a Codex captain in 'codex exec --json' mode
        /// (one typed event per stdout line), as the Admiral uses for chat turns so the reply streams token by token and
        /// the turn's telemetry (usage, tool calls) can be read. Ignored by other runtimes. Default false. A Harbor that
        /// predates Codex support ignores it for Codex and runs plain text, which the Admiral also reads.
        /// </summary>
        public bool StreamJsonOutput { get; set; } = false;

        /// <summary>
        /// Whether the runtime is asked to surface the model's reasoning (for example Mux --show-thinking). Default false.
        /// </summary>
        public bool ShowThinking { get; set; } = false;

        /// <summary>
        /// Whether the Harbor captures the runtime's final-message artifact (for example Codex --output-last-message) and
        /// sends it back as an <c>output</c> message on the <see cref="HarborOutputStreamEnum.FinalMessage"/> stream just
        /// before <c>exited</c>. Default false.
        /// </summary>
        public bool ReturnFinalMessage { get; set; } = false;

        /// <summary>Request typed provider failures on the dedicated metadata stream. Older Admirals omit this.</summary>
        public bool ReturnProviderErrors { get; set; } = false;

        /// <summary>
        /// Whether a mission runs with its runtime's structured output (Claude Code stream-json, Codex exec --json) so its
        /// progress can be seen while it runs. The Harbor decodes it: it reports the readable output the CLI prints in
        /// text mode on the <c>Stdout</c> stream as before (the final reply, protocol lines), and the captain's latest
        /// activity as <c>activity</c> messages. Ignored for runtimes without structured output, which stay plain text.
        /// Default false; a Harbor that predates it ignores it and runs plain text, which the Admiral also reads.
        /// </summary>
        public bool StructuredProgress { get; set; } = false;

        /// <summary>
        /// What the launch is about (mission title, vessel, voyage, captain, stage, branch, or the conversation and
        /// question), for the Harbor's Running now list. Informational and optional; null from an Admiral that predates it.
        /// </summary>
        public HarborLaunchDisplay? Display { get; set; } = null;

        /// <summary>
        /// The employee (emp_ prefix) the job works as; informational. Null when no employee is known.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee's name, shown in the Harbor's job list. Null when no employee is known.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// The duty the employee does in this job (for example "Implement" or "Judge"), kept as a string on the wire so a
        /// Harbor that does not know a newer duty still accepts the launch. Null when none is known.
        /// </summary>
        public string? Duty { get; set; } = null;

        /// <summary>
        /// The revision of the employee the job was started with; informational. Null when none is known.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// The lineage (lin_ prefix) the job belongs to: everything one cause set off. Informational; null when the work has
        /// none.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The executive (emp_ prefix) whose organization the job works for; informational. Null when a person started the
        /// work directly.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// The executive's name, shown in the Harbor's job list. Null when a person started the work directly.
        /// </summary>
        public string? ExecutiveName { get; set; } = null;

        /// <summary>
        /// The secrets this run is handed (AG-8.5), or null for none. Sent only to a Harbor that advertises
        /// <see cref="HarborCapabilityFlags.SecretDelivery"/>.
        /// </summary>
        [Armada.Core.Services.CollectionBound(Armada.Core.Services.CollectionLimits.MaxConfigItems)]
        public List<HarborSecret>? Secrets { get; set; } = null;

        /// <summary>
        /// The tool servers of the run, without any secret value: the Harbor fills those in from <see cref="Secrets"/>. Sent only
        /// to a Harbor that advertises <see cref="HarborCapabilityFlags.ToolServers"/>.
        /// </summary>
        [Armada.Core.Services.CollectionBound(Armada.Core.Services.CollectionLimits.MaxConfigItems)]
        public List<Armada.Core.Models.ToolServerLaunchEntry>? ToolServers { get; set; } = null;

        /// <summary>
        /// The runtime login (rlg_ prefix) the captain runs as on this Harbor, or null to use the Harbor user's default login
        /// (1.5.0 behavior). Sent only to a Harbor that advertises <see cref="HarborCapabilityFlags.RuntimeLogins"/>; added in
        /// 1.6.0 additively, protocol 1.0. Never carries a token or key.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The login's mode: a <see cref="RuntimeLoginModeEnum"/> member name ("HostDefault", "ConfigDirectory", "ApiKey"),
        /// kept as a string on the wire; read it through <see cref="LoginModeType"/>. Null when <see cref="LoginId"/> is null.
        /// </summary>
        public string? LoginMode { get; set; } = null;

        /// <summary>
        /// <see cref="LoginMode"/> as a defined <see cref="RuntimeLoginModeEnum"/> name (case-insensitive), or null when it is
        /// empty or unknown. Not serialized.
        /// </summary>
        [JsonIgnore]
        public RuntimeLoginModeEnum? LoginModeType
        {
            get { return EnumNames.ParseOrNull<RuntimeLoginModeEnum>(LoginMode, true); }
        }

        /// <summary>
        /// The login's config directory as the Harbor host wrote it (it may start with ~ or carry %VAR% or $VAR), resolved and
        /// validated only on the Harbor. Null for a host default login.
        /// </summary>
        public string? LoginConfigDirectory { get; set; } = null;

        #endregion
    }
}
