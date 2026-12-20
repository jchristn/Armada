namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Pricing;

    /// <summary>
    /// Prices every record the same, or has no prices loaded.
    /// </summary>
    public sealed class FixedUsageCostEstimator : IUsageCostEstimator
    {
        /// <summary>Cost of one record in dollars, or null while the catalog is not loaded.</summary>
        public decimal? Price { get; set; } = null;

        /// <inheritdoc />
        public bool Enabled => true;

        /// <inheritdoc />
        public Task PrepareAsync(IReadOnlyList<TokenUsageRecord> records, CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public RecordCostEstimate Estimate(TokenUsageRecord record)
        {
            return new RecordCostEstimate { EstimatedCost = Price, UnpricedReason = Price.HasValue ? null : "CatalogUnavailable" };
        }

        /// <inheritdoc />
        public UsagePricingAttribution Attribution()
        {
            return new UsagePricingAttribution();
        }
    }
}
