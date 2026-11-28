namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a probe on the login's host observed about a runtime login (Phase 3 verification). Null account fields leave
    /// the stored values unchanged. It never carries a token or an API key. Not thread safe.
    /// </summary>
    public class RuntimeLoginObservation
    {
        #region Public-Members

        /// <summary>
        /// Observed status.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Operator-facing detail for the status, or null to clear it.
        /// </summary>
        public string? StatusDetail { get; set; } = null;

        /// <summary>
        /// Account email reported by the harness, or null to keep the stored value.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Account organization reported by the harness, or null to keep the stored value.
        /// </summary>
        public string? AccountOrganization { get; set; } = null;

        /// <summary>
        /// Plan reported by the harness, or null to keep the stored value.
        /// </summary>
        public string? AccountPlan { get; set; } = null;

        /// <summary>
        /// When the sign-in expires, or null to keep the stored value.
        /// </summary>
        public DateTime? LoginExpiresUtc { get; set; } = null;

        /// <summary>
        /// Operating system of the login's host, or <see cref="HostPlatformEnum.Unknown"/> to keep the stored value.
        /// </summary>
        public HostPlatformEnum HostPlatform { get; set; } = HostPlatformEnum.Unknown;

        /// <summary>
        /// When the observation was made (UTC). Default now.
        /// </summary>
        public DateTime ObservedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
