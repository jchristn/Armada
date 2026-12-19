namespace Armada.Tui.Screens.Insights
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A table of a view of Insights that a person can pick.
    /// </summary>
    public sealed class InsightSection
    {
        /// <summary>
        /// Key in the query of the route: the view and the table, such as "Attention/by_kind".
        /// </summary>
        public string Key
        {
            get { return Report.View + "/" + Table.Id; }
        }

        /// <summary>
        /// The report it belongs to.
        /// </summary>
        public InsightsReport Report { get; }

        /// <summary>
        /// The table.
        /// </summary>
        public InsightTable Table { get; }

        /// <summary>
        /// How it is drawn.
        /// </summary>
        public InsightChartSpec Chart { get; }

        /// <summary>
        /// True when its rows are days or parts of days.
        /// </summary>
        public bool OverTime
        {
            get { return Chart.Form == InsightFormEnum.Stack || Chart.Form == InsightFormEnum.Trend; }
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="report">Report.</param>
        /// <param name="table">Table.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public InsightSection(InsightsReport report, InsightTable table)
        {
            Report = report ?? throw new ArgumentNullException(nameof(report));
            Table = table ?? throw new ArgumentNullException(nameof(table));
            Chart = InsightCharts.For(report.View, table.Id);
        }
    }
}
