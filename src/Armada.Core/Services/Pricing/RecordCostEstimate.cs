namespace Armada.Core.Services.Pricing
{
    /// <summary>
    /// Cost of one token-usage record: the harness-reported USD cost when there is one, and the API-equivalent estimate
    /// from the Weathertop rate in effect on the record's day when the record could be priced.
    /// </summary>
    public class RecordCostEstimate
    {
        #region Public-Members

        /// <summary>
        /// API-equivalent estimate in US dollars, or null when the record could not be priced.
        /// </summary>
        public decimal? EstimatedCost { get; set; } = null;

        /// <summary>
        /// Cost the harness reported, when it reported one in USD; otherwise null.
        /// </summary>
        public decimal? ReportedUsd { get; set; } = null;

        /// <summary>
        /// Displayed cost: the reported USD cost when present, otherwise the estimate.
        /// </summary>
        public decimal? DisplayedCost => ReportedUsd ?? EstimatedCost;

        /// <summary>
        /// Weathertop provider the record resolved to, or null.
        /// </summary>
        public string? Provider { get; set; } = null;

        /// <summary>
        /// Weathertop model the record matched, or null.
        /// </summary>
        public string? MatchedModel { get; set; } = null;

        /// <summary>
        /// Rule that matched the model, or null.
        /// </summary>
        public PricingModelMatchRuleEnum? Rule { get; set; } = null;

        /// <summary>
        /// Why no estimate was made (CatalogUnavailable, UnknownProvider, UnknownModel, NoRateForDate, MissingInputPrice,
        /// MissingOutputPrice), or null when estimated.
        /// </summary>
        public string? UnpricedReason { get; set; } = null;

        #endregion
    }
}
