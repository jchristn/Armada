namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Sums of measures and their parts.
    /// </summary>
    internal sealed class InsightTally
    {
        private readonly Dictionary<string, List<InsightSum>> _Sums = new Dictionary<string, List<InsightSum>>(StringComparer.Ordinal);

        internal InsightTally()
        {
        }

        internal InsightTally(IEnumerable<InsightSum> sums)
        {
            foreach (InsightSum sum in sums) Add(sum);
        }

        internal void Add(InsightSum sum)
        {
            if (!_Sums.TryGetValue(sum.Measure, out List<InsightSum>? parts)) _Sums[sum.Measure] = parts = new List<InsightSum>();
            parts.Add(sum);
        }

        internal long Of(IEnumerable<InsightTerm> terms)
        {
            return terms.Sum(t => Parts(t).Sum(p => p.Amount));
        }

        internal bool IsEstimated(IEnumerable<InsightTerm> terms)
        {
            return terms.Any(t => Parts(t).Any(p => p.Estimated && p.Amount != 0));
        }

        // The breakdowns of a measure that have an amount.
        internal List<string> Breakdowns(InsightTerm term)
        {
            return Parts(term).Where(p => p.Amount != 0).Select(p => p.Breakdown).Distinct(StringComparer.Ordinal).OrderBy(b => b, StringComparer.Ordinal).ToList();
        }

        private IEnumerable<InsightSum> Parts(InsightTerm term)
        {
            return _Sums.TryGetValue(term.Measure, out List<InsightSum>? parts) ? parts.Where(p => term.Matches(p.Breakdown)) : Enumerable.Empty<InsightSum>();
        }
    }
}
