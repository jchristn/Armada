namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Reports: what employees wrote to those above them, the daily briefs among them. <c>kind</c> and
    /// <c>employee</c> in the address narrow the list. Not thread-safe; use on the UI thread.
    /// </summary>
    public class ReportsScreen : GridScreen<Report>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Kind filter.
        /// </summary>
        public SelectField<string> KindFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Health filter.
        /// </summary>
        public SelectField<string> HealthFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Employee filter, by name or id.
        /// </summary>
        public InputField EmployeeFilter { get; } = new InputField { Placeholder = "Name or ID" };

        #endregion

        #region Private-Members

        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public ReportsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Reports", "What employees tell those above them, and the briefs they write for you.", "reports", r => r.Id)
        {
            Header.AddButton("Newest brief", OpenBrief, "b");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Fill(KindFilter, "Kind", Enum.GetValues<ReportKindEnum>(), ReportText.Kind);
            Fill(HealthFilter, "How things are", Enum.GetValues<ReportHealthEnum>(), ReportText.Health);
            if (route.Query.TryGetValue("kind", out string? kind) && Enum.TryParse(kind, true, out ReportKindEnum known)) KindFilter.SetValue(known.ToString());
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            foreach (SelectField<string> field in new[] { KindFilter, HealthFilter }) field.ValueChanged += (s, e) => Again();
            EmployeeFilter.ValueChanged += (s, e) => Again();
            Filters.Add("Kind", KindFilter, 16);
            Filters.Add("How things are", HealthFilter, 12);
            Filters.Add("Employee", EmployeeFilter, 16);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<Report>("title", "Title", r => r.Title) { Weight = 5, MinWidth = 20, Primary = true, Style = (r, t) => t.Link });
            Grid.AddColumn(new GridColumn<Report>("health", "How things are", r => Context.Loc.T(ReportText.Health(r.Health))) { Width = 14, Style = (r, t) => ReportText.Status(r.Health).Length == 0 ? t.Muted : StatusBadge.Style(ReportText.Status(r.Health), t) });
            Grid.AddColumn(new GridColumn<Report>("kind", "Kind", r => Context.Loc.T(ReportText.Kind(r.Kind))) { Width = 15 });
            Grid.AddColumn(new GridColumn<Report>("from", "From", r => r.EmployeeName ?? Context.Names.Employee(r.EmployeeId) ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<Report>("filed", "Filed", r => ScreenOps.Relative(Context, r.CreatedUtc)) { Width = 9, Style = (r, t) => t.Muted });
            Grid.EmptyText = "No report yet. Employees file them as they work, and an executive with a daily standing order writes you a brief.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open the newest brief.
        /// </summary>
        public void OpenBrief()
        {
            ScreenOps.Run(Context, () => Context.Client.Reports.EnumerateAsync(new ReportEnumerateRequest { Kind = ReportKindEnum.Brief, MaxResults = 1 }), page =>
            {
                Report? brief = page?.Objects.FirstOrDefault();
                if (brief != null) Context.Navigate(TabLinks.Report(brief.Id));
                else ScreenOps.Toast(Context, NotificationSeverityEnum.Info, "Nobody wrote a brief yet.");
            }, "The list could not be loaded.");
        }

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.ReportFiled, Refresh);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _Changes?.Dispose();
            _Changes = null;
            base.OnDeactivated();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".brief", "Newest brief", OpenBrief, null, "b") };
        }

        /// <inheritdoc />
        protected override void OnActivate(Report row)
        {
            Context.Navigate(TabLinks.Report(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Report row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter"),
                new ActionMenuItem("Open Employee", () => Context.Navigate("/employees/" + Uri.EscapeDataString(row.EmployeeId)))
            };
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Report row)
        {
            return Context.Loc.T("Report") + ": " + row.Title;
        }

        #endregion

        #region Private-Methods

        private void Fill<T>(SelectField<string> field, string title, T[] values, Func<T, string> label) where T : struct, Enum
        {
            field.ModalHost = Context.Modals;
            field.PickerTitle = title;
            field.Options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("All")) };
            foreach (T value in values) field.Options.Add(new SelectOption<string>(value.ToString(), Context.Loc.T(label(value))));
            field.SetValue("");
        }

        private async Task<GridPage<Report>> LoadAsync(GridQuery query, CancellationToken token)
        {
            ReportEnumerateRequest request = new ReportEnumerateRequest
            {
                Kind = String.IsNullOrEmpty(KindFilter.Value) ? null : Enum.Parse<ReportKindEnum>(KindFilter.Value),
                Health = String.IsNullOrEmpty(HealthFilter.Value) ? null : Enum.Parse<ReportHealthEnum>(HealthFilter.Value),
                EmployeeId = String.IsNullOrWhiteSpace(EmployeeFilter.Value) ? null : Context.Names.EmployeeId(EmployeeFilter.Value)
            };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Report>? page = await Context.Client.Reports.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<Report>() : new GridPage<Report>(page.Objects, page.TotalRecords);
        }

        // A filter changed: page one with the new answer.
        private void Again()
        {
            if (Grid.PageNumber == 1) Grid.Reload();
            else Grid.GoToPage(1);
        }

        #endregion
    }
}
