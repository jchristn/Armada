namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Sums the cost of token-usage records into a <see cref="UsageCost"/> and an estimated total, in decimal. Records are
    /// priced one by one before they are summed, so an aggregate of several models (for example the "(other)" bucket) is
    /// the sum of each record at its own model's rate.
    /// </summary>
    public class UsageCostAccumulator
    {
        #region Public-Members

        /// <summary>
        /// Decimal places amounts are rounded to on output.
        /// </summary>
        public const int Decimals = 6;

        /// <summary>
        /// Most unpriced model ids listed.
        /// </summary>
        public const int MaxUnpricedModels = 20;

        #endregion

        #region Private-Members

        private decimal _Estimated = 0m;
        private bool _AnyEstimated = false;
        private decimal _Displayed = 0m;
        private decimal _Reported = 0m;
        private int _Records = 0;
        private int _Priced = 0;
        private int _ReportedRecords = 0;
        private int _EstimatedOnlyRecords = 0;
        private long _PricedTokens = 0;
        private long _UnpricedTokens = 0;
        private readonly Dictionary<string, long> _UnpricedModels = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add one record and its estimate.
        /// </summary>
        /// <param name="record">Record.</param>
        /// <param name="estimate">Its estimate.</param>
        /// <exception cref="ArgumentNullException">Thrown when record or estimate is null.</exception>
        public void Add(TokenUsageRecord record, RecordCostEstimate estimate)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (estimate == null) throw new ArgumentNullException(nameof(estimate));
            _Records++;
            long tokens = Math.Max(0, record.TotalTokens);
            if (estimate.EstimatedCost.HasValue)
            {
                _Estimated += estimate.EstimatedCost.Value;
                _AnyEstimated = true;
            }

            if (estimate.ReportedUsd.HasValue) _Reported += estimate.ReportedUsd.Value;
            decimal? displayed = estimate.DisplayedCost;
            if (displayed.HasValue)
            {
                _Displayed += displayed.Value;
                _Priced++;
                _PricedTokens += tokens;
                if (estimate.ReportedUsd.HasValue) _ReportedRecords++;
                else _EstimatedOnlyRecords++;
            }
            else
            {
                _UnpricedTokens += tokens;
                string model = String.IsNullOrWhiteSpace(record.Model) ? "unknown" : record.Model;
                _UnpricedModels[model] = (_UnpricedModels.TryGetValue(model, out long seen) ? seen : 0) + tokens;
            }
        }

        /// <summary>
        /// Add everything another accumulator holds.
        /// </summary>
        /// <param name="other">Other accumulator.</param>
        /// <exception cref="ArgumentNullException">Thrown when other is null.</exception>
        public void Merge(UsageCostAccumulator other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            _Estimated += other._Estimated;
            _AnyEstimated |= other._AnyEstimated;
            _Displayed += other._Displayed;
            _Reported += other._Reported;
            _Records += other._Records;
            _Priced += other._Priced;
            _ReportedRecords += other._ReportedRecords;
            _EstimatedOnlyRecords += other._EstimatedOnlyRecords;
            _PricedTokens += other._PricedTokens;
            _UnpricedTokens += other._UnpricedTokens;
            foreach (KeyValuePair<string, long> pair in other._UnpricedModels)
                _UnpricedModels[pair.Key] = (_UnpricedModels.TryGetValue(pair.Key, out long seen) ? seen : 0) + pair.Value;
        }

        /// <summary>
        /// The API-equivalent estimate of the priced records, rounded, or null when none was estimated.
        /// </summary>
        /// <returns>Estimate in US dollars, or null.</returns>
        public decimal? EstimatedCost()
        {
            return _AnyEstimated ? Round(_Estimated) : null;
        }

        /// <summary>
        /// The displayed cost and coverage.
        /// </summary>
        /// <param name="includeUnpricedModels">List the unpriced model ids (window totals only).</param>
        /// <returns>Cost.</returns>
        public UsageCost ToCost(bool includeUnpricedModels = false)
        {
            UsageCost cost = new UsageCost();
            cost.RecordCount = _Records;
            cost.PricedRecordCount = _Priced;
            cost.UnpricedRecordCount = _Records - _Priced;
            cost.ReportedRecordCount = _ReportedRecords;
            cost.PricedTokens = _PricedTokens;
            cost.UnpricedTokens = _UnpricedTokens;
            long allTokens = _PricedTokens + _UnpricedTokens;
            cost.Coverage = allTokens > 0 ? Math.Round((double)_PricedTokens / allTokens, 4) : (cost.UnpricedRecordCount > 0 ? 0 : 1);
            cost.Partial = cost.UnpricedRecordCount > 0;
            cost.Amount = _Priced > 0 ? Round(_Displayed) : null;
            cost.ReportedAmount = _ReportedRecords > 0 ? Round(_Reported) : null;
            cost.Basis = _Priced == 0 ? null : _ReportedRecords == 0 ? "Estimated" : _EstimatedOnlyRecords == 0 ? "Reported" : "Mixed";
            if (includeUnpricedModels)
            {
                cost.UnpricedModels = _UnpricedModels
                    .OrderByDescending(pair => pair.Value)
                    .ThenBy(pair => pair.Key, StringComparer.Ordinal)
                    .Take(MaxUnpricedModels)
                    .Select(pair => pair.Key)
                    .ToList();
            }

            return cost;
        }

        #endregion

        #region Private-Methods

        private static decimal Round(decimal value)
        {
            // Dividing by 1 with 28 zeros drops trailing zeros, so 19.250000 serializes as 19.25.
            return Math.Round(value, Decimals, MidpointRounding.AwayFromZero) / 1.0000000000000000000000000000m;
        }

        #endregion
    }
}
