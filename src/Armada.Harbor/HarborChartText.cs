namespace Armada.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Metrics.Charts;
    using Armada.Core.Models;

    /// <summary>
    /// The text of the Harbor app's charts in the app's language: numbers, durations, times, hover text and the
    /// summaries a screen reader announces. Core's chart models keep their English text for logs and other clients;
    /// the Harbor app words the same values here through the catalog (<see cref="HarborText"/>).
    /// </summary>
    public static class HarborChartText
    {
        #region Public-Methods

        /// <summary>
        /// A duration: "850 ms", "4.2 s", "3m 5s" or "2h 10m" in the app's language.
        /// </summary>
        /// <param name="milliseconds">Milliseconds, or null.</param>
        /// <returns>Text; "-" for no value.</returns>
        public static string Duration(double? milliseconds)
        {
            if (milliseconds == null || Double.IsNaN(milliseconds.Value)) return "-";
            double value = Math.Max(0, milliseconds.Value);
            if (value < 1000) return HarborText.T("{{value}} ms", "value", Math.Round(value).ToString("0", HarborText.Culture));
            double seconds = value / 1000;
            if (seconds < 60) return HarborText.T("{{value}} s", "value", seconds.ToString("0.0", HarborText.Culture));
            long totalSeconds = (long)Math.Round(seconds);
            long minutes = totalSeconds / 60;
            if (minutes < 60) return HarborText.T("{{minutes}}m {{seconds}}s", "minutes", minutes, "seconds", totalSeconds % 60);
            return HarborText.T("{{hours}}h {{minutes}}m", "hours", minutes / 60, "minutes", minutes % 60);
        }

        /// <summary>
        /// A token count: "950", "1.5K", "2.3M" with the app's decimal mark.
        /// </summary>
        /// <param name="value">Count.</param>
        /// <returns>Text.</returns>
        public static string Tokens(double value)
        {
            double abs = Math.Abs(value);
            if (abs >= 1_000_000_000) return (value / 1_000_000_000).ToString("0.#", HarborText.Culture) + "B";
            if (abs >= 1_000_000) return (value / 1_000_000).ToString("0.#", HarborText.Culture) + "M";
            if (abs >= 1_000) return (value / 1_000).ToString("0.#", HarborText.Culture) + "K";
            return Math.Round(value).ToString("0", HarborText.Culture);
        }

        /// <summary>
        /// A chart value in its format.
        /// </summary>
        /// <param name="value">Value, or null.</param>
        /// <param name="format">Format.</param>
        /// <returns>Text; "-" for no value.</returns>
        public static string Value(double? value, ChartValueFormatEnum format)
        {
            if (value == null || Double.IsNaN(value.Value)) return "-";
            switch (format)
            {
                case ChartValueFormatEnum.DurationMs:
                    return Duration(value.Value);
                case ChartValueFormatEnum.Tokens:
                    return Tokens(value.Value);
                case ChartValueFormatEnum.Decimal:
                    return Math.Round(value.Value, 2).ToString("0.##", HarborText.Culture);
                default:
                    return Math.Round(value.Value).ToString("0", HarborText.Culture);
            }
        }

        /// <summary>
        /// A share of time with the language's percent pattern: "17.7%" in English, "17,7 %" in German.
        /// </summary>
        /// <param name="percent">Percent, 0 to 100.</param>
        /// <returns>Text.</returns>
        public static string Percent(double percent)
        {
            double rounded = Math.Round(percent, 1);
            NumberFormatInfo format = (NumberFormatInfo)HarborText.Culture.NumberFormat.Clone();
            format.PercentDecimalDigits = rounded == Math.Floor(rounded) ? 0 : 1;
            return (rounded / 100).ToString("P", format);
        }

        /// <summary>
        /// The label under a bucket of a chart's time axis.
        /// </summary>
        /// <param name="startUtc">Start of the bucket.</param>
        /// <param name="bucketMinutes">Bucket length.</param>
        /// <returns>Text.</returns>
        public static string BucketLabel(DateTime startUtc, int bucketMinutes)
        {
            DateTime local = Local(startUtc);
            string time = local.ToString("HH:mm", HarborText.Culture);
            return bucketMinutes >= 180 ? local.ToString("ddd", HarborText.Culture) + " " + time : time;
        }

        /// <summary>
        /// The time a stretch covers, for hover text: "Sat Dec 19, 14:00 - 14:30".
        /// </summary>
        /// <param name="startUtc">Start.</param>
        /// <param name="endUtc">End.</param>
        /// <returns>Text.</returns>
        public static string Span(DateTime startUtc, DateTime endUtc)
        {
            DateTime start = Local(startUtc);
            DateTime end = Local(endUtc);
            string last = end.Date == start.Date ? end.ToString("HH:mm", HarborText.Culture) : Stamp(end);
            return Stamp(start) + " - " + last;
        }

        /// <summary>
        /// The time a bucket covers, for hover text.
        /// </summary>
        /// <param name="startUtc">Start of the bucket.</param>
        /// <param name="bucketMinutes">Bucket length.</param>
        /// <returns>Text.</returns>
        public static string BucketSpan(DateTime startUtc, int bucketMinutes)
        {
            DateTime start = DateTime.SpecifyKind(startUtc, DateTimeKind.Utc);
            return Span(start, start.AddMinutes(Math.Max(1, bucketMinutes)));
        }

        /// <summary>
        /// A series name in the app's language: a fixed name translated, "Others (3)" worded, an employee's name as it is.
        /// </summary>
        /// <param name="series">Series.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">series is null.</exception>
        public static string SeriesName(ChartSeriesData series)
        {
            ArgumentNullException.ThrowIfNull(series);
            if (series.CombinedCount.HasValue) return HarborText.T("Others ({{count}})", "count", HarborText.Number(series.CombinedCount.Value));
            return HarborText.T(series.Name);
        }

        /// <summary>
        /// What the legend and summary give for a series: its total, or the highest value of a line.
        /// </summary>
        /// <param name="model">Chart.</param>
        /// <param name="series">Series.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string SeriesTotal(BucketChartModel model, ChartSeriesData series)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentNullException.ThrowIfNull(series);
            if (series.TotalValue.HasValue) return Value(series.TotalValue, series.TotalFormat);
            if (series.TotalText != null) return series.TotalText;
            return model.Kind == BucketChartKindEnum.StackedBar
                ? Value(series.Total(), model.Format)
                : HarborText.T("highest {{value}}", "value", Value(series.Max(), model.Format));
        }

        /// <summary>
        /// A reference line's label ("Max slots (4)") in the app's language.
        /// </summary>
        /// <param name="reference">Line.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">reference is null.</exception>
        public static string ReferenceLabel(ChartReferenceLine reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            string count = reference.Value.ToString(CultureInfo.InvariantCulture);
            if (String.Equals(reference.Label, HarborText.English("Max slots ({{count}})", "count", count), StringComparison.Ordinal))
                return HarborText.T("Max slots ({{count}})", "count", Value(reference.Value, ChartValueFormatEnum.Count));
            return HarborText.T(reference.Label);
        }

        /// <summary>
        /// Hover text of a bucket: the time it covers, each series' value, the total of stacked bars, the reference line.
        /// </summary>
        /// <param name="model">Chart.</param>
        /// <param name="index">Bucket index.</param>
        /// <returns>Text; empty when out of range.</returns>
        /// <exception cref="ArgumentNullException">model is null.</exception>
        public static string BucketTooltip(BucketChartModel model, int index)
        {
            ArgumentNullException.ThrowIfNull(model);
            if (index < 0 || index >= model.BucketCount) return String.Empty;
            List<string> lines = new List<string> { BucketSpan(model.BucketStartsUtc[index], model.BucketMinutes) };
            foreach (ChartSeriesData series in model.Series) lines.Add(Pair(SeriesName(series), Value(series.At(index), model.Format)));
            if (model.Kind == BucketChartKindEnum.StackedBar && model.Series.Count > 1) lines.Add(Pair(HarborText.T("Total"), Value(model.StackTotal(index), model.Format)));
            if (model.Reference != null) lines.Add(ReferenceLabel(model.Reference));
            return String.Join("\n", lines);
        }

        /// <summary>
        /// What a screen reader announces for a bucket chart: title and range, then each series' total or highest value.
        /// </summary>
        /// <param name="model">Chart.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">model is null.</exception>
        public static string BucketSummary(BucketChartModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            List<string> parts = new List<string>();
            if (!model.HasData) parts.Add(HarborText.T("No data"));
            else foreach (ChartSeriesData series in model.Series) parts.Add(Pair(SeriesName(series), SeriesTotal(model, series)));
            if (model.Reference != null) parts.Add(ReferenceLabel(model.Reference));
            return Titled(model.Title, model.RangeName, List(parts));
        }

        /// <summary>
        /// Hover text of a stretch of the link strip: its state, the time it covers, and how long it lasted.
        /// </summary>
        /// <param name="part">Stretch.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">part is null.</exception>
        public static string StripTooltip(StatusStripPart part)
        {
            ArgumentNullException.ThrowIfNull(part);
            return HarborText.T(StatusStripModel.StateLabel(part.State)) + "\n" + Span(part.StartUtc, part.EndUtc) + "\n" + Duration((part.EndUtc - part.StartUtc).TotalMilliseconds);
        }

        /// <summary>
        /// What a screen reader announces for the link strip: the share of time connected, the drops, the time per state.
        /// </summary>
        /// <param name="model">Strip.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">model is null.</exception>
        public static string StripSummary(StatusStripModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            List<string> parts = new List<string>();
            if (model.Parts.All(p => p.State == HarborLinkSegmentStateEnum.Unknown))
            {
                parts.Add(HarborText.T("No link data"));
            }
            else
            {
                if (model.ConnectedPercent.HasValue) parts.Add(HarborText.T("Connected {{percent}} of the time", "percent", Percent(model.ConnectedPercent.Value)));
                parts.Add(HarborText.T("{count, plural, one {# disconnect} other {# disconnects}}", "count", model.Disconnects));
                foreach (HarborLinkSegmentStateEnum state in StatusStripModel.LegendStates)
                {
                    TimeSpan time = model.TimeIn(state);
                    if (time > TimeSpan.Zero) parts.Add(Pair(HarborText.T(StatusStripModel.StateLabel(state)), Duration(time.TotalMilliseconds)));
                }
            }

            return Titled(model.Title, model.RangeName, List(parts));
        }

        /// <summary>
        /// What a screen reader announces for a sparkline: the latest, lowest and highest value.
        /// </summary>
        /// <param name="model">Sparkline.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">model is null.</exception>
        public static string SparkSummary(SparklineModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            List<double> present = model.Values.Where(v => v.HasValue).Select(v => v!.Value).ToList();
            if (present.Count == 0) return Pair(HarborText.T(model.Name), HarborText.T("No data"));
            return HarborText.T("{{name}}: latest {{latest}}, lowest {{lowest}}, highest {{highest}}", "name", HarborText.T(model.Name),
                "latest", Value(present[present.Count - 1], model.Format), "lowest", Value(present.Min(), model.Format), "highest", Value(present.Max(), model.Format));
        }

        /// <summary>
        /// Hover text of a sparkline point: the time its bucket covers (when known) and the value.
        /// </summary>
        /// <param name="model">Sparkline.</param>
        /// <param name="index">Point index.</param>
        /// <param name="bucketStartsUtc">Bucket starts.</param>
        /// <param name="bucketMinutes">Bucket length.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string SparkTooltip(SparklineModel model, int index, IReadOnlyList<DateTime> bucketStartsUtc, int bucketMinutes)
        {
            ArgumentNullException.ThrowIfNull(model);
            ArgumentNullException.ThrowIfNull(bucketStartsUtc);
            string value = Pair(HarborText.T(model.Name), Value(index >= 0 && index < model.Values.Count ? model.Values[index] : null, model.Format));
            return index >= 0 && index < bucketStartsUtc.Count ? BucketSpan(bucketStartsUtc[index], bucketMinutes) + "\n" + value : value;
        }

        /// <summary>
        /// The name of an employee row: the employee's name, "No employee" or "Others (3)" in the app's language.
        /// </summary>
        /// <param name="employee">Entry.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public static string EmployeeName(HarborEmployeeMetrics employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            if (employee.IsOther) return HarborText.T("Others ({{count}})", "count", HarborText.Number(employee.EmployeeCount));
            return employee.IsUnattributed ? HarborText.T(employee.EmployeeName) : employee.EmployeeName;
        }

        /// <summary>
        /// The cells of an employee's table row, in the order of <see cref="HarborEmployeeCharts.Columns"/>.
        /// </summary>
        /// <param name="employee">Entry.</param>
        /// <returns>The cells.</returns>
        /// <exception cref="ArgumentNullException">employee is null.</exception>
        public static string[] EmployeeCells(HarborEmployeeMetrics employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            string p95 = employee.FirstOutputP95Ms.HasValue
                ? Duration(employee.FirstOutputP95Ms)
                : employee.FirstOutputCount == 0 ? "-" : HarborText.T("Too few ({{count}})", "count", HarborText.Number(employee.FirstOutputCount));
            return new string[]
            {
                EmployeeName(employee),
                HarborText.Number(employee.JobCount),
                HarborText.Number(employee.Running),
                Duration(employee.SeatMs),
                HarborText.Number(employee.PeakSeats),
                Tokens(employee.TotalTokens),
                employee.FirstOutputMedianMs.HasValue ? Duration(employee.FirstOutputMedianMs) : HarborText.T("None measured"),
                p95
            };
        }

        #endregion

        #region Private-Methods

        private static DateTime Local(DateTime utc)
        {
            DateTime asUtc = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(asUtc, TimeZoneInfo.Local);
        }

        private static bool Asian()
        {
            string locale = HarborText.Locale;
            return locale == "ja" || locale.StartsWith("zh", StringComparison.Ordinal) || locale.StartsWith("yue", StringComparison.Ordinal);
        }

        // A day and time: "Sat Dec 19, 14:00" in English, "Sa 19. Dez., 14:00" in German, "12月19日(土) 14:00" in Japanese.
        private static string Stamp(DateTime local)
        {
            CultureInfo culture = HarborText.Culture;
            string time = local.ToString("HH:mm", culture);
            if (HarborText.Locale == "en") return local.ToString("ddd MMM d", culture) + ", " + time;
            string day = local.ToString(culture.DateTimeFormat.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal), culture);
            if (Asian()) return day + "(" + local.ToString("ddd", culture) + ") " + time;
            return local.ToString("ddd", culture) + " " + day + ", " + time;
        }

        private static string Pair(string name, string value)
        {
            return HarborText.T("{{name}}: {{detail}}", "name", name, "detail", value);
        }

        private static string List(List<string> parts)
        {
            return String.Join(Asian() ? "\u3001" : ", ", parts);
        }

        private static string Titled(string title, string range, string details)
        {
            return String.IsNullOrEmpty(range)
                ? HarborText.T("{{title}}: {{details}}", "title", HarborText.T(title), "details", details)
                : HarborText.T("{{title}}, {{range}}: {{details}}", "title", HarborText.T(title), "range", HarborText.T(range), "details", details);
        }

        #endregion
    }
}
