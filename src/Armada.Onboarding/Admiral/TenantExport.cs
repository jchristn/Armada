namespace Armada.Onboarding.Admiral
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Tenant export (1.8.0).
    /// </summary>
    public class TenantExport
    {
        /// <summary>
        /// Export id (tex_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Status.
        /// </summary>
        public TenantExportStatusEnum Status { get; set; } = TenantExportStatusEnum.Pending;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Completion time.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// Expiry.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Size.
        /// </summary>
        public long? SizeBytes { get; set; } = null;

        /// <summary>
        /// Error.
        /// </summary>
        public string? Error { get; set; } = null;
    }
}
