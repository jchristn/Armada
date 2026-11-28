namespace Armada.Core.Services.Pricing
{
    using System;

    /// <summary>
    /// Prices recorded token counts at one rate version, in decimal US dollars. Armada's counts map to Weathertop
    /// dimensions as follows (see TokenUsageCapture and ChatTurnTelemetryRecorder for how the runtimes fill them):
    /// <list type="bullet">
    /// <item>InputTokens includes cache reads (Claude Code reports input as input plus cache read plus cache creation;
    /// Codex's cached_input_tokens is part of input_tokens). So uncached input is InputTokens minus CachedTokens and is
    /// priced at <c>input_tokens</c>. Claude Code's cache-creation tokens are not recorded separately, so they are priced
    /// at the base input rate, not the higher cache-write rate.</item>
    /// <item>CachedTokens (cache reads, capped at InputTokens) are priced at <c>cache_read_tokens</c>; a model without a
    /// cache-read price bills cached input at <c>input_tokens</c>.</item>
    /// <item>OutputTokens (reasoning included) are priced at <c>output_tokens</c>.</item>
    /// </list>
    /// Standard prices only: long-context tiers and batch or regional variants are not applied, because a record is a
    /// whole mission or turn, not one request. A count that needs a price the version lacks leaves the record unpriced.
    /// </summary>
    public static class TokenCostCalculator
    {
        #region Public-Members

        /// <summary>
        /// Weathertop dimension for uncached input tokens.
        /// </summary>
        public const string InputDimension = "input_tokens";

        /// <summary>
        /// Weathertop dimension for output tokens.
        /// </summary>
        public const string OutputDimension = "output_tokens";

        /// <summary>
        /// Weathertop dimension for cache-read input tokens.
        /// </summary>
        public const string CacheReadDimension = "cache_read_tokens";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Price one record's counts.
        /// </summary>
        /// <param name="inputTokens">Recorded input tokens (cache reads included).</param>
        /// <param name="outputTokens">Recorded output tokens.</param>
        /// <param name="cachedTokens">Recorded cache-read tokens.</param>
        /// <param name="version">Rate version in effect on the record's day.</param>
        /// <param name="unpricedReason">Why the counts could not be priced, or null when priced.</param>
        /// <returns>Cost in US dollars, or null when a needed price is missing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when version is null.</exception>
        public static decimal? Calculate(long inputTokens, long outputTokens, long cachedTokens, PricingRateVersion version, out string? unpricedReason)
        {
            if (version == null) throw new ArgumentNullException(nameof(version));
            long input = Math.Max(0, inputTokens);
            long cached = Math.Min(input, Math.Max(0, cachedTokens));
            long uncached = input - cached;
            long output = Math.Max(0, outputTokens);

            version.Prices.TryGetValue(InputDimension, out PricingUnitPrice? inputPrice);
            version.Prices.TryGetValue(OutputDimension, out PricingUnitPrice? outputPrice);
            version.Prices.TryGetValue(CacheReadDimension, out PricingUnitPrice? cacheReadPrice);
            PricingUnitPrice? cachedPrice = cacheReadPrice ?? inputPrice;

            if (uncached > 0 && inputPrice == null) { unpricedReason = "MissingInputPrice"; return null; }
            if (cached > 0 && cachedPrice == null) { unpricedReason = "MissingInputPrice"; return null; }
            if (output > 0 && outputPrice == null) { unpricedReason = "MissingOutputPrice"; return null; }

            decimal cost = 0m;
            if (inputPrice != null) cost += inputPrice.CostOf(uncached);
            if (cachedPrice != null) cost += cachedPrice.CostOf(cached);
            if (outputPrice != null) cost += outputPrice.CostOf(output);
            unpricedReason = null;
            return cost;
        }

        #endregion
    }
}
