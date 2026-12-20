namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Fills a <see cref="MultiSeriesChart"/> from a table over time. A value that is unavailable or withheld is a gap and
    /// never a zero.
    /// </summary>
    public static class InsightTimeChart
    {
        private const int _MostParts = 6;

        /// <summary>
        /// Draw a table.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="chart">Chart to fill.</param>
        /// <param name="section">Table over time.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Fill(TuiContext context, MultiSeriesChart chart, InsightSection section)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(chart);
            ArgumentNullException.ThrowIfNull(section);
            InsightChartSpec spec = section.Chart;
            List<InsightRow> rows = section.Table.Rows;
            List<string> days = rows.Select(r => r.Bucket ?? r.Key).Distinct(StringComparer.Ordinal).OrderBy(d => d, StringComparer.Ordinal).ToList();
            List<ChartSeries> series = spec.Form == InsightFormEnum.Stack
                ? Parts(context, section, days)
                : new List<ChartSeries> { new ChartSeries(InsightWords.Short(spec.Measure), days.Select(d => Number(rows.FirstOrDefault(r => (r.Bucket ?? r.Key) == d), spec.Measure))) { Total = Headline(context, section.Report, spec.Measure) } };
            InsightUnitEnum unit = InsightText.Definition(spec.Measure)?.Unit ?? InsightUnitEnum.Count;
            chart.Title = "";
            chart.Kind = ChartKindEnum.Bar;
            chart.LegendLines = 2;
            chart.MaxColumnWidth = 12;
            chart.EmptyText = "Nothing happened in this range.";
            chart.ValueFormatter = v => InsightText.Scale(context.Loc, unit, v);
            chart.Overlay = Line(spec, section, days);
            chart.OverlayFormatter = v => LineText(context, section, spec.Line!, v);
            chart.SetData(days.Select(d => InsightText.Day(context.Loc, d)).ToList(), series);
        }

        private static List<ChartSeries> Parts(TuiContext context, InsightSection section, List<string> days)
        {
            string measure = section.Chart.Measure;
            List<InsightRow> rows = section.Table.Rows;
            List<string> parts = rows.Select(r => r.Group ?? "").Distinct(StringComparer.Ordinal).ToList();
            // With more parts than signs, the last sign stands for all the rest and says so.
            bool rest = parts.Count > _MostParts;
            List<ChartSeries> series = new List<ChartSeries>();
            for (int i = 0; i < Math.Min(parts.Count, _MostParts); i++)
            {
                HashSet<string> mine = rest && i == _MostParts - 1 ? parts.Skip(i).ToHashSet(StringComparer.Ordinal) : new HashSet<string>(StringComparer.Ordinal) { parts[i] };
                List<double> values = new List<double>();
                foreach (string day in days)
                {
                    List<InsightRow> here = rows.Where(r => (r.Bucket ?? r.Key) == day).ToList();
                    List<double> known = here.Where(r => mine.Contains(r.Group ?? "")).Select(r => Number(r, measure)).Where(v => !Double.IsNaN(v)).ToList();
                    values.Add(known.Count > 0 ? known.Sum() : here.Any(r => r.Values.TryGetValue(measure, out InsightValue? v) && !v.Unavailable) ? 0 : Double.NaN);
                }

                string name = mine.Count > 1 ? context.Loc.T("{{count}} others", LocalizationArgs.Of("count", mine.Count)) : InsightText.Part(context, section.Table.Id, parts[i], null);
                series.Add(new ChartSeries(name, values) { Total = mine.Count > 1 ? "" : PartTotal(context, section, parts[i]) });
            }

            return series;
        }

        private static ChartSeries? Line(InsightChartSpec spec, InsightSection section, List<string> days)
        {
            if (spec.Line == null) return null;
            InsightTable? table = section.Table.Columns.Contains(spec.Line) ? section.Table : section.Report.Tables.FirstOrDefault(t => t.Id == "trend" && t.Columns.Contains(spec.Line));
            if (table == null) return null;
            return new ChartSeries(InsightWords.Short(spec.Line), days.Select(d => Number(table.Rows.FirstOrDefault(r => (r.Bucket ?? r.Key) == d), spec.Line)));
        }

        // The highest point of the line is named with the text of its own value, as the table shows it.
        private static string LineText(TuiContext context, InsightSection section, string measure, double number)
        {
            InsightUnitEnum unit = InsightText.Definition(measure)?.Unit ?? InsightUnitEnum.Count;
            InsightValue? value = section.Report.Tables.SelectMany(t => t.Rows).Select(r => r.Values.GetValueOrDefault(measure)).FirstOrDefault(v => v != null && v.Value == number);
            return unit == InsightUnitEnum.Rate || unit == InsightUnitEnum.Ratio || value == null ? InsightText.Scale(context.Loc, unit, number) : InsightText.Fit(context.Loc, value, 1);
        }

        // "by_kind_trend" is drawn and "by_kind" holds the totals of its parts.
        private static string PartTotal(TuiContext context, InsightSection section, string part)
        {
            string totals = section.Table.Id.Replace("_trend", "", StringComparison.Ordinal);
            InsightValue? value = section.Report.Tables.FirstOrDefault(t => t.Id == totals)?.Rows.FirstOrDefault(r => r.Key == part)?.Values.GetValueOrDefault(section.Chart.Measure);
            return value == null ? "" : InsightText.Value(context.Loc, value);
        }

        // The total is the one the Admiral counted for the range.
        private static string Headline(TuiContext context, InsightsReport report, string measure)
        {
            return report.Values.TryGetValue(measure, out InsightValue? value) ? InsightText.Value(context.Loc, value) : "";
        }

        private static double Number(InsightRow? row, string measure)
        {
            return row != null && row.Values.TryGetValue(measure, out InsightValue? value) && value.Value.HasValue && !value.Unavailable && !value.Withheld ? value.Value.Value : Double.NaN;
        }
    }
}
