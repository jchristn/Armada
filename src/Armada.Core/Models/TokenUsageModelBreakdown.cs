namespace Armada.Core.Models
{
    /// <summary>
    /// Token counts for a single model, used both for the per-model slice inside a time bucket and for the
    /// whole-window per-model aggregate that drives the horizontal bar chart.
    /// </summary>
    public class TokenUsageModelBreakdown
    {
        #region Public-Members

        /// <summary>
        /// Model identifier (for example "claude-sonnet-4"). "unknown" when the runtime did not report one.
        /// </summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// Input (prompt) tokens.
        /// </summary>
        public long InputTokens { get; set; } = 0;

        /// <summary>
        /// Output (completion) tokens.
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
        /// API-equivalent cost in US dollars of the records that could be priced from published Weathertop rates (each
        /// record at its model's rate on its day), or null when pricing is disabled or nothing was priced. Never replaces
        /// a harness-reported cost.
        /// </summary>
        public decimal? EstimatedCost { get; set; } = null;

        /// <summary>
        /// Displayed cost (reported USD where present, otherwise the estimate) with coverage, or null when Weathertop
        /// pricing is disabled.
        /// </summary>
        public UsageCost? Cost { get; set; } = null;

        #endregion
    }
}
