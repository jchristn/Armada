namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Where the prices behind a usage response's cost fields come from. Present only while Weathertop pricing is enabled.
    /// </summary>
    public class UsagePricingAttribution
    {
        #region Public-Members

        /// <summary>
        /// Rate source name: always Weathertop.
        /// </summary>
        public string Source { get; set; } = "Weathertop";

        /// <summary>
        /// Base URL of the Weathertop instance the rates came from.
        /// </summary>
        public string SourceUrl { get; set; } = string.Empty;

        /// <summary>
        /// Pricing state: Pending (enabled, no rates yet), Ready, or Stale (the last refresh failed; the previous rates are
        /// still used).
        /// </summary>
        public string State { get; set; } = "Pending";

        /// <summary>
        /// When the rates in use were fetched (UTC), or null before the first successful fetch.
        /// </summary>
        public DateTime? RetrievedUtc { get; set; } = null;

        /// <summary>
        /// Day the current rates are in effect on (yyyy-MM-dd), as Weathertop reported it.
        /// </summary>
        public string? AsOf { get; set; } = null;

        #endregion
    }
}
