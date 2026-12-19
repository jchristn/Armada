namespace Armada.Tui.Widgets
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using TUIKit;
    using TUIKit.Widgets;

    /// <summary>
    /// Chart panel (mission history, request activity, token usage, endpoint health) over TUIKit's braille line chart,
    /// bar chart, and sparkline, with a title, a legend showing each series' total (so values are readable without
    /// color), and a text-table export for copying. Not thread-safe.
    /// </summary>
    public class ChartView : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// English title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Rendering style.
        /// </summary>
        public ChartKindEnum Kind { get; set; } = ChartKindEnum.Line;

        /// <summary>
        /// Series. The line chart and sparkline draw the first series; the legend lists all. Never null.
        /// </summary>
        public List<ChartSeries> Series { get; } = new List<ChartSeries>();

        /// <summary>
        /// Category labels (bar chart labels, table row labels). Never null.
        /// </summary>
        public List<string> Labels { get; } = new List<string>();

        /// <summary>
        /// What each row says beside its mark (already translated), in the order of the labels. A bar chart with texts draws one
        /// line per label, and a row without a value shows its text and no bar. Never null.
        /// </summary>
        public List<string> ValueTexts { get; } = new List<string>();

        /// <summary>
        /// Value of a whole bar, or 0 for the largest value drawn.
        /// </summary>
        public double Maximum { get; set; } = 0;

        /// <summary>
        /// English text shown when there is nothing to draw.
        /// </summary>
        public string EmptyText { get; set; } = "No data.";

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The data as a tab-separated table (header row, then one row per label or index; a missing value is empty).
        /// </summary>
        /// <returns>Table text.</returns>
        public string ToTextTable()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("label");
            foreach (ChartSeries s in Series) sb.Append('\t').Append(s.Name);
            sb.Append('\n');
            int rows = Series.Count == 0 ? 0 : Series.Max(s => s.Values.Count);
            for (int i = 0; i < rows; i++)
            {
                sb.Append(i < Labels.Count ? Labels[i] : i.ToString(CultureInfo.InvariantCulture));
                foreach (ChartSeries s in Series)
                {
                    sb.Append('\t').Append(i < s.Values.Count && !Double.IsNaN(s.Values[i]) ? s.Values[i].ToString(CultureInfo.InvariantCulture) : "");
                }

                sb.Append('\n');
            }

            return sb.ToString();
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            if (width < 4 || height < 1) return;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            int y = 0;
            if (!String.IsNullOrEmpty(Title))
            {
                SurfaceText.Draw(surface, 0, y++, T(Title), Theme.Accent, width);
            }

            string legend = String.Join("   ", Series.Select(s => T(s.Name) + ": " + Localizer.FormatNumber((long)Math.Round(s.Sum))));
            if (ValueTexts.Count > 0) legend = "";
            if (legend.Length > 0 && y < height) SurfaceText.Draw(surface, 0, y++, legend, Theme.Muted, width);
            int area = height - y;
            if (area < 1 || Series.Count == 0 || Series[0].Values.Count == 0)
            {
                if (area >= 1) SurfaceText.Draw(surface, 0, y, T(EmptyText), Theme.Muted, width);
                return;
            }

            if (ValueTexts.Count > 0)
            {
                DrawRows(surface, y, width, area);
                return;
            }

            Rect chartRect = new Rect(0, y, width, area);
            ISurface view = new SurfaceView(surface, chartRect);
            switch (Kind)
            {
                case ChartKindEnum.Bar:
                    BarChart bars = new BarChart();
                    bars.Color = Theme.Success.Foreground;
                    for (int i = 0; i < Series[0].Values.Count; i++)
                    {
                        bars.Add(i < Labels.Count ? Labels[i] : (i + 1).ToString(CultureInfo.InvariantCulture), Series[0].Values[i]);
                    }

                    bars.Render(view);
                    break;
                case ChartKindEnum.Sparkline:
                    Sparkline spark = new Sparkline();
                    spark.LineColor = Theme.Accent.Foreground;
                    spark.SetValues(Series[0].Values);
                    spark.Render(view);
                    break;
                default:
                    LineChart line = new LineChart(Series[0].Values);
                    line.Color = Theme.Accent.Foreground;
                    line.Render(view);
                    break;
            }
        }

        #endregion

        #region Private-Methods

        // One line per label: the name, the mark, and the value in words, which is what is read when the mark is too small.
        private void DrawRows(ISurface surface, int top, int width, int rows)
        {
            int count = Series[0].Values.Count;
            int shown = count > rows ? Math.Max(1, rows - 1) : count;
            int names = Math.Clamp(Labels.Take(shown).Select(TextCells.Width).DefaultIfEmpty(0).Max(), 6, Math.Max(6, width * 3 / 10));
            int texts = Math.Clamp(ValueTexts.Take(shown).Select(TextCells.Width).DefaultIfEmpty(0).Max(), 4, Math.Max(4, width * 45 / 100));
            int mark = width - names - texts - 2;
            if (mark < 6)
            {
                texts = Math.Max(4, texts + mark - 6);
                mark = 6;
            }

            double max = Maximum > 0 ? Maximum : Series[0].Values.Take(shown).Where(v => !Double.IsNaN(v)).DefaultIfEmpty(0).Max();
            for (int i = 0; i < shown; i++)
            {
                int y = top + i;
                string label = i < Labels.Count ? Labels[i] : (i + 1).ToString(CultureInfo.InvariantCulture);
                SurfaceText.Draw(surface, 0, y, TextCells.Truncate(label, names), Theme.Text, names);
                double value = Series[0].Values[i];
                string drawn = Kind == ChartKindEnum.Interval
                    ? ChartMark.Interval(value, At(1, i), At(2, i), mark, Theme.AsciiBorders)
                    : ChartMark.Bar(value, max, mark, Theme.AsciiBorders);
                SurfaceText.Draw(surface, names + 1, y, drawn, Kind == ChartKindEnum.Interval ? Theme.Accent : Theme.Success, mark);

                string text = i < ValueTexts.Count ? ValueTexts[i] : "";
                SurfaceText.Draw(surface, names + mark + 2, y, TextCells.Truncate(text, texts), Double.IsNaN(value) ? Theme.Muted : Theme.Text, texts);
            }

            if (shown < count) SurfaceText.Draw(surface, 0, top + shown, Localizer.T("{{count}} more in the table", LocalizationArgs.Of("count", count - shown)), Theme.Muted, width);
        }

        private double At(int series, int index)
        {
            return series < Series.Count && index < Series[series].Values.Count ? Series[series].Values[index] : Double.NaN;
        }

        #endregion
    }
}
