namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Result of POST /api/v1/tenants/lookup: one page of the active tenants in which the email exists, ordered by
    /// tenant name then id, with exact totals so a caller can page through the rest.
    /// </summary>
    public class TenantLookupResult : PagedReply
    {
        #region Public-Members

        /// <summary>
        /// One page of tenants matching the email (empty if none, or past the last page).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page; MaxResults is at most 1000")]
        public List<TenantListEntry> Tenants { get; set; } = new List<TenantListEntry>();

        #endregion
    }
}
