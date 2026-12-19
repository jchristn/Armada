namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What one Insights value means. A client shows these words, and docs/INSIGHTS.md has the same ones.
    /// </summary>
    public class InsightDefinition
    {
        /// <summary>Definition id, which every value names.</summary>
        public string Id { get; set; } = "";

        /// <summary>Name.</summary>
        public string Name { get; set; } = "";

        /// <summary>The definition.</summary>
        public string Text { get; set; } = "";

        /// <summary>How it is computed.</summary>
        public InsightKindEnum Kind { get; set; } = InsightKindEnum.Count;

        /// <summary>Unit of the value.</summary>
        public InsightUnitEnum Unit { get; set; } = InsightUnitEnum.Count;

        /// <summary>What the numerator counts, or null.</summary>
        public string? Numerator { get; set; } = null;

        /// <summary>What the denominator counts, or null.</summary>
        public string? Denominator { get; set; } = null;

        /// <summary>True when more is better, false when less is, null when neither is.</summary>
        public bool? HigherIsBetter { get; set; } = null;

        /// <summary>Below this denominator the rate is withheld and only the counts are given. 0 when nothing is withheld.</summary>
        public int SmallestDenominator { get; set; } = 0;

        /// <summary>Tables it is counted from.</summary>
        public string CountedFrom { get; set; } = "";

        /// <summary>What it can be filtered by beside the range. Under any other filter it is unavailable.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<InsightDimensionEnum> Filters { get; set; } = new List<InsightDimensionEnum>();
    }
}
