namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Theming;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// The columns of a table of Insights: what a row is about, the value that is drawn with its mark, then the other values.
    /// Columns that do not fit are left out from the right, and the row itself shows every value.
    /// </summary>
    public static class InsightColumns
    {
        #region Public-Members

        /// <summary>
        /// Key under which a row of the summary keeps the value of the range.
        /// </summary>
        public const string Now = "now";

        /// <summary>
        /// Key under which a row of the summary keeps the value of the range before.
        /// </summary>
        public const string Before = "before";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Columns of the summary: every value of the view beside the range before.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <returns>Columns.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static List<GridColumn<InsightRow>> Summary(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return new List<GridColumn<InsightRow>>
            {
                new GridColumn<InsightRow>("name", "Measure", r => InsightText.Name(context.Loc, r.Key)) { Pinned = true, Primary = true, MinWidth = 20 },
                Value(context, Now, "Now", 16),
                Value(context, Before, "Before", 11, true),
                new GridColumn<InsightRow>("verdict", "Change", r => Verdict(context, r, Int32.MaxValue)) { MinWidth = 20, FitValue = (r, width) => Verdict(context, r, width), Style = VerdictStyle }
            };
        }

        /// <summary>
        /// Columns of a table.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="section">Table.</param>
        /// <param name="marks">True to draw a mark beside the value that the table is about.</param>
        /// <returns>Columns.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<GridColumn<InsightRow>> For(TuiContext context, InsightSection section, bool marks)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(section);
            InsightTable table = section.Table;
            List<GridColumn<InsightRow>> columns = new List<GridColumn<InsightRow>>();
            if (section.OverTime) columns.Add(new GridColumn<InsightRow>("day", section.Report.Bucket == InsightBucketEnum.Day ? "Day" : "From", r => InsightText.Day(context.Loc, r.Bucket ?? r.Key)) { Pinned = true, Primary = true, MinWidth = 8, Sortable = true, SortValue = r => DayNumber(r.Bucket ?? r.Key) });
            if (section.Chart.Form == InsightFormEnum.Stack) columns.Add(new GridColumn<InsightRow>("part", "What", r => InsightText.Part(context, table.Id, r.Group, null)) { MinWidth = 20, Sortable = true });
            if (section.Chart.Form == InsightFormEnum.Heatmap)
            {
                columns.Add(new GridColumn<InsightRow>("day", "Day", r => Weekday(context, r.Group)) { Pinned = true, Primary = true, MinWidth = 10 });
                columns.Add(new GridColumn<InsightRow>("hour", "Hour", r => r.Key + ":00") { Width = 6, Sortable = true });
            }
            else if (!section.OverTime)
            {
                columns.Add(new GridColumn<InsightRow>("name", NameTitle(section), r => RowName(context, section, r)) { Pinned = true, Primary = true, MinWidth = 18, Sortable = true });
                GridColumn<InsightRow>? group = Group(context, section);
                if (group != null) columns.Add(group);
                if (table.Rows.Any(r => !String.IsNullOrEmpty(r.Bucket))) columns.Add(new GridColumn<InsightRow>("when", table.Id == "retunes" ? "Applied" : "When", r => InsightText.Day(context.Loc, r.Bucket)) { MinWidth = 7, Sortable = true, SortValue = r => DayNumber(r.Bucket) });
            }

            string measure = section.Chart.Measure;
            List<string> ordered = table.Columns.Where(c => c == measure).Concat(table.Columns.Where(c => c != measure)).ToList();
            foreach (string id in ordered)
            {
                columns.Add(Value(context, id, InsightWords.Short(id), Room(context, table, id, id == measure)));
                bool drawn = id == measure && marks && (section.Chart.Form == InsightFormEnum.Bars || section.Chart.Form == InsightFormEnum.Intervals);
                if (drawn) columns.Add(Mark(context, section, measure));
            }

            return columns;
        }

        /// <summary>
        /// The name of a row.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="section">Table.</param>
        /// <param name="row">Row.</param>
        /// <returns>Name in the language of the person.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string RowName(TuiContext context, InsightSection section, InsightRow row)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(section);
            ArgumentNullException.ThrowIfNull(row);
            if (section.OverTime) return InsightText.Day(context.Loc, row.Bucket ?? row.Key);
            if (section.Chart.Form == InsightFormEnum.Heatmap) return Weekday(context, row.Group) + " " + row.Key + ":00";
            return InsightText.Part(context, section.Table.Id, row.Key, row.Name);
        }

        #endregion

        #region Private-Methods

        // A rate keeps room for its counts; a share without counts does not need it.
        private static int Room(TuiContext context, InsightTable table, string id, bool main)
        {
            InsightUnitEnum? unit = InsightText.Definition(id)?.Unit;
            if (unit == InsightUnitEnum.Milliseconds) return 10;
            if (unit != InsightUnitEnum.Rate) return 9;
            int longest = table.Rows.Select(r => r.Values.GetValueOrDefault(id)).Where(v => v != null && !v.Unavailable).Select(v => TextCells.Width(InsightText.Value(context.Loc, v))).DefaultIfEmpty(0).Max();
            return Math.Clamp(longest, 9, main ? 15 : 12);
        }

        private static GridColumn<InsightRow> Value(TuiContext context, string id, string title, int minimum, bool blank = false)
        {
            return new GridColumn<InsightRow>(id, title, r => blank && !r.Values.ContainsKey(id) ? "" : InsightText.Value(context.Loc, r.Values.GetValueOrDefault(id)))
            {
                MinWidth = minimum,
                Sortable = true,
                SortValue = r => r.Values.TryGetValue(id, out InsightValue? value) && !value.Unavailable ? value.Value ?? -1 : null,
                FitValue = (r, width) => blank && !r.Values.ContainsKey(id) ? "" : InsightText.Fit(context.Loc, r.Values.GetValueOrDefault(id), width),
                Style = (r, theme) => r.Values.TryGetValue(id, out InsightValue? value) && !value.Unavailable && !value.Withheld ? null : theme.Muted
            };
        }

        private static GridColumn<InsightRow> Mark(TuiContext context, InsightSection section, string measure)
        {
            bool interval = section.Chart.Form == InsightFormEnum.Intervals;
            double most = section.Table.Rows.Select(r => Number(r, measure)).Where(v => !Double.IsNaN(v)).DefaultIfEmpty(0).Max();
            double maximum = !interval && InsightText.Definition(measure)?.Unit == InsightUnitEnum.Rate ? 1 : most;
            bool Ascii() => context.Theme.Current.AsciiBorders;
            return new GridColumn<InsightRow>("mark", interval ? "0% to 100%" : "Chart", r => "")
            {
                MinWidth = interval ? 14 : 10,
                FitValue = (r, width) =>
                {
                    double value = Number(r, measure);
                    if (!interval) return ChartMark.Bar(value, maximum, Math.Min(width, 40), Ascii());
                    InsightValue? whole = r.Values.GetValueOrDefault(measure);
                    return ChartMark.Interval(value, whole?.Lower ?? Double.NaN, whole?.Upper ?? Double.NaN, Math.Min(width, 40), Ascii());
                },
                Style = (r, theme) => interval ? theme.Accent : theme.Success
            };
        }

        private static GridColumn<InsightRow>? Group(TuiContext context, InsightSection section)
        {
            InsightTable table = section.Table;
            if (table.Rows.All(r => String.IsNullOrEmpty(r.Group))) return null;
            switch (table.Id)
            {
                case "allowance": return new GridColumn<InsightRow>("group", "Usage window", r => InsightText.Part(context, "allowance", r.Group, null)) { MinWidth = 13, Sortable = true };
                case "tier_regret": return new GridColumn<InsightRow>("group", "Tier", r => context.Loc.T(InsightWords.Part(r.Group))) { MinWidth = 9, Sortable = true };
                case "allowance_share": return new GridColumn<InsightRow>("group", "Login", r => LoginName(section.Report, r.Group)) { MinWidth = 14, Sortable = true };
                case "releases": return new GridColumn<InsightRow>("group", "State", r => InsightText.Part(context, "releases", r.Group, null)) { MinWidth = 9, Sortable = true };
                case "by_lineage": return new GridColumn<InsightRow>("group", "Opened by", r => Enum.TryParse(r.Group, out LineageRootKindEnum kind) ? context.Loc.T(LineageText.Root(kind)) : "") { MinWidth = 12, Sortable = true };
                case "by_employee":
                case "by_subtree":
                case "by_reviewer":
                case "by_author": return new GridColumn<InsightRow>("group", "Manager", r => context.Names.Employee(r.Group) ?? "-") { MinWidth = 12, Sortable = true, DefaultVisible = false };
                default: return null;
            }
        }

        private static string LoginName(InsightsReport report, string? login)
        {
            return report.Tables.Where(t => t.Id == "allowance" || t.Id == "by_login").SelectMany(t => t.Rows).FirstOrDefault(r => r.Key == login && !String.IsNullOrEmpty(r.Name))?.Name ?? login ?? "";
        }

        private static string NameTitle(InsightSection section)
        {
            switch (section.Table.Id)
            {
                case "by_employee":
                case "by_reviewer":
                case "by_author": return "Employee";
                case "by_executive":
                case "allowance_share": return "Organization";
                case "by_subtree": return "Team";
                case "by_duty": return "Duty";
                case "by_captain": return "Captain";
                case "by_login":
                case "allowance": return "Login";
                case "by_vessel": return "Vessel";
                case "by_peer": return "Peer";
                case "by_revision":
                case "retunes": return "Revision";
                case "releases": return "Release";
                case "by_lineage": return "Lineage";
                case "unpriced": return "Model";
                case "by_guard": return "Guard";
                default: return "What";
            }
        }

        private static string Verdict(TuiContext context, InsightRow row, int width)
        {
            string text = Enum.TryParse(row.Group, out InsightVerdictEnum verdict) ? context.Loc.T(InsightText.Verdict(verdict)) : "";
            return TextCells.Width(text) <= width || verdict == InsightVerdictEnum.Better || verdict == InsightVerdictEnum.Worse ? text : verdict == InsightVerdictEnum.Unavailable ? "" : context.Loc.T("Not clear yet");
        }

        private static CellStyle? VerdictStyle(InsightRow row, ArmadaTheme theme)
        {
            if (row.Group == nameof(InsightVerdictEnum.Better)) return theme.Success;
            return row.Group == nameof(InsightVerdictEnum.Worse) ? theme.Warning : theme.Muted;
        }

        private static string Weekday(TuiContext context, string? day)
        {
            return Enum.TryParse(day, out DayOfWeek parsed) ? context.Loc.Culture.DateTimeFormat.GetDayName(parsed) : day ?? "";
        }

        private static double? DayNumber(string? day)
        {
            return DateTime.TryParse(day, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime parsed) ? parsed.Ticks : null;
        }

        private static double Number(InsightRow row, string measure)
        {
            return row.Values.TryGetValue(measure, out InsightValue? value) && value.Value.HasValue && !value.Unavailable && !value.Withheld ? value.Value.Value : Double.NaN;
        }

        #endregion
    }
}
