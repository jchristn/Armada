namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Status of the Weathertop rate catalog (GET /api/v1/usage/pricing and the get_usage_pricing_status MCP tool).
    /// </summary>
    public class UsagePricingStatus
    {
        #region Public-Members

        /// <summary>
        /// Whether pricing is enabled (ArmadaSettings.Weathertop.Enabled).
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Weathertop base URL in use.
        /// </summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// Disabled, Pending (enabled, first fetch not finished), Ready, Stale (the last refresh failed but earlier rates
        /// are kept and used), or Error (no rates could be fetched yet).
        /// </summary>
        public string State { get; set; } = "Disabled";

        /// <summary>
        /// Minutes between refreshes.
        /// </summary>
        public int RefreshIntervalMinutes { get; set; } = 60;

        /// <summary>
        /// When the last refresh was attempted (UTC), or null.
        /// </summary>
        public DateTime? LastAttemptUtc { get; set; } = null;

        /// <summary>
        /// When the rates in use were fetched (UTC), or null.
        /// </summary>
        public DateTime? LastSuccessUtc { get; set; } = null;

        /// <summary>
        /// The last refresh error, or null when the last refresh succeeded.
        /// </summary>
        public string? LastError { get; set; } = null;

        /// <summary>
        /// Day the current rates are in effect on (yyyy-MM-dd), as Weathertop reported it.
        /// </summary>
        public string? AsOf { get; set; } = null;

        /// <summary>
        /// Providers in the catalog.
        /// </summary>
        public int ProviderCount { get; set; } = 0;

        /// <summary>
        /// Priced models in the catalog.
        /// </summary>
        public int ModelCount { get; set; } = 0;

        /// <summary>
        /// Models whose full rate history has been fetched (for pricing records from before the current rate took effect).
        /// </summary>
        public int HistoryModelCount { get; set; } = 0;

        #endregion
    }
}
