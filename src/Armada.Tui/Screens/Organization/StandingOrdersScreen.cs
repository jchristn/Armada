namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Organization, Standing Orders: what employees look after by themselves, when each looks next and what it found last.
    /// <c>employee</c> in the address narrows the list to one employee. Not thread-safe; use on the UI thread.
    /// </summary>
    public class StandingOrdersScreen : GridScreen<StandingOrder>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// State filter.
        /// </summary>
        public SelectField<string> StateFilter { get; } = new SelectField<string>();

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
        public StandingOrdersScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Standing Orders", "What employees look after by themselves, and when they look next.", "standing-orders", o => o.Id)
        {
            Header.AddButton("New standing order", OnCreate, "n");
            Header.AddButton("Wakes", () => Context.Navigate(TabLinks.WakesPath), "w");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            StateFilter.ModalHost = context.Modals;
            StateFilter.PickerTitle = "State";
            StateFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("All")) };
            StateFilter.Options.AddRange(Enum.GetValues<StandingOrderStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(s.ToString()))));
            StateFilter.SetValue("");
            StateFilter.ValueChanged += (s, e) => Again();
            EmployeeFilter.ValueChanged += (s, e) => Again();
            Filters.Add("State", StateFilter, 12);
            Filters.Add("Employee", EmployeeFilter, 18);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<StandingOrder>("title", "Standing order", o => o.Definition.Title) { Weight = 4, MinWidth = 18, Primary = true, Style = (o, t) => t.Link });
            Grid.AddColumn(new GridColumn<StandingOrder>("employee", "Employee", o => o.EmployeeName ?? Context.Names.Employee(o.EmployeeId) ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<StandingOrder>("state", "State", o => Context.Loc.T(WakeText.State(o))) { Width = 12, Style = (o, t) => o.IsHeld || o.State == StandingOrderStateEnum.Frozen ? t.Warning : o.State == StandingOrderStateEnum.Active ? t.Text : t.Muted });
            Grid.AddColumn(new GridColumn<StandingOrder>("next", "Next wake", o => Next(o)) { Width = 14 });
            Grid.AddColumn(new GridColumn<StandingOrder>("last", "Last found", o => o.LastWakeUtc.HasValue ? Context.Loc.T(WakeText.Outcome(o.LastOutcome)) : Context.Loc.T("Never")) { Width = 15, Style = (o, t) => WakeText.Status(o.LastOutcome).Length == 0 ? t.Muted : StatusBadge.Style(WakeText.Status(o.LastOutcome), t) });
            Grid.AddColumn(new GridColumn<StandingOrder>("lastUtc", "Last wake", o => o.LastWakeUtc.HasValue ? ScreenOps.Relative(Context, o.LastWakeUtc) : "-") { Width = 10, Style = (o, t) => t.Muted, DefaultVisible = false });
            Grid.AddColumn(new GridColumn<StandingOrder>("interval", "When it wakes", o => o.Definition.Schedule == StandingOrderScheduleEnum.Cron ? WakeText.Schedule(Context.Loc, o.Definition, 0, 0) : Context.Loc.T("Every {{time}}", LocalizationArgs.Of("time", WakeText.Length(Context.Loc, o.CurrentIntervalMinutes)))) { Width = 24, DefaultVisible = false });
            Grid.EmptyText = "No standing order yet. Press n to let an employee look after something by itself, such as the nightly build.";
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
        protected override void OnActivate(StandingOrder row)
        {
            Context.Navigate(TabLinks.StandingOrder(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(StandingOrder row)
        {
            StandingOrderDialogs dialogs = new StandingOrderDialogs(Context);
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter"),
                new ActionMenuItem("Edit", () => dialogs.Open(row, _ => Refresh()), "e")
            };
            if (CanWake(row)) items.Add(new ActionMenuItem("Wake now", () => dialogs.Wake(row, Refresh), "k"));
            items.Add(CanResume(row) ? new ActionMenuItem(row.State == StandingOrderStateEnum.Draft ? "Start" : "Let it go on", () => dialogs.Resume(row, Refresh), "p") : new ActionMenuItem("Pause", () => dialogs.Pause(row, Refresh), "p"));
            items.Add(new ActionMenuItem("Open Employee", () => Context.Navigate("/employees/" + Uri.EscapeDataString(row.EmployeeId))));
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(StandingOrder row)
        {
            return Context.Loc.T("Standing order") + ": " + row.Definition.Title;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            new StandingOrderDialogs(Context).Open(null, order => Context.Navigate(TabLinks.StandingOrder(order.Id)), Context.Names.EmployeeId(EmployeeFilter.Value));
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".edit", "Edit", () => { if (Grid.Current != null) new StandingOrderDialogs(Context).Open(Grid.Current, _ => Refresh()); }, () => Grid.Current != null, "e"),
                Command(ScreenKey + ".wake", "Wake now", () => { if (Grid.Current != null) new StandingOrderDialogs(Context).Wake(Grid.Current, Refresh); }, () => Grid.Current != null && CanWake(Grid.Current), "k"),
                Command(ScreenKey + ".pause", "Pause or let it go on", PauseOrResume, () => Grid.Current != null, "p"),
                Command(ScreenKey + ".wakes", "Wakes", () => Context.Navigate(TabLinks.WakesPath), null, "w")
            };
        }

        #endregion

        #region Internal-Methods

        internal static bool CanResume(StandingOrder order)
        {
            return order.IsHeld || order.State == StandingOrderStateEnum.Draft || order.State == StandingOrderStateEnum.Paused;
        }

        internal static bool CanWake(StandingOrder order)
        {
            return order.State == StandingOrderStateEnum.Active;
        }

        #endregion

        #region Private-Methods

        private void PauseOrResume()
        {
            StandingOrder? order = Grid.Current;
            if (order == null) return;
            if (CanResume(order)) new StandingOrderDialogs(Context).Resume(order, Refresh);
            else new StandingOrderDialogs(Context).Pause(order, Refresh);
        }

        private string Next(StandingOrder order)
        {
            return order.State == StandingOrderStateEnum.Active && !order.IsHeld ? WakeText.Until(Context, order.NextDueUtc) : "-";
        }

        private async Task<GridPage<StandingOrder>> LoadAsync(GridQuery query, CancellationToken token)
        {
            StandingOrderEnumerateRequest request = new StandingOrderEnumerateRequest();
            request.CopyPagingFrom(query.Paging);
            request.EmployeeId = String.IsNullOrWhiteSpace(EmployeeFilter.Value) ? null : Context.Names.EmployeeId(EmployeeFilter.Value);
            request.Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value;
            EnumerationResult<StandingOrder>? page = await Context.Client.StandingOrders.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<StandingOrder>() : new GridPage<StandingOrder>(page.Objects, page.TotalRecords);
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
