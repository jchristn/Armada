namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>One independent account/window limit or token currency series.</summary>
    public class UsageSeries
    {
        /// <summary>Provider identity or samples.</summary>
        public string? Provider { get; set; } = null;

        /// <summary>AccountKey identity or samples.</summary>
        public string? AccountKey { get; set; } = null;

        /// <summary>HostId identity or samples.</summary>
        public string? HostId { get; set; } = null;

        /// <summary>The runtime login (rlg_) the latest observation of this account was captured under, or null for a host
        /// default login or an account seen only in hourly rollups.</summary>
        public string? LoginId { get; set; } = null;

        /// <summary>The login's name, filled by the API for display; null without a login.</summary>
        public string? LoginName { get; set; } = null;

        /// <summary>The login's account email, masked per <c>RuntimeLogins.IdentityDisplay</c>; null when unknown.</summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>Runtime identity or samples.</summary>
        public string? Runtime { get; set; } = null;

        /// <summary>Window identity or samples.</summary>
        public string? Window { get; set; } = null;

        /// <summary>Model identity or samples.</summary>
        public string? Model { get; set; } = null;

        /// <summary>CostCurrency identity or samples.</summary>
        public string? CostCurrency { get; set; } = null;

        /// <summary>
        /// API-equivalent cost in US dollars of the series' records that could be priced from published Weathertop rates (each
        /// record at its model's rate on its day), or null when pricing is disabled or nothing was priced. Never replaces
        /// a harness-reported cost.
        /// </summary>
        public decimal? EstimatedCost { get; set; } = null;

        /// <summary>
        /// Displayed cost (reported USD where present, otherwise the estimate) with coverage, or null when Weathertop
        /// pricing is disabled.
        /// </summary>
        public UsageCost? Cost { get; set; } = null;

        /// <summary>Points identity or samples.</summary>
        [CollectionBound(576)]
        public List<UsageSeriesPoint> Points { get; set; } = new List<UsageSeriesPoint>();

    }
}
