namespace Armada.Tui.Screens.Guards
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Socket;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Guards, Limits reached: every time a guard stopped something, in one sentence each, with the chain of work
    /// that led to it. UI-thread only.
    /// </summary>
    public class GuardTripsScreen : GridScreen<GuardEvent>
    {
        #region Public-Members

        /// <summary>
        /// Filters above the grid.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Guard filter.
        /// </summary>
        public SelectField<string> GuardFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Employee filter: a name or an id.
        /// </summary>
        public InputField EmployeeFilter { get; } = new InputField();

        /// <summary>
        /// Lineage filter.
        /// </summary>
        public InputField LineageFilter { get; } = new InputField();

        #endregion

        #region Private-Members

        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public GuardTripsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Limits reached", "What was stopped at a limit, and what led to it.", "guard-events", e => e.Id)
        {
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            GuardFilter.ModalHost = context.Modals;
            GuardFilter.PickerTitle = "What is limited";
            GuardFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("All")) }
                .Concat(Enum.GetValues<GuardEnum>().Select(g => new SelectOption<string>(g.ToString(), context.Loc.T(GuardText.Name(g))))).ToList();
            GuardFilter.SetValue(route.Query.TryGetValue("guard", out string? guard) && Enum.TryParse(guard, out GuardEnum _) ? guard : "");
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            if (route.Query.TryGetValue("lineage", out string? lineage)) LineageFilter.Value = lineage;
            EmployeeFilter.Placeholder = "Name or ID";
            LineageFilter.Placeholder = "lin_...";
            Filters.Add("What is limited", GuardFilter, 32);
            Filters.Add("Employee", EmployeeFilter, 14);
            Filters.Add("Lineage", LineageFilter, 14);
            GuardFilter.ValueChanged += (s, e) => Search();
            Filters.Applied += (s, e) => Search();
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<GuardEvent>("what", "What happened", e => GuardText.Trip(Context.Loc, e.Guard, e.Used, e.Limit)) { Weight = 6, MinWidth = 26, Primary = true, Style = (e, t) => t.Link });
            Grid.AddColumn(new GridColumn<GuardEvent>("action", "What was done", e => Context.Loc.T(GuardText.Action(e.Action))) { Weight = 4, MinWidth = 18 });
            Grid.AddColumn(new GridColumn<GuardEvent>("employee", "Employee", e => Context.Names.Employee(e.EmployeeId) ?? "-") { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<GuardEvent>("createdUtc", "When", e => ScreenOps.Relative(Context, e.CreatedUtc)) { Width = 9, Style = (e, t) => t.Muted });
            Grid.EmptyText = "No limit was reached.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.GuardTripped, Refresh);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _Changes?.Dispose();
            _Changes = null;
            base.OnDeactivated();
        }

        /// <summary>
        /// Show a trip: the sentence, what was done, the server's own words, and the chain of work that led to it.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="trip">Trip.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Show(TuiContext context, GuardEvent trip)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(trip);
            StringBuilder text = new StringBuilder();
            text.Append(GuardText.Trip(context.Loc, trip.Guard, trip.Used, trip.Limit)).Append('\n');
            text.Append(context.Loc.T(GuardText.Help(trip.Guard))).Append('\n');
            text.Append(context.Loc.T("What was done")).Append(": ").Append(context.Loc.T(GuardText.Action(trip.Action))).Append('\n');
            text.Append(context.Loc.T("When")).Append(": ").Append(ScreenOps.DateTimeText(context, trip.CreatedUtc)).Append('\n');
            if (!String.IsNullOrEmpty(trip.EmployeeId)) text.Append(context.Loc.T("Employee")).Append(": ").Append(context.Names.Employee(trip.EmployeeId)).Append('\n');
            if (!String.IsNullOrEmpty(trip.OtherEmployeeId)) text.Append(context.Loc.T("And")).Append(": ").Append(context.Names.Employee(trip.OtherEmployeeId)).Append('\n');
            if (!String.IsNullOrEmpty(trip.LineageId)) text.Append(context.Loc.T("Lineage")).Append(": ").Append(trip.LineageId).Append('\n');
            if (!String.IsNullOrEmpty(trip.Detail)) text.Append('\n').Append(context.Loc.T("In the server's words")).Append(":\n").Append(trip.Detail).Append('\n');
            if (trip.Chain.Count > 0) text.Append('\n').Append(context.Loc.T("What led to it, the start first")).Append(":\n");
            foreach (GuardAct act in trip.Chain)
            {
                text.Append("- ").Append(context.Loc.T(act.Kind == GuardActKindEnum.Turn ? "Answer" : act.Kind.ToString())).Append(": ")
                    .Append(LongText.Start(String.IsNullOrEmpty(act.Title) ? act.Id : act.Title, 120));
                if (!String.IsNullOrEmpty(act.EmployeeId)) text.Append(", ").Append(context.Names.Employee(act.EmployeeId));
                if (act.Hop.HasValue) text.Append(" (").Append(context.Loc.T("hop {{count}}", LocalizationArgs.Of("count", act.Hop.Value))).Append(')');
                text.Append('\n');
            }

            ScreenOps.ShowText(context, context.Loc.T(GuardText.Name(trip.Guard)), text.ToString().TrimEnd());
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(GuardEvent row)
        {
            Show(Context, row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(GuardEvent row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Explain", () => OnActivate(row), "Enter") };
            if (!String.IsNullOrEmpty(row.LineageId)) items.Add(new ActionMenuItem("Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(row.LineageId))));
            if (!String.IsNullOrEmpty(row.EmployeeId)) items.Add(new ActionMenuItem("Open Employee", () => Context.Navigate("/employees/" + Uri.EscapeDataString(row.EmployeeId))));
            if (!String.IsNullOrEmpty(row.EscalationId)) items.Add(new ActionMenuItem("Open Escalation", () => Context.Navigate(row.EscalationId.StartsWith(Constants.FindingIdPrefix, StringComparison.Ordinal) ? FeedbackLinks.Finding(row.EscalationId) : FeedbackLinks.Escalation(row.EscalationId))));
            if (!String.IsNullOrEmpty(row.FreezeId)) items.Add(new ActionMenuItem("Freezes", () => Context.Navigate(TabLinks.FreezesPath)));
            return items.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(GuardEvent row)
        {
            return Context.Loc.T("Limit") + ": " + row.Id;
        }

        #endregion

        #region Private-Methods

        private void Search()
        {
            if (Grid.PageNumber == 1) Grid.Reload();
            else Grid.GoToPage(1);
        }

        private async Task<GridPage<GuardEvent>> LoadAsync(GridQuery query, CancellationToken token)
        {
            GuardEventEnumerateRequest request = new GuardEventEnumerateRequest
            {
                Guard = String.IsNullOrEmpty(GuardFilter.Value) ? null : Enum.Parse<GuardEnum>(GuardFilter.Value),
                EmployeeId = Context.Names.EmployeeId(EmployeeFilter.Value),
                LineageId = String.IsNullOrWhiteSpace(LineageFilter.Value) ? null : LineageFilter.Value.Trim()
            };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<GuardEvent>? page = await Context.Client.Guards.EnumerateEventsAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<GuardEvent>() : new GridPage<GuardEvent>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
