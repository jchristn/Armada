namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// When people act: a row for each weekday and a column for each hour, with the number of acts in each cell. The number is
    /// what is read; color only helps to find the busy hours. Not focusable.
    /// </summary>
    public class InsightHeatmap : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Rows the widget takes: the hours and seven days.
        /// </summary>
        public const int Rows = 8;

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = false;

        #endregion

        #region Private-Members

        private readonly Dictionary<int, string> _Texts = new Dictionary<int, string>();
        private readonly Dictionary<int, int> _Counts = new Dictionary<int, int>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set the cells.
        /// </summary>
        /// <param name="rows">Rows of the table: the hour as key, the weekday as group.</param>
        /// <param name="measure">Definition id of the value.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="rows"/> is null.</exception>
        public void SetData(IEnumerable<InsightRow> rows, string measure)
        {
            ArgumentNullException.ThrowIfNull(rows);
            _Texts.Clear();
            _Counts.Clear();
            foreach (InsightRow row in rows)
            {
                if (!Enum.TryParse(row.Group, out DayOfWeek day) || !Int32.TryParse(row.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int hour)) continue;
                if (!row.Values.TryGetValue(measure, out InsightValue? value) || !value.Value.HasValue) continue;
                int cell = Cell(day, hour);
                _Counts[cell] = (int)Math.Min(Int32.MaxValue, value.Value.Value);
                _Texts[cell] = value.Text;
            }
        }

        /// <inheritdoc />
        public override Size Measure(Size available)
        {
            return new Size(available.Width, Math.Min(available.Height, Rows));
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            CultureInfo culture = Localizer is Armada.Client.Localization.LocalizationService loc ? loc.Culture : CultureInfo.InvariantCulture;
            List<string> names = Enumerable.Range(0, 7).Select(d => culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)((d + 1) % 7))).ToList();
            int label = names.Max(TextCells.Width) + 1;
            int cells = Math.Min(4, (width - label) / 24);
            if (cells < 2 || height < Rows) return;
            for (int hour = 0; hour < 24; hour += cells < 3 ? 2 : 1) SurfaceText.Draw(surface, label + hour * cells + cells - 2, 0, hour.ToString("00", CultureInfo.InvariantCulture), Theme.Muted, 2);
            int max = _Counts.Values.DefaultIfEmpty(0).Max();
            for (int d = 0; d < 7; d++)
            {
                SurfaceText.Draw(surface, 0, d + 1, names[d], Theme.Muted, label);
                for (int hour = 0; hour < 24; hour++)
                {
                    int cell = d * 24 + hour;
                    int count = _Counts.GetValueOrDefault(cell);
                    string text = count == 0 ? "." : _Texts[cell];
                    // A number wider than its cell would run into the next one.
                    if (text.Length > cells - 1) text = cells > 2 ? "99+"[..Math.Min(3, cells)] : "+";
                    SurfaceText.Draw(surface, label + (hour + 1) * cells - text.Length, d + 1, text, count == 0 ? Theme.Muted : CommitHeatmap.LevelStyle(CommitHeatmap.Level(count, max), Theme), text.Length);
                }
            }
        }

        #endregion

        #region Private-Methods

        private static int Cell(DayOfWeek day, int hour)
        {
            return ((int)day + 6) % 7 * 24 + hour;
        }

        #endregion
    }
}
