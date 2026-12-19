namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One number of Insights with everything needed to judge it. A value that cannot be given has Unavailable set with the reason,
    /// and is never zero instead.
    /// </summary>
    public class InsightValue
    {
        /// <summary>Definition, as GET /api/v1/insights/definitions has it.</summary>
        public string DefinitionId { get; set; } = "";

        /// <summary>The value: a rate from 0 to 1, a ratio, a mean, a median or a count. Null when it is withheld or unavailable.</summary>
        public double? Value { get; set; } = null;

        /// <summary>Numerator, or the total of a count. Null when unavailable.</summary>
        public long? Numerator { get; set; } = null;

        /// <summary>Denominator. Null for a count, and when unavailable.</summary>
        public long? Denominator { get; set; } = null;

        /// <summary>Lower end of the 95% interval, where the kind has one.</summary>
        public double? Lower { get; set; } = null;

        /// <summary>Upper end of the 95% interval.</summary>
        public double? Upper { get; set; } = null;

        /// <summary>90th percentile beside a median.</summary>
        public double? P90 { get; set; } = null;

        /// <summary>Unit.</summary>
        public InsightUnitEnum Unit { get; set; } = InsightUnitEnum.Count;

        /// <summary>True when the denominator is below five: show the counts and no rate.</summary>
        public bool Withheld { get; set; } = false;

        /// <summary>True when a part of it is an estimate.</summary>
        public bool Estimated { get; set; } = false;

        /// <summary>True when there is no value. Say so, and draw nothing.</summary>
        public bool Unavailable { get; set; } = false;

        /// <summary>Why there is none.</summary>
        public string? UnavailableReason { get; set; } = null;

        /// <summary>The value in words, such as "9 of 11 (82%, 52 to 95)".</summary>
        public string Text { get; set; } = "";
    }
}
