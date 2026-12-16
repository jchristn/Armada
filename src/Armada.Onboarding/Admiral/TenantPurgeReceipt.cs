namespace Armada.Onboarding.Admiral
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Purge receipt (1.8.0).
    /// </summary>
    public class TenantPurgeReceipt
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Purge time.
        /// </summary>
        public DateTime? PurgedUtc { get; set; } = null;

        /// <summary>
        /// Rows per table.
        /// </summary>
        public List<TenantPurgeTable> Tables { get; set; } = new List<TenantPurgeTable>();

        /// <summary>
        /// Files deleted.
        /// </summary>
        public long FilesDeleted { get; set; } = 0;
    }
}
