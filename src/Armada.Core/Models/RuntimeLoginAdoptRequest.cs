namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Request to turn a discovered candidate into a tracked runtime login.
    /// </summary>
    public class RuntimeLoginAdoptRequest
    {
        /// <summary>
        /// Name for the new login.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Harness runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Harbor hosting the candidate, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Mode of the candidate.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.HostDefault;

        /// <summary>
        /// Directory of the candidate, or null for the host default.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;
    }
}
