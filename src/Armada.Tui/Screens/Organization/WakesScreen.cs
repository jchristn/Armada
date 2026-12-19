namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Wakes: every time an employee woke by itself, why, and what it found. <c>employee</c>, <c>order</c>
    /// and <c>outcome</c> in the address narrow the list. Not thread-safe; use on the UI thread.
    /// </summary>
    public class WakesScreen : GridScreen<Wake>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Outcome filter.
        /// </summary>
        public SelectField<string> OutcomeFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Source filter.
        /// </summary>
        public SelectField<string> SourceFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Employee filter, by name or id.
        /// </summary>
        public InputField EmployeeFilter { get; } = new InputField { Placeholder = "Name or ID" };

        #endregion

        #region Private-Members

        private readonly string? _OrderId;
        private Dictionary<string, string> _Titles = new Dictionary<string, string>(StringComparer.Ordinal);
        private bool _TitlesRead = false;
        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public WakesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Wakes", "Every time an employee woke by itself, why, and what it found.", "wakes", w => w.Id)
        {
            Header.AddButton("Standing Orders", () => Context.Navigate(TabLinks.StandingOrdersPath), "o");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            route.Query.TryGetValue("order", out _OrderId);
            Fill(OutcomeFilter, "Found", Enum.GetValues<WakeOutcomeEnum>(), o => WakeText.Outcome(o));
            if (route.Query.TryGetValue("outcome", out string? outcome) && Enum.TryParse(outcome, true, out WakeOutcomeEnum known)) OutcomeFilter.SetValue(known.ToString());
            Fill(SourceFilter, "Why it woke", Enum.GetValues<WakeSourceEnum>(), WakeText.Source);
            foreach (SelectField<string> field in new[] { OutcomeFilter, SourceFilter }) field.ValueChanged += (s, e) => Again();
            EmployeeFilter.ValueChanged += (s, e) => Again();
            Filters.Add("Found", OutcomeFilter, 16);
            Filters.Add("Why it woke", SourceFilter, 18);
            Filters.Add("Employee", EmployeeFilter, 16);
            AddFixed(Filters, w => Filters.HeightFor(w));
            WakeColumns.Add(Grid, context);
            Grid.AddColumn(new GridColumn<Wake>("order", "Standing order", w => w.IsOnce ? context.Loc.T(OneTimeWakeText.Title(w)) : _Titles.TryGetValue(w.StandingOrderId, out string? title) ? title : w.StandingOrderId) { Weight = 3, MinWidth = 14, Style = (w, t) => t.Link });
            Grid.AddColumn(new GridColumn<Wake>("employee", "Employee", w => context.Names.Employee(w.EmployeeId) ?? "-") { Weight = 2, MinWidth = 12, DefaultVisible = false });
            Grid.EmptyText = "Nobody woke yet. An employee wakes by itself once it has a standing order.";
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
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.WakeChanged, Refresh);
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
            return new List<ArmadaCommand> { Command(ScreenKey + ".orders", "Standing Orders", () => Context.Navigate(TabLinks.StandingOrdersPath), null, "o") };
        }

        /// <inheritdoc />
        protected override void OnActivate(Wake row)
        {
            Context.Navigate(TabLinks.Wake(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Wake row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter")
            };
            if (!row.IsOnce) items.Add(new ActionMenuItem("Open the standing order", () => Context.Navigate(TabLinks.StandingOrder(row.StandingOrderId))));
            if (row.State == WakeStateEnum.Waiting && !row.IsListening) items.Add(new ActionMenuItem("Cancel the wake", () => new OneTimeWakeDialogs(Context).Cancel(row, Refresh)));
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(Wake row)
        {
            return Context.Loc.T("Wake") + ": " + row.Id;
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

        private async Task<GridPage<Wake>> LoadAsync(GridQuery query, CancellationToken token)
        {
            WakeEnumerateRequest request = new WakeEnumerateRequest();
            request.CopyPagingFrom(query.Paging);
            request.Outcome = String.IsNullOrEmpty(OutcomeFilter.Value) ? null : Enum.Parse<WakeOutcomeEnum>(OutcomeFilter.Value);
            request.Source = String.IsNullOrEmpty(SourceFilter.Value) ? null : Enum.Parse<WakeSourceEnum>(SourceFilter.Value);
            request.EmployeeId = String.IsNullOrWhiteSpace(EmployeeFilter.Value) ? null : Context.Names.EmployeeId(EmployeeFilter.Value);
            request.StandingOrderId = _OrderId;
            EnumerationResult<Wake>? page = await Context.Client.Wakes.EnumerateAsync(request, token).ConfigureAwait(false);
            if (page == null) return new GridPage<Wake>();
            if (!_TitlesRead || page.Objects.Exists(w => !w.IsOnce && !_Titles.ContainsKey(w.StandingOrderId)))
            {
                _Titles = await StandingOrderLookups.TitlesAsync(Context.Client, token).ConfigureAwait(false);
                _TitlesRead = true;
            }

            return new GridPage<Wake>(page.Objects, page.TotalRecords);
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
