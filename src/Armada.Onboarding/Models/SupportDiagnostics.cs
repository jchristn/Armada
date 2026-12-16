namespace Armada.Onboarding.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Onboarding.Admiral;

    /// <summary>
    /// Diagnostics the person agreed to attach to a case.
    /// </summary>
    public class SupportDiagnostics
    {
        /// <summary>
        /// Admiral version.
        /// </summary>
        public string? AdmiralVersion { get; set; } = null;

        /// <summary>
        /// Tenant usage summary.
        /// </summary>
        public TenantUsage? Usage { get; set; } = null;

        /// <summary>
        /// Ids of recent failed missions.
        /// </summary>
        public List<string> RecentFailedMissionIds { get; set; } = new List<string>();

        /// <summary>
        /// When collected.
        /// </summary>
        public DateTime CollectedUtc { get; set; } = DateTime.UtcNow;
    }
}
