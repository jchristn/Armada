namespace Armada.Tui.Screens.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// A tab of Insights: the values of one or two views beside the range before, then each of their tables. The table that is
    /// picked is always on screen; what is counted over time is also drawn above it, and what is counted by somebody is
    /// drawn in its rows. <c>n</c> and <c>p</c> step through the tables, <c>g</c> hides the chart, <c>Enter</c> opens what
    /// the row is about and <c>v</c> shows every value of it in full. Range, table and team are kept in the route. Not
    /// thread-safe.
    /// </summary>
    public class InsightsScreen : StackScreen
    {
        #region Public-Members

        /// <summary>
        /// Section key of the values of the whole view.
        /// </summary>
        public const string Summary = "summary";

        /// <summary>
        /// Views shown.
        /// </summary>
        public IReadOnlyList<InsightViewEnum> Views { get; }

        /// <summary>
        /// Reports, in the order of the views; empty until they load.
        /// </summary>
        public IReadOnlyList<InsightsReport> Reports { get; private set; } = new List<InsightsReport>();

        /// <summary>
        /// Range picker.
        /// </summary>
        public SelectField<string> RangeField { get; } = new SelectField<string>();

        /// <summary>
        /// Table picker.
        /// </summary>
        public SelectField<string> SectionField { get; } = new SelectField<string>();

        /// <summary>
        /// Chart over time.
        /// </summary>
        public MultiSeriesChart TimeChart { get; } = new MultiSeriesChart();

        /// <summary>
        /// Weekday by hour.
        /// </summary>
        public InsightHeatmap Heatmap { get; } = new InsightHeatmap();

        /// <summary>
        /// The table.
        /// </summary>
        public ArmadaGrid<InsightRow> Grid { get; } = new ArmadaGrid<InsightRow>(r => r.Key + "|" + r.Group + "|" + r.Bucket);

        /// <summary>
        /// True while charts are drawn.
        /// </summary>
        public bool ShowCharts { get; private set; } = true;

        /// <summary>
        /// Employee whose team the screen is limited to, or empty.
        /// </summary>
        public string SubtreeId { get; private set; } = "";

        /// <summary>
        /// Employee the screen is limited to, or empty.
        /// </summary>
        public string EmployeeId { get; private set; } = "";

        /// <summary>
        /// The table that is shown, or null for the summary.
        /// </summary>
        public InsightSection? Section
        {
            get { return Sections().FirstOrDefault(s => s.Key == SectionField.Value); }
        }

        /// <inheritdoc />
        public override string ScreenKey
        {
            get { return String.Concat("Insights", Views[0]); }
        }

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                List<KeyValuePair<string, string>> hints = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("n/p", "Next table"),
                    new KeyValuePair<string, string>("v", "All values"),
                    new KeyValuePair<string, string>("h", "Chart")
                };
                if (Limited) hints.Insert(0, new KeyValuePair<string, string>("x", "Everyone"));
                else if (RowEmployee() != null) hints.Add(new KeyValuePair<string, string>("t", "Only this team"));
                hints.Add(new KeyValuePair<string, string>("e", "Export CSV"));
                return hints;
            }
        }

        #endregion

        #region Private-Members

        private const int _RowLimit = 200;
        private const int _TallHeight = 26;
        private readonly ScreenHeader _Header;
        private readonly FilterStrip _Controls = new FilterStrip();
        private readonly TextBlock _Note = new TextBlock("", t => t.Muted);
        private string _Wanted = Summary;
        private int _Generation = 0;
        private bool _Short = false;
        private bool _HasTimeChart = false;

        private bool Limited
        {
            get { return SubtreeId.Length > 0 || EmployeeId.Length > 0; }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        /// <param name="title">English title.</param>
        /// <param name="views">Views to show, at least one.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="views"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when no view is given.</exception>
        public InsightsScreen(RouteMatch route, TuiContext context, string title, params InsightViewEnum[] views)
            : base(route, context)
        {
            ArgumentNullException.ThrowIfNull(views);
            if (views.Length == 0) throw new ArgumentException("A view is needed.", nameof(views));
            Views = views;
            SubtreeId = Read(route, "subtreeId");
            EmployeeId = Read(route, "employeeId");
            _Wanted = Read(route, "show") is { Length: > 0 } wanted ? wanted : Summary;

            _Header = new ScreenHeader(title, "");
            AddFixed(_Header, w => _Header.HeightFor(w));
            RangeField.ModalHost = context.Modals;
            RangeField.PickerTitle = "Range";
            RangeField.Options = InsightRange.All.Select(r => new SelectOption<string>(r.Key, context.Loc.T(r.Value))).ToList();
            RangeField.SetValue(InsightRange.Of(Read(route, "range")));
            RangeField.ValueChanged += (s, e) =>
            {
                Remember();
                Load();
            };
            SectionField.ModalHost = context.Modals;
            SectionField.PickerTitle = "Table";
            SectionField.Options = new List<SelectOption<string>> { new SelectOption<string>(Summary, context.Loc.T("Summary")) };
            SectionField.SetValue(Summary);
            SectionField.ValueChanged += (s, e) =>
            {
                _Wanted = SectionField.Value ?? Summary;
                Remember();
                ShowSection();
            };
            _Controls.Add("Range", RangeField, 18);
            _Controls.Add("Table", SectionField, 42);
            AddFixed(_Controls, w => _Controls.HeightFor(w));
            _Note.Translate = false;
            AddFixed(_Note, w => _Note.Text.Length > 0 ? Math.Min(_Short && (TimeChart.Visible || Heatmap.Visible) ? 1 : 2, _Note.Lines(Math.Max(1, w)).Count) : 0);
            AddFixed(TimeChart, w => _Short ? 7 : 9);
            AddFixed(Heatmap, w => InsightHeatmap.Rows);
            TimeChart.Visible = false;
            Heatmap.Visible = false;

            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            Grid.ModalHost = context.Modals;
            Grid.PageSize = _RowLimit * 10;
            Grid.Activated += (s, row) => Open(row);
            AddFill(Grid);
            Scope.Focus(Grid);
            ShowSection();
            Load();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return Load;
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            List<ArmadaCommand> commands = new List<ArmadaCommand>
            {
                new ArmadaCommand(ScreenKey + ".next", "Next table", CommandMenuEnum.Actions, () => Step(1), "n"),
                new ArmadaCommand(ScreenKey + ".previous", "Previous table", CommandMenuEnum.Actions, () => Step(-1), "p"),
                new ArmadaCommand(ScreenKey + ".values", "All values", CommandMenuEnum.Actions, ShowValues, "v"),
                new ArmadaCommand(ScreenKey + ".chart", "Show or hide the chart", CommandMenuEnum.Actions, ToggleCharts, "h"),
                new ArmadaCommand(ScreenKey + ".meaning", "What these values mean", CommandMenuEnum.Actions, ShowMeaning, "i"),
                new ArmadaCommand(ScreenKey + ".export", "Export CSV", CommandMenuEnum.Actions, () => Export("Export CSV", ".csv"), "e"),
                new ArmadaCommand(ScreenKey + ".export-json", "Export JSON", CommandMenuEnum.Actions, () => Export("Export JSON", ".json"), "j")
            };
            ArmadaCommand team = new ArmadaCommand(ScreenKey + ".team", "Only this team", CommandMenuEnum.Actions, () => Limit(RowEmployee()), "t");
            team.IsEnabled = () => RowEmployee() != null;
            commands.Add(team);
            ArmadaCommand everyone = new ArmadaCommand(ScreenKey + ".everyone", "Everyone again", CommandMenuEnum.Actions, () => Limit(null), "x");
            everyone.IsEnabled = () => Limited;
            commands.Add(everyone);
            return commands;
        }

        /// <inheritdoc />
        public override void OnActivated()
        {
            Context.Names.Changed += ShowNote;
            Context.Insights.Read();
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            Context.Names.Changed -= ShowNote;
        }

        /// <summary>
        /// The tables of the loaded reports.
        /// </summary>
        /// <returns>Sections, in the order of the Admiral.</returns>
        public List<InsightSection> Sections()
        {
            return Reports.SelectMany(r => r.Tables.Select(t => new InsightSection(r, t))).ToList();
        }

        /// <summary>
        /// Show a table.
        /// </summary>
        /// <param name="key">Section key, such as "Attention/by_kind", or <see cref="Summary"/>.</param>
        /// <returns>False when there is no such table.</returns>
        public bool Show(string key)
        {
            SelectOption<string>? option = SectionField.Options.FirstOrDefault(o => o.Value == key);
            if (option == null) return false;
            SectionField.Choose(option);
            return true;
        }

        /// <summary>
        /// Draw charts, or leave their room to the table.
        /// </summary>
        public void ToggleCharts()
        {
            ShowCharts = !ShowCharts;
            ShowSection();
        }

        /// <summary>
        /// Every value of the row under the cursor, in full.
        /// </summary>
        /// <returns>Text, or null without a row.</returns>
        public string? RowText()
        {
            InsightRow? row = Grid.Current;
            if (row == null) return null;
            InsightSection? section = Section;
            if (section == null)
            {
                InsightComparison? comparison = Reports.SelectMany(r => r.Comparisons).FirstOrDefault(c => c.DefinitionId == row.Key);
                string own = comparison != null ? InsightText.Comparison(Context.Loc, comparison) : InsightText.Name(Context.Loc, row.Key) + ": " + InsightText.Value(Context.Loc, row.Values.GetValueOrDefault(InsightColumns.Now));
                string? meaning = InsightText.Definition(row.Key)?.Text;
                return meaning == null ? own : own + "\n\n" + Context.Loc.T(meaning);
            }

            List<string> lines = new List<string> { InsightColumns.RowName(Context, section, row) };
            if (section.Chart.Form == InsightFormEnum.Stack) lines.Add(InsightText.Part(Context, section.Table.Id, row.Group, null));
            lines.Add("");
            foreach (string id in section.Table.Columns) lines.Add(InsightText.Name(Context.Loc, id) + ": " + InsightText.Value(Context.Loc, row.Values.GetValueOrDefault(id)));
            return String.Join("\n", lines);
        }

        /// <summary>
        /// Read the views again.
        /// </summary>
        public void Load()
        {
            int generation = ++_Generation;
            if (Reports.Count == 0) Grid.SetLoading();
            InsightsQuery query = Query();
            List<InsightViewEnum> views = Views.ToList();
            ArmadaClient client = Context.Client;
            _ = Task.Run(async () =>
            {
                List<InsightsReport> reports = new List<InsightsReport>();
                string? problem = null;
                try
                {
                    foreach (InsightViewEnum view in views)
                    {
                        InsightsReport? report = await client.Insights.GetAsync(view, query).ConfigureAwait(false);
                        if (report != null) reports.Add(report);
                    }
                }
                catch (ArmadaApiException ex)
                {
                    problem = ex.StatusCode == 404 ? "This Admiral has no Insights. It needs version 2.0 or later." : ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    if (generation != _Generation) return;
                    if (problem != null) Grid.SetError(T(problem));
                    else Accept(reports);
                });
            });
        }

        /// <summary>
        /// Write every row of the shown table, or of the whole view, to a path: JSON when the name ends in .json, else CSV.
        /// </summary>
        /// <param name="path">Path.</param>
        /// <returns>The background task.</returns>
        public Task ExportTo(string path)
        {
            InsightViewEnum view = Section?.Report.View ?? Views[0];
            InsightsQuery query = Query();
            query.Table = Section?.Table.Id;
            ArmadaClient client = Context.Client;
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return ScreenOps.Run(Context, () => client.Insights.ExportAsync(view, query), report => Saved(path, DataExport.Json(report)), "Export JSON");
            return ScreenOps.Run(Context, () => client.Insights.ExportCsvAsync(view, query), csv => Saved(path, csv ?? ""), "Export CSV");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override int MinimumFill
        {
            get { return _Short ? 2 : 4; }
        }

        /// <inheritdoc />
        protected override void BeforeRender(int width, int height)
        {
            // On a short screen the chart is lower, and the summary keeps its rows instead of a chart.
            _Short = height < _TallHeight;
            TimeChart.Visible = _HasTimeChart && (!_Short || Section != null);
            _Header.Subtitle = Reports.Count > 0 ? InsightRange.Describe(Context, Reports[0]) : "";
        }

        #endregion

        #region Private-Methods

        private static string Read(RouteMatch route, string key)
        {
            return route.Query.TryGetValue(key, out string? value) && !String.IsNullOrWhiteSpace(value) ? value.Trim() : "";
        }

        private InsightsQuery Query()
        {
            return new InsightsQuery
            {
                Range = RangeField.Value, Limit = _RowLimit, SubtreeId = SubtreeId.Length > 0 ? SubtreeId : null, EmployeeId = EmployeeId.Length > 0 ? EmployeeId : null,
                ViewerTimeZone = TimeZoneInfo.Local.HasIanaId ? TimeZoneInfo.Local.Id : null
            };
        }

        private void Accept(List<InsightsReport> reports)
        {
            Reports = reports;
            List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>(Summary, T("Summary")) };
            options.AddRange(Sections().Select(s => new SelectOption<string>(s.Key, T(s.Table.Title))));
            SectionField.Options = options;
            SectionField.SetValue(options.Any(o => o.Value == _Wanted) ? _Wanted : Summary);
            ShowSection();
        }

        private void ShowSection()
        {
            InsightSection? section = Section;
            // The summary says how much, and the first table over time says when: they belong together.
            InsightSection? drawn = section ?? Sections().FirstOrDefault(s => s.Chart.Form == InsightFormEnum.Trend) ?? Sections().FirstOrDefault(s => s.OverTime);
            bool time = ShowCharts && drawn != null && drawn.OverTime && drawn.Table.Rows.Count > 0;
            bool heat = ShowCharts && section != null && section.Chart.Form == InsightFormEnum.Heatmap;
            if (time) InsightTimeChart.Fill(Context, TimeChart, drawn!);
            if (heat) Heatmap.SetData(section!.Table.Rows, section.Chart.Measure);
            _HasTimeChart = time;
            TimeChart.Visible = time;
            Heatmap.Visible = heat;

            Grid.Columns.Clear();
            List<InsightRow> rows = section == null ? SummaryRows() : section.Table.Rows;
            if (heat || (section != null && section.Chart.Form == InsightFormEnum.Heatmap)) rows = rows.Where(r => r.Values.Values.Any(v => v.Value > 0)).ToList();
            if (section != null && section.OverTime) rows = rows.OrderByDescending(r => r.Bucket ?? r.Key, StringComparer.Ordinal).ToList();
            foreach (GridColumn<InsightRow> column in section == null ? InsightColumns.Summary(Context) : InsightColumns.For(Context, section, ShowCharts)) Grid.AddColumn(column);
            Grid.EmptyText = section?.Table.Note is { Length: > 0 } reason ? InsightText.Note(Context.Loc, reason) : "Nothing happened in this range.";
            if (Reports.Count > 0)
            {
                Grid.SetLocalRows(rows);
                if (rows.Count > 0) Grid.MoveCursor(0);
            }

            ShowNote();
        }

        private List<InsightRow> SummaryRows()
        {
            List<InsightRow> rows = new List<InsightRow>();
            foreach (InsightsReport report in Reports)
            {
                foreach (KeyValuePair<string, InsightValue> value in report.Values)
                {
                    InsightComparison? comparison = report.Comparisons.FirstOrDefault(c => c.DefinitionId == value.Key);
                    InsightRow row = new InsightRow { Key = value.Key, Group = comparison?.Verdict.ToString() };
                    row.Values[InsightColumns.Now] = value.Value;
                    if (comparison?.Before != null) row.Values[InsightColumns.Before] = comparison.Before;
                    rows.Add(row);
                }
            }

            return rows;
        }

        private void ShowNote()
        {
            List<string> notes = new List<string>();
            if (SubtreeId.Length > 0) notes.Add(Context.Loc.T("Only {{name}} and the team below.", LocalizationArgs.Of("name", Context.Names.Employee(SubtreeId))));
            if (EmployeeId.Length > 0) notes.Add(Context.Loc.T("Only {{name}}.", LocalizationArgs.Of("name", Context.Names.Employee(EmployeeId))));
            InsightSection? section = Section;
            if (section != null && section.Table.Rows.Count > 0 && !String.IsNullOrEmpty(section.Table.Note) && section.Table.Note != "Hours are those of " + section.Report.TimeZone + ".") notes.Add(InsightText.Note(Context.Loc, section.Table.Note));
            if (section != null && section.Table.Dropped > 0) notes.Add(Context.Loc.T("{{count}} more rows are in the export.", LocalizationArgs.Of("count", section.Table.Dropped)));
            if (Reports.Count > 0) notes.AddRange(Reports[0].Notes.Select(n => InsightText.Note(Context.Loc, n)));
            _Note.Text = String.Join(" ", notes);
        }

        private void Step(int by)
        {
            int at = SectionField.Options.ToList().FindIndex(o => o.Value == SectionField.Value);
            int count = SectionField.Options.Count;
            if (count > 1) SectionField.Choose(SectionField.Options[(at + by + count) % count]);
        }

        private string? RowEmployee()
        {
            InsightRow? row = Section == null ? null : Grid.Current;
            if (row == null) return null;
            string id = Section!.Table.Id == "retunes" ? row.Group ?? "" : row.Key;
            return id.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal) ? id : null;
        }

        private void Limit(string? employeeId)
        {
            SubtreeId = employeeId ?? "";
            EmployeeId = "";
            Remember();
            ShowNote();
            Load();
        }

        private void Open(InsightRow row)
        {
            InsightSection? section = Section;
            if (section?.Table.Id == "retunes" && !String.IsNullOrEmpty(row.Group))
            {
                RevisionEffects.Show(Context, row.Group!, RevisionEffects.NumberOf(row.Name));
                return;
            }

            string? record = section == null ? null : InsightLinks.Record(section.Table.Id, row);
            if (record != null) Context.Navigate(record);
            else ShowValues();
        }

        private void ShowValues()
        {
            string? text = RowText();
            if (text != null) ScreenOps.ShowText(Context, "All values", text);
        }

        private void ShowMeaning()
        {
            List<string> ids = Section?.Table.Columns ?? Reports.SelectMany(r => r.Values.Keys).ToList();
            List<string> parts = ids.Select(InsightText.Definition).Where(d => d != null).Select(d => T(d!.Name) + "\n" + T(d.Text)).ToList();
            if (parts.Count > 0) ScreenOps.ShowText(Context, "What these values mean", String.Join("\n\n", parts));
        }

        private void Saved(string path, string text)
        {
            string written = Context.External.SaveText(path, text);
            ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Exported to {{path}}.", LocalizationArgs.Of("path", written));
        }

        private void Export(string title, string extension)
        {
            string name = "armada-insights-" + (Section?.Key ?? Views[0].ToString()).Replace('/', '-').ToLowerInvariant() + extension;
            PathPrompt.AskSave(Context, title, name, path => ExportTo(path));
        }

        // Back, Forward and a copied route come back to the same range, table and team.
        private void Remember()
        {
            RouteMatch? current = Context.Router.Current;
            if (current == null || current.Route != Route.Route) return;
            Dictionary<string, string> query = new Dictionary<string, string>(current.Query, StringComparer.Ordinal);
            Set(query, "range", RangeField.Value == InsightRange.All[0].Key ? null : RangeField.Value);
            Set(query, "show", _Wanted == Summary ? null : _Wanted);
            Set(query, "subtreeId", SubtreeId);
            Set(query, "employeeId", EmployeeId);
            Context.Router.ReplaceQuietly(current.Path + RouteMatch.BuildQuery(query));
        }

        private static void Set(Dictionary<string, string> query, string key, string? value)
        {
            if (String.IsNullOrEmpty(value)) query.Remove(key);
            else query[key] = value;
        }

        #endregion
    }
}
