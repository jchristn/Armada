namespace Armada.Core.Models
{
    /// <summary>
    /// Token usage and cost of one provider over a summary window, present only while Weathertop pricing is enabled.
    /// </summary>
    public class UsageProviderCost
    {
        #region Public-Members

        /// <summary>
        /// Weathertop provider id (for example anthropic, openai, google), or "unknown" for records whose provider could
        /// not be resolved.
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// Input tokens (cache reads included).
        /// </summary>
        public long InputTokens { get; set; } = 0;

        /// <summary>
        /// Output tokens.
        /// </summary>
        public long OutputTokens { get; set; } = 0;

        /// <summary>
        /// Cache-read tokens.
        /// </summary>
        public long CachedTokens { get; set; } = 0;

        /// <summary>
        /// Total tokens.
        /// </summary>
        public long TotalTokens { get; set; } = 0;

        /// <summary>
        /// API-equivalent cost in US dollars of the records that could be priced from published rates, or null.
        /// </summary>
        public decimal? EstimatedCost { get; set; } = null;

        /// <summary>
        /// Displayed cost and coverage.
        /// </summary>
        public UsageCost Cost { get; set; } = new UsageCost();

        #endregion
    }
}
