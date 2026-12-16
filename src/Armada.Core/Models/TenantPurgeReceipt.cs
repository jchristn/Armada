namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a tenant purge removed (1.8.0), returned by DELETE /api/v1/tenants/{id}?purge=true. It holds counts only,
    /// never the deleted data.
    /// </summary>
    public class TenantPurgeReceipt
    {
        /// <summary>
        /// The purged tenant's id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// When the purge finished, in UTC.
        /// </summary>
        public DateTime PurgedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Rows deleted per table, including those the entity cascade removed.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One entry per table with a tenant_id column (about 60)")]
        public List<TenantPurgeTableCount> Tables { get; set; } = new List<TenantPurgeTableCount>();

        /// <summary>
        /// Files deleted from the Admiral's data directory (exports and mission logs).
        /// </summary>
        public int FilesDeleted { get; set; } = 0;
    }
}
