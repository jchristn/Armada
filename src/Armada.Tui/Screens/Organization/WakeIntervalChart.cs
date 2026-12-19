namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// How often an order woke, wake by wake: one bar for each of its latest wakes, oldest first, as tall as the time it
    /// had waited, with a mark for what the wake found under it. The scale doubles from row to row, because the waiting
    /// time does. Not thread-safe; use on the UI thread.
    /// </summary>
    public class WakeIntervalChart : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Rows the chart takes: five of bars, the marks and their meaning.
        /// </summary>
        public const int Rows = 7;

        /// <summary>
        /// Wakes drawn, oldest first.
        /// </summary>
        public IReadOnlyList<Wake> Wakes { get; private set; } = new List<Wake>();

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = false;

        #endregion

        #region Private-Members

        private int _Min = 15;
        private int _Max = 1440;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set what is drawn.
        /// </summary>
        /// <param name="wakes">Latest wakes, in any order. A manual or triggered wake has no waiting time and gets a mark alone.</param>
        /// <param name="minMinutes">Shortest interval of the order.</param>
        /// <param name="maxMinutes">Longest interval of the order.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="wakes"/> is null.</exception>
        public void SetData(IEnumerable<Wake> wakes, int minMinutes, int maxMinutes)
        {
            ArgumentNullException.ThrowIfNull(wakes);
            Wakes = wakes.OrderBy(w => w.CreatedUtc).ToList();
            List<int> seen = Wakes.Where(w => w.IntervalMinutes > 0).Select(w => w.IntervalMinutes!.Value).ToList();
            // The bounds may have changed since a wake; its bar must still fit.
            _Min = Math.Max(1, seen.Append(Math.Max(1, minMinutes)).Min());
            _Max = Math.Max(_Min, seen.Append(maxMinutes).Max());
        }

        /// <summary>
        /// The mark of an outcome.
        /// </summary>
        /// <param name="outcome">Outcome, or null while the wake runs.</param>
        /// <returns>One character.</returns>
        public static string Mark(WakeOutcomeEnum? outcome)
        {
            switch (outcome)
            {
                case null: return "~";
                case WakeOutcomeEnum.Quiet: return ".";
                case WakeOutcomeEnum.Acted: return "+";
                case WakeOutcomeEnum.Attention:
                case WakeOutcomeEnum.Escalated: return "!";
                case WakeOutcomeEnum.Failed: return "x";
                case WakeOutcomeEnum.Skipped: return "-";
                default: return "?";
            }
        }

        /// <summary>
        /// Rows a bar takes: one at the shortest interval, all of them at the longest.
        /// </summary>
        /// <param name="minutes">Interval.</param>
        /// <param name="min">Shortest interval.</param>
        /// <param name="max">Longest interval.</param>
        /// <param name="rows">Rows there are.</param>
        /// <returns>Rows, from 1.</returns>
        public static int BarRows(int minutes, int min, int max, int rows)
        {
            if (rows <= 1 || max <= min || minutes <= min) return 1;
            double share = Math.Log((double)Math.Min(minutes, max) / min) / Math.Log((double)max / min);
            return Math.Clamp(1 + (int)Math.Round(share * (rows - 1)), 1, rows);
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
            if (width < 12 || height < 3) return;
            if (Wakes.Count == 0)
            {
                SurfaceText.Draw(surface, 0, 0, T("It has not woken yet."), Theme.Muted, width);
                return;
            }

            int bars = Math.Max(1, height - 2);
            string top = WakeText.Length(Localizer, _Max);
            string bottom = WakeText.Length(Localizer, _Min);
            int label = Math.Min(width / 3, Math.Max(TextCells.Width(top), TextCells.Width(bottom)) + 1);
            bool timed = Wakes.Any(w => w.IntervalMinutes > 0);
            if (timed && bars > 1) SurfaceText.Draw(surface, 0, 0, top, Theme.Muted, label);
            if (timed) SurfaceText.Draw(surface, 0, bars - 1, bottom, Theme.Muted, label);
            int column = Math.Clamp((width - label) / Wakes.Count, 1, 4);
            List<Wake> shown = Wakes.Skip(Math.Max(0, Wakes.Count - (width - label) / column)).ToList();
            string block = Theme.AsciiBorders ? "#" : "\u2588";
            for (int i = 0; i < shown.Count; i++)
            {
                Wake wake = shown[i];
                int x = label + i * column;
                int thick = Math.Max(1, column - 1);
                string status = WakeText.Status(wake.Outcome);
                CellStyle style = status.Length == 0 ? Theme.Muted : StatusBadge.Style(status, Theme);
                if (wake.IntervalMinutes > 0)
                {
                    int rows = BarRows(wake.IntervalMinutes.Value, _Min, _Max, bars);
                    for (int r = 0; r < rows; r++)
                        for (int c = 0; c < thick; c++) SurfaceText.Draw(surface, x + c, bars - 1 - r, block, style, 1);
                }

                SurfaceText.Draw(surface, x, bars, Mark(wake.Outcome), style, 1);
            }

            IEnumerable<string> legend = shown.Select(w => Mark(w.Outcome)).Distinct().Select(mark =>
                mark + " " + String.Join("/", shown.Where(w => Mark(w.Outcome) == mark).Select(w => T(WakeText.Outcome(w.Outcome))).Distinct()));
            SurfaceText.Draw(surface, 0, bars + 1, String.Join("   ", legend), Theme.Muted, width);
        }

        #endregion
    }
}
