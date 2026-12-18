namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters and paging for listing model alerts, newest raised first.
    /// </summary>
    public class ModelAlertQuery : PagedQuery
    {
        /// <summary>
        /// Tenant, or null for every tenant (global admin).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Status, or null for both.
        /// </summary>
        public ModelAlertStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Model profile identifier, or null.
        /// </summary>
        public string? ProfileId { get; set; } = null;

        /// <summary>
        /// Employee name (case-insensitive), or null.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for every duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Whether ignored alerts are listed. Default true. The access service turns false into
        /// <see cref="NotIgnoredAtUtc"/> = now.
        /// </summary>
        public bool IncludeIgnored { get; set; } = true;

        /// <summary>
        /// Server-set filter: ids to leave out, applied before counting. Never read from a request.
        /// </summary>
        [JsonIgnore]
        internal IReadOnlyCollection<string>? ExcludeIds { get; set; } = null;

        /// <summary>
        /// When set, alerts ignored past this time are left out (set by the server, not by callers).
        /// </summary>
        public DateTime? NotIgnoredAtUtc { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ModelAlertQuery() : base(100)
        {
        }
    }
}
