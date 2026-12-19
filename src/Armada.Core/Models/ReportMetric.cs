namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One number of a report. The numbers of a brief are stored counts that link to the list they were counted from.
    /// </summary>
    public class ReportMetric
    {
        /// <summary>
        /// Stable name, for example agent_acts.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// What a reader sees.
        /// </summary>
        public string Label { get; set; } = String.Empty;

        /// <summary>
        /// The number.
        /// </summary>
        public double Value { get; set; } = 0;

        /// <summary>
        /// Unit, or null.
        /// </summary>
        public string? Unit { get; set; } = null;

        /// <summary>
        /// Where the number comes from: a path of the dashboard that lists what was counted, or null for a number the filer gave.
        /// </summary>
        public string? Source { get; set; } = null;

        /// <summary>
        /// Whether Armada counted it from stored records. False for a number the filer wrote.
        /// </summary>
        public bool Counted { get; set; } = false;
    }
}
