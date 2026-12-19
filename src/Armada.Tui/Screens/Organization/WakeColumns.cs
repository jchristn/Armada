namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The columns every list of wakes has. A quiet wake is drawn muted, so that the ones that matter stand out. Thread-safe:
    /// no state.
    /// </summary>
    public static class WakeColumns
    {
        /// <summary>
        /// Add the columns to a grid.
        /// </summary>
        /// <param name="grid">Grid.</param>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Add(ArmadaGrid<Wake> grid, TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(grid);
            ArgumentNullException.ThrowIfNull(context);
            grid.AddColumn(new GridColumn<Wake>("when", "When", w => w.State == WakeStateEnum.Waiting ? WakeText.Until(context, w.DueUtc) : ScreenOps.Relative(context, w.StartedUtc ?? w.CreatedUtc)) { Width = 12, Style = (w, t) => t.Muted });
            grid.AddColumn(new GridColumn<Wake>("outcome", "Found", w => context.Loc.T(w.State == WakeStateEnum.Waiting ? "Waiting" : WakeText.Outcome(w.Outcome)))
            {
                Width = 15,
                Style = (w, t) => w.State == WakeStateEnum.Waiting || WakeText.Status(w.Outcome).Length == 0 ? t.Muted : StatusBadge.Style(WakeText.Status(w.Outcome), t)
            });
            grid.AddColumn(new GridColumn<Wake>("summary", "What it said", w => First(w.Summary ?? w.Condition ?? (w.IsOnce && !w.IsListening ? OneTimeWakeText.Note(context.Loc, w) : null))) { Weight = 5, MinWidth = 20, Primary = true, Style = (w, t) => WakeText.Status(w.Outcome).Length == 0 ? t.Muted : t.Text });
            grid.AddColumn(new GridColumn<Wake>("source", "Why it woke", w => context.Loc.T(WakeText.Source(w.Source))) { Weight = 2, MinWidth = 13, Style = (w, t) => t.Muted });
            grid.AddColumn(new GridColumn<Wake>("interval", "Had waited", w => w.IntervalMinutes.HasValue ? WakeText.Length(context.Loc, w.IntervalMinutes.Value) : "-") { Width = 11, DefaultVisible = false });
        }

        private static string First(string? text)
        {
            return (text ?? "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "-";
        }
    }
}
