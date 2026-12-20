namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Guards;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// What happened in a lineage, oldest first: a line for each turn, mission, finding, escalation, guard trip and act of a
    /// person, with its time, its employee and its place on a common scale. The sign and the word say what it was, so it can
    /// be read without color. <c>Enter</c> opens the record. Not thread-safe.
    /// </summary>
    public class LineageTimelineView : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Entries shown, oldest first; null before they load.
        /// </summary>
        public IReadOnlyList<LineageTimelineEntry>? Entries { get; private set; } = null;

        /// <summary>
        /// Line of the cursor.
        /// </summary>
        public int Cursor { get; private set; } = 0;

        /// <summary>
        /// The entry under the cursor, or null.
        /// </summary>
        public LineageTimelineEntry? Current
        {
            get { return Entries == null || Entries.Count == 0 ? null : Entries[Math.Clamp(Cursor, 0, Entries.Count - 1)]; }
        }

        /// <summary>
        /// Enter on an entry, or a click on the one under the cursor.
        /// </summary>
        public event EventHandler<LineageTimelineEntry>? Activated;

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        #endregion

        #region Private-Members

        private long _Total = 0;
        private DateTime _Now = DateTime.UtcNow;
        private int _Scroll = 0;
        private int _Rows = 1;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show entries, keeping the cursor on its entry.
        /// </summary>
        /// <param name="entries">Entries, or null when they could not be read.</param>
        /// <param name="total">Entries there are on the server.</param>
        /// <param name="nowUtc">Now, where work that still runs ends on the scale.</param>
        public void SetEntries(IReadOnlyList<LineageTimelineEntry>? entries, long total, DateTime nowUtc)
        {
            string? id = Current?.Id;
            Entries = entries ?? new List<LineageTimelineEntry>();
            _Total = total;
            _Now = nowUtc;
            int at = id == null ? -1 : Entries.ToList().FindIndex(e => e.Id == id);
            Cursor = at >= 0 ? at : Math.Clamp(Cursor, 0, Math.Max(0, Entries.Count - 1));
        }

        /// <summary>
        /// The sign of a kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>One character.</returns>
        public static string Sign(LineageTimelineKindEnum kind)
        {
            switch (kind)
            {
                case LineageTimelineKindEnum.Turn: return "o";
                case LineageTimelineKindEnum.Mission: return "=";
                case LineageTimelineKindEnum.Finding: return "*";
                case LineageTimelineKindEnum.Escalation: return "^";
                case LineageTimelineKindEnum.Guard: return "!";
                default: return "@";
            }
        }

        /// <summary>
        /// The word of a kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English word.</returns>
        public static string Word(LineageTimelineKindEnum kind)
        {
            switch (kind)
            {
                case LineageTimelineKindEnum.Turn: return "Answer";
                case LineageTimelineKindEnum.Mission: return "Mission";
                case LineageTimelineKindEnum.Finding: return "Finding";
                case LineageTimelineKindEnum.Escalation: return "Question that went up";
                case LineageTimelineKindEnum.Guard: return "Stopped by a limit";
                default: return "A person acted";
            }
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            int count = Entries?.Count ?? 0;
            if (count == 0) return false;
            switch (key.Code)
            {
                case KeyCode.Up:
                    if (Cursor == 0) return false;
                    Cursor--;
                    return true;
                case KeyCode.Down:
                    if (Cursor >= count - 1) return false;
                    Cursor++;
                    return true;
                case KeyCode.PageUp:
                    Cursor = Math.Max(0, Cursor - Math.Max(1, _Rows - 1));
                    return true;
                case KeyCode.PageDown:
                    Cursor = Math.Min(count - 1, Cursor + Math.Max(1, _Rows - 1));
                    return true;
                case KeyCode.Home:
                    Cursor = 0;
                    return true;
                case KeyCode.End:
                    Cursor = count - 1;
                    return true;
                case KeyCode.Enter:
                    if (Current != null) Activated?.Invoke(this, Current);
                    return true;
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind != MouseEventKind.Press || Entries == null) return false;
            int index = _Scroll + mouse.Y - 1;
            if (mouse.Y < 1 || mouse.Y > _Rows || index >= Entries.Count) return false;
            if (index == Cursor) Activated?.Invoke(this, Entries[index]);
            Cursor = index;
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (Entries == null || Entries.Count == 0)
            {
                SurfaceText.Draw(surface, 0, 0, T(Entries == null ? "Loading..." : "Nothing is recorded for this lineage."), Theme.Muted, width);
                return;
            }

            if (width < 30 || height < 4) return;
            CultureInfo culture = Localizer is LocalizationService loc ? loc.Culture : CultureInfo.InvariantCulture;
            DateTime first = Entries.Min(e => e.StartUtc);
            DateTime last = Entries.Max(End);
            bool days = Local(first).Date != Local(last).Date;
            int time = days ? 12 : 6;
            int who = Math.Clamp(Entries.Max(e => TextCells.Width(Who(e))), 8, Math.Max(8, width / 5)) + 1;
            int track = Math.Clamp(width / (width < 90 ? 5 : 3), 10, 60);
            int text = width - time - who - track - 1;

            // The scale runs from the first entry to the last one; its ends are named above it.
            string from = When(first, days, culture);
            string to = When(last, days, culture);
            SurfaceText.Draw(surface, time + who, 0, TextCells.Width(from) + TextCells.Width(to) < track ? from + new string(' ', track - TextCells.Width(from) - TextCells.Width(to)) + to : MissionWaitText.Duration((last - first).TotalSeconds), Theme.Muted, track);
            List<string> detail = TextCells.Wrap(Detail(Current!, culture), width);
            if (detail.Count > 2) detail = new List<string> { detail[0], TextCells.Truncate(String.Join(" ", detail.Skip(1)), width) };
            List<string> legend = Legend(width);
            _Rows = Math.Max(1, height - 1 - legend.Count - detail.Count);
            if (Cursor < _Scroll) _Scroll = Cursor;
            if (Cursor >= _Scroll + _Rows) _Scroll = Cursor - _Rows + 1;
            _Scroll = Math.Clamp(_Scroll, 0, Math.Max(0, Entries.Count - _Rows));
            for (int r = 0; r < _Rows && _Scroll + r < Entries.Count; r++)
            {
                LineageTimelineEntry entry = Entries[_Scroll + r];
                int y = r + 1;
                bool cursor = _Scroll + r == Cursor;
                CellStyle line = cursor ? (IsFocused ? Theme.GridCursor : Theme.SelectionInactive) : Theme.Text;
                if (cursor) SurfaceText.FillRow(surface, 0, y, width, line);
                SurfaceText.Draw(surface, 0, y, When(entry.StartUtc, days, culture), cursor ? line : Theme.Muted, time - 1);
                SurfaceText.Draw(surface, time, y, TextCells.Truncate(Who(entry), who - 1), line, who - 1);
                Span(surface, time + who, y, track, entry, first, last, cursor ? line : Style(entry.Kind));
                SurfaceText.Draw(surface, time + who + track + 1, y, TextCells.Truncate(Sign(entry.Kind) + " " + What(entry), text), line, text);
            }

            int below = height - detail.Count;
            string more = _Total > Entries.Count ? Localizer.T("The first {{shown}} of {{total}} are shown.", LocalizationArgs.Of("shown", Entries.Count, "total", _Total)) : "";
            if (more.Length > 0) legend = new List<string> { more };
            for (int i = 0; i < legend.Count; i++) SurfaceText.Draw(surface, 0, below - legend.Count + i, legend[i].Replace('\u00a0', ' '), Theme.Muted, width);
            for (int i = 0; i < detail.Count; i++) SurfaceText.Draw(surface, 0, below + i, detail[i], Theme.Text, width);
        }

        #endregion

        #region Private-Methods

        private void Span(ISurface surface, int x, int y, int cells, LineageTimelineEntry entry, DateTime first, DateTime last, CellStyle style)
        {
            double whole = (last - first).TotalSeconds;
            int from = whole <= 0 ? 0 : Math.Clamp((int)Math.Round((entry.StartUtc - first).TotalSeconds / whole * (cells - 1)), 0, cells - 1);
            int to = whole <= 0 ? 0 : Math.Clamp((int)Math.Round((End(entry) - first).TotalSeconds / whole * (cells - 1)), from, cells - 1);
            SurfaceText.Draw(surface, x + from, y, new string(Sign(entry.Kind)[0], to - from + 1), style, to - from + 1);
        }

        // The sign of a row says its kind, and the legend says the sign.
        private string What(LineageTimelineEntry entry)
        {
            string label = Label(entry);
            return (label.Length == 0 ? T(Word(entry.Kind)) : label) + (entry.State.Length == 0 ? "" : ", " + State(entry));
        }

        // Signs and their words, in at most two lines; a sign stays with its word.
        private List<string> Legend(int width)
        {
            IEnumerable<string> signs = Entries!.Select(e => e.Kind).Distinct().OrderBy(k => k).Select(k => Sign(k) + " " + T(Word(k)));
            return TextCells.Wrap(String.Join("  ", signs.Select(s => s.Replace(' ', '\u00a0'))), width).Take(2).ToList();
        }

        private string Label(LineageTimelineEntry entry)
        {
            if (entry.Kind == LineageTimelineKindEnum.Guard && Enum.TryParse(entry.Label, out GuardEnum guard)) return T(GuardText.Name(guard));
            if (entry.Kind == LineageTimelineKindEnum.Finding && Enum.TryParse(entry.Label, out HandoffFindingSeverityEnum severity)) return T(FeedbackText.Weight(severity));
            if (entry.Kind == LineageTimelineKindEnum.Escalation && Enum.TryParse(entry.Label, out EscalationLevelEnum level)) return T(FeedbackText.Level(level));
            // A mission has the title a person wrote; the others carry a code of Armada.
            return entry.Kind == LineageTimelineKindEnum.Mission ? entry.Label : T(InsightWords.Part(entry.Label));
        }

        private string State(LineageTimelineEntry entry)
        {
            return EnumWords.Say(Localizer, entry.State);
        }

        private string Detail(LineageTimelineEntry entry, CultureInfo culture)
        {
            List<string> parts = new List<string> { T(Word(entry.Kind)), Who(entry), Local(entry.StartUtc).ToString("g", culture) };
            bool runs = entry.Kind == LineageTimelineKindEnum.Turn || entry.Kind == LineageTimelineKindEnum.Mission;
            if (entry.EndUtc.HasValue) parts.Add(Localizer.T("took {{time}}", LocalizationArgs.Of("time", MissionWaitText.Duration((entry.EndUtc.Value - entry.StartUtc).TotalSeconds))));
            else if (runs) parts.Add(T("Still running"));
            if (entry.Hop.HasValue) parts.Add(Localizer.T("{count, plural, one {# handover} other {# handovers}} since the request", LocalizationArgs.Of("count", entry.Hop.Value)));
            // A long title comes last, so that it is what a narrow screen cuts.
            return String.Join(", ", parts.Where(p => p.Length > 0)) + ". " + What(entry);
        }

        private string Who(LineageTimelineEntry entry)
        {
            return entry.EmployeeName ?? entry.EmployeeId ?? "-";
        }

        private DateTime End(LineageTimelineEntry entry)
        {
            if (entry.EndUtc.HasValue) return entry.EndUtc.Value < entry.StartUtc ? entry.StartUtc : entry.EndUtc.Value;
            bool runs = entry.Kind == LineageTimelineKindEnum.Turn || entry.Kind == LineageTimelineKindEnum.Mission;
            return runs && _Now > entry.StartUtc ? _Now : entry.StartUtc;
        }

        private CellStyle Style(LineageTimelineKindEnum kind)
        {
            switch (kind)
            {
                case LineageTimelineKindEnum.Turn: return Theme.Info;
                case LineageTimelineKindEnum.Mission: return Theme.Success;
                case LineageTimelineKindEnum.Guard: return Theme.Error;
                case LineageTimelineKindEnum.HumanAct: return Theme.Accent;
                default: return Theme.Warning;
            }
        }

        private static string When(DateTime utc, bool days, CultureInfo culture)
        {
            DateTime local = Local(utc);
            return days ? local.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) : local.ToString("HH:mm", culture);
        }

        private static DateTime Local(DateTime utc)
        {
            return DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();
        }

        #endregion
    }
}
