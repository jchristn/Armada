namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Cost of an aggregate of token-usage records in US dollars, present only while Weathertop pricing is enabled
    /// (ArmadaSettings.Weathertop). <see cref="Amount"/> is the displayed cost: per record, the cost the harness reported
    /// in USD when it reported one, otherwise the API-equivalent estimate at the published rate in effect on the record's
    /// day. Records that could be priced neither way are counted in <see cref="UnpricedRecordCount"/> and never valued at
    /// zero, so a partial total says so in <see cref="Partial"/>.
    /// </summary>
    public class UsageCost
    {
        #region Public-Members

        /// <summary>
        /// Displayed cost in US dollars (reported USD where present, otherwise the estimate), or null when no record in the
        /// aggregate has either.
        /// </summary>
        public decimal? Amount { get; set; } = null;

        /// <summary>
        /// Sum of the USD costs the harnesses reported, or null when none did.
        /// </summary>
        public decimal? ReportedAmount { get; set; } = null;

        /// <summary>
        /// Currency of every amount: always USD (costs reported in another currency are not converted or summed here).
        /// </summary>
        public string Currency { get; set; } = "USD";

        /// <summary>
        /// Where <see cref="Amount"/> comes from: Reported (every priced record reported its USD cost), Estimated (every
        /// priced record was estimated from published rates), Mixed, or null when <see cref="Amount"/> is null.
        /// </summary>
        public string? Basis { get; set; } = null;

        /// <summary>
        /// Records in the aggregate.
        /// </summary>
        public int RecordCount { get; set; } = 0;

        /// <summary>
        /// Records with a reported USD cost or an estimate.
        /// </summary>
        public int PricedRecordCount { get; set; } = 0;

        /// <summary>
        /// Records with neither (unknown provider or model, no rate for the day, or a price missing for a counted dimension).
        /// </summary>
        public int UnpricedRecordCount { get; set; } = 0;

        /// <summary>
        /// Records whose displayed cost is the harness-reported USD cost.
        /// </summary>
        public int ReportedRecordCount { get; set; } = 0;

        /// <summary>
        /// Total tokens of the priced records.
        /// </summary>
        public long PricedTokens { get; set; } = 0;

        /// <summary>
        /// Total tokens of the unpriced records.
        /// </summary>
        public long UnpricedTokens { get; set; } = 0;

        /// <summary>
        /// Priced tokens over all tokens, 0 to 1 (1 when the aggregate has no tokens and no unpriced records).
        /// </summary>
        public double Coverage { get; set; } = 1;

        /// <summary>
        /// True when at least one record is unpriced, so <see cref="Amount"/> is a lower bound.
        /// </summary>
        public bool Partial { get; set; } = false;

        /// <summary>
        /// Recorded model ids that could not be priced, most tokens first, at most 20; set on window totals only and null
        /// elsewhere.
        /// </summary>
        [CollectionBound(20, Reason = "At most 20 unpriced model ids, most tokens first")]
        public List<string>? UnpricedModels { get; set; } = null;

        #endregion
    }
}
