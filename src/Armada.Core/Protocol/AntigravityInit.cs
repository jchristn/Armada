namespace Armada.Core.Protocol
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Payload of the Antigravity <c>init</c> event that opens a print-mode run.
    /// </summary>
    public class AntigravityInit
    {
        #region Public-Members

        /// <summary>
        /// Workspace directory of the run, or null.
        /// </summary>
        [JsonPropertyName("cwd")]
        public string? Cwd { get; set; } = null;

        /// <summary>
        /// Names of the tools available to the agent, or null.
        /// </summary>
        [JsonPropertyName("tools")]
        public List<string>? Tools { get; set; } = null;

        /// <summary>
        /// Tool permission mode of the run (for example "request-review"), or null.
        /// </summary>
        [JsonPropertyName("permission_mode")]
        public string? PermissionMode { get; set; } = null;

        #endregion
    }
}
