namespace Armada.Server.Mcp
{
    /// <summary>
    /// MCP tool arguments for updating a captain.
    /// </summary>
    public class CaptainUpdateArgs
    {
        /// <summary>New-work eligibility; omitted values preserve defaults or existing settings.</summary>
        public bool? Active { get; set; }

        /// <summary>
        /// Captain ID (cpt_ prefix).
        /// </summary>
        public string CaptainId { get; set; } = "";

        /// <summary>
        /// New display name.
        /// </summary>
        /// <summary>Maximum simultaneous missions, clamped to 1..the server ceiling.</summary>
        public int? MaxConcurrency { get; set; }

        /// <summary>Captain name.</summary>
        public string? Name { get; set; }

        /// <summary>
        /// New agent runtime: ClaudeCode, Codex, Gemini, Cursor, Mux, or Custom.
        /// </summary>
        public string? Runtime { get; set; }

        /// <summary>
        /// New system instructions for this captain.
        /// </summary>
        public string? SystemInstructions { get; set; }

        /// <summary>
        /// New AI model identifier. Null means the runtime selects its default model.
        /// </summary>
        public string? Model { get; set; }

        /// <summary>
        /// New managed inference endpoint ID (mep_ prefix); empty clears it, null keeps it.
        /// </summary>
        public string? ModelEndpointId { get; set; }

        /// <summary>
        /// Optional reasoning-effort level: Off, Minimal, Low, Medium, or High. Translated to each
        /// runtime's native control at launch (Claude thinking budget, Codex reasoning effort, Mux --effort).
        /// </summary>
        public string? ReasoningEffort { get; set; }

        /// <summary>
        /// Optional capability tier: Economy, Standard, or Premium. Empty/null auto-classifies from model.
        /// </summary>
        public string? Tier { get; set; }

        /// <summary>
        /// Optional runtime login (rlg_ prefix). Null keeps the stored login; an empty string returns the captain to the host default login.
        /// </summary>
        public string? LoginId { get; set; }

        /// <summary>
        /// JSON array of persona names this captain can fill. Null means any persona.
        /// </summary>
        public string? AllowedPersonas { get; set; }

        /// <summary>
        /// Preferred persona for dispatch routing priority.
        /// </summary>
        public string? PreferredPersona { get; set; }

        /// <summary>
        /// Optional Mux config directory override.
        /// Provide an empty string to clear it.
        /// </summary>
        public string? MuxConfigDirectory { get; set; }

        /// <summary>
        /// Named Mux endpoint to use for this captain.
        /// Provide an empty string to clear it.
        /// </summary>
        public string? MuxEndpoint { get; set; }

        /// <summary>
        /// Optional Mux base URL override.
        /// Provide an empty string to clear it.
        /// </summary>
        public string? MuxBaseUrl { get; set; }

        /// <summary>
        /// Optional Mux adapter type override.
        /// Provide an empty string to clear it.
        /// </summary>
        public string? MuxAdapterType { get; set; }

        /// <summary>
        /// Optional Mux temperature override.
        /// </summary>
        public double? MuxTemperature { get; set; }

        /// <summary>
        /// Optional Mux max tokens override.
        /// </summary>
        public int? MuxMaxTokens { get; set; }

        /// <summary>
        /// Optional Mux system prompt file path.
        /// Provide an empty string to clear it.
        /// </summary>
        public string? MuxSystemPromptPath { get; set; }

        /// <summary>
        /// Optional Mux approval policy override.
        /// Provide an empty string to clear it.
        /// </summary>
        public string? MuxApprovalPolicy { get; set; }

        /// <summary>
        /// Whether the CLI captain runs with its runtime's auto-approve or permission-bypass flag. Null leaves the
        /// current value (default true); false runs it without auto-approve where the runtime supports it.
        /// </summary>
        public bool? AutoApprove { get; set; }

        /// <summary>
        /// First-response timeout for stages this captain runs, in milliseconds (R17-4.1), 1000 to 1800000; 0 clears it.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; }

        /// <summary>
        /// Run-time budget for stages this captain runs, in minutes (R17-4.1), 1 to 1440; 0 clears it.
        /// </summary>
        public int? StageBudgetMinutes { get; set; }

        /// <summary>
        /// Overrun action for stages this captain runs (RerouteThenEscalate, WarnOnly, Fail); an empty string clears it.
        /// </summary>
        public string? OverrunAction { get; set; }

    }
}
