namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A value against the period before, under the overlap rule: a difference counts only when the two intervals do not overlap.
    /// </summary>
    public class InsightComparison
    {
        /// <summary>Name of the value.</summary>
        public string Key { get; set; } = "";

        /// <summary>Definition.</summary>
        public string DefinitionId { get; set; } = "";

        /// <summary>The period before.</summary>
        public InsightValue Before { get; set; } = new InsightValue();

        /// <summary>This period.</summary>
        public InsightValue After { get; set; } = new InsightValue();

        /// <summary>What it shows.</summary>
        public InsightVerdictEnum Verdict { get; set; } = InsightVerdictEnum.NotCompared;

        /// <summary>The same in words.</summary>
        public string Text { get; set; } = "";
    }
}
