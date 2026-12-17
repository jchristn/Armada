namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A tenant data export (2.0.0): a zip of the tenant's data, kept 7 days after it completes.
    /// </summary>
    public class TenantExport
    {
        /// <summary>Export id (tex_ prefix).</summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.TenantExportIdPrefix, 24);

        /// <summary>Tenant id.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>Who asked for it.</summary>
        public string? RequestedByUserId { get; set; } = null;

        /// <summary>Progress.</summary>
        public TenantExportStatusEnum Status { get; set; } = TenantExportStatusEnum.Pending;

        /// <summary>When it was requested, in UTC.</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When it finished, in UTC.</summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>When the archive is deleted, in UTC.</summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>Archive size in bytes.</summary>
        public long SizeBytes { get; set; } = 0;

        /// <summary>Why it failed.</summary>
        public string? Error { get; set; } = null;
    }
}
