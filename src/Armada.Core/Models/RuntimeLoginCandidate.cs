namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A login location found on a host that Armada does not track yet.
    /// </summary>
    public class RuntimeLoginCandidate
    {
        /// <summary>
        /// Harness runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Harbor that reported it, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Mode an adopted login would use (the host default, or a directory under the managed root).
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.HostDefault;

        /// <summary>
        /// Directory on the host, or null for the host default.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Probed status.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Probed account email, or null.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Probed plan, or null.
        /// </summary>
        public string? AccountPlan { get; set; } = null;

        /// <summary>
        /// When the candidate was probed (UTC).
        /// </summary>
        public DateTime ProbedUtc { get; set; } = DateTime.UtcNow;
    }
}
