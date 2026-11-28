namespace Armada.Core.Services.Pricing
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Prices token-usage records for the usage aggregates. While <see cref="Enabled"/> is false the aggregates carry no
    /// cost fields at all.
    /// </summary>
    public interface IUsageCostEstimator
    {
        /// <summary>
        /// Whether pricing is enabled.
        /// </summary>
        bool Enabled { get; }

        /// <summary>
        /// Make sure the rates needed for these records are loaded (for example a model's rate history for records older
        /// than its current rate). Never throws for a Weathertop failure: those records stay unpriced.
        /// </summary>
        /// <param name="records">Records about to be priced.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task PrepareAsync(IReadOnlyList<TokenUsageRecord> records, CancellationToken token = default);

        /// <summary>
        /// Price one record with the rates loaded now.
        /// </summary>
        /// <param name="record">Record.</param>
        /// <returns>Estimate.</returns>
        RecordCostEstimate Estimate(TokenUsageRecord record);

        /// <summary>
        /// Where the rates come from.
        /// </summary>
        /// <returns>Attribution.</returns>
        UsagePricingAttribution Attribution();
    }
}
