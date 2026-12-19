namespace Armada.Tui.Screens.Insights
{
    using System;

    /// <summary>
    /// Which values of a table are drawn, and how. The table itself is always shown beside it.
    /// </summary>
    public sealed class InsightChartSpec
    {
        /// <summary>
        /// Form.
        /// </summary>
        public InsightFormEnum Form { get; }

        /// <summary>
        /// Definition id of the value that is drawn.
        /// </summary>
        public string Measure { get; }

        /// <summary>
        /// Definition id of the line drawn over the columns, or null.
        /// </summary>
        public string? Line { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="form">Form.</param>
        /// <param name="measure">Definition id of the value.</param>
        /// <param name="line">Definition id of the line, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="measure"/> is null.</exception>
        public InsightChartSpec(InsightFormEnum form, string measure, string? line = null)
        {
            Form = form;
            Measure = measure ?? throw new ArgumentNullException(nameof(measure));
            Line = line;
        }
    }
}
