namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;
    using TUIKit.Widgets;

    /// <summary>
    /// One standing order (<c>/standing-orders/{id}</c>): when it looks next and why, what it asks for, how often it woke
    /// and what it found, and its revisions. Not thread-safe; use on the UI thread.
    /// </summary>
    public class StandingOrderScreen : EntityDetailScreen<StandingOrderDetail>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Standing order"; }
        }

        /// <summary>
        /// What the order asks for and what it does next.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// How often it woke.
        /// </summary>
        public WakeIntervalChart Chart { get; } = new WakeIntervalChart();

        /// <summary>
        /// Its wakes, newest first.
        /// </summary>
        public ArmadaGrid<Wake> Wakes { get; } = new ArmadaGrid<Wake>(w => w.Id);

        /// <summary>
        /// Its revisions.
        /// </summary>
        public StandingOrderRevisionsPanel Revisions { get; }

        #endregion

        #region Private-Members

        private readonly StackPanel _WakesPanel = new StackPanel();
        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public StandingOrderScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Revisions = new StandingOrderRevisionsPanel(context);
            Wakes.Dispatcher = context.Dispatcher;
            Wakes.ModalHost = context.Modals;
            Wakes.MultiSelect = false;
            Wakes.EmptyText = "It has not woken yet.";
            WakeColumns.Add(Wakes, context);
            Wakes.Activated += (s, w) => { if (Wakes.Current != null) context.Navigate(TabLinks.Wake(Wakes.Current.Id)); };
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.WakeChanged, Reload);
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            ArgumentNullException.ThrowIfNull(surface);
            // On a small screen the drawing gives up two rows to the list, which says what happened.
            _WakesPanel.SetHeight(Chart, surface.Size.Height < 28 ? WakeIntervalChart.Rows - 2 : WakeIntervalChart.Rows);
            base.Render(surface);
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
        protected override int MaxActionLines(int height)
        {
            return height < 24 ? 1 : base.MaxActionLines(height);
        }

        /// <inheritdoc />
        protected override Task<StandingOrderDetail?> FetchAsync(CancellationToken token)
        {
            return Context.Client.StandingOrders.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
            _WakesPanel.Add(Chart, WakeIntervalChart.Rows);
            _WakesPanel.Add(Wakes);
            AddPanel("wakes", "Wakes", _WakesPanel);
            AddPanel("revisions", "Revisions", Revisions.Grid);
            if (Route.Query.TryGetValue("tab", out string? tab)) ShowPanel(tab);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("edit", "Edit", () => Dialogs().Open(Entity!.Order, _ => Reload()), () => Entity != null, "e");
            AddAction("start", "Start", () => Dialogs().Resume(Entity!.Order, Reload), () => Entity?.Order.State == StandingOrderStateEnum.Draft, "p");
            AddAction("resume", "Let it go on", () => Dialogs().Resume(Entity!.Order, Reload), () => Entity != null && Entity.Order.State != StandingOrderStateEnum.Draft && StandingOrdersScreen.CanResume(Entity.Order), "p");
            AddAction("pause", "Pause", () => Dialogs().Pause(Entity!.Order, Reload), () => Entity != null && !StandingOrdersScreen.CanResume(Entity.Order), "p");
            AddAction("wake", "Wake now", () => Dialogs().Wake(Entity!.Order, Reload), () => Entity != null && StandingOrdersScreen.CanWake(Entity.Order) && Entity.OpenWake == null, "k");
            AddAction("all-wakes", "All wakes", () => Context.Navigate(TabLinks.Wakes(Entity!.Order.Id)), () => Entity != null && ActivePanel == "wakes", "a");
            AddAction("compare", "What changed", Revisions.Compare, () => ActivePanel == "revisions" && Revisions.Grid.Current != null, "d");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(StandingOrderDetail entity)
        {
            return entity.Order.Definition.Title;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(StandingOrderDetail entity)
        {
            return new[] { WakeText.State(entity.Order) };
        }

        /// <inheritdoc />
        protected override void Populate(StandingOrderDetail detail)
        {
            StandingOrder order = detail.Order;
            StandingOrderDefinition asked = order.Definition;
            Overview.Reset();
            Next(detail);
            Overview.Row("When it wakes", WakeText.Schedule(Context.Loc, asked, detail.MinIntervalMinutes, detail.MaxIntervalMinutes));
            if (order.LastWakeUtc.HasValue)
                Overview.Link("Last wake", T(WakeText.Outcome(order.LastOutcome)) + ", " + EntityUi.When(Context, order.LastWakeUtc), String.IsNullOrEmpty(order.LastWakeId) ? null : () => Context.Navigate(TabLinks.Wake(order.LastWakeId)));
            if (order.ConsecutiveFailures > 0) Overview.Row("", Context.Loc.T("{count, plural, one {It failed the last time.} other {It failed # times in a row.}} Three in a row pause it.", LocalizationArgs.Of("count", order.ConsecutiveFailures)), t => t.Warning);
            Overview.Section("What it asks for");
            Overview.Row("Keeps an eye on", asked.Objective);
            if (!String.IsNullOrEmpty(asked.Healthy)) Overview.Row("What good looks like", asked.Healthy);
            if (!String.IsNullOrEmpty(asked.MayDo)) Overview.Row("What it may do about it", asked.MayDo);
            if (!String.IsNullOrEmpty(asked.EscalateTo)) Overview.Row("When it comes to you", asked.EscalateTo);
            if (asked.Action == StandingOrderActionEnum.Dispatch)
            {
                Overview.Row("What happens", T("Sends work to a vessel"));
                if (!String.IsNullOrEmpty(asked.VesselId)) Overview.Link("Vessel", asked.VesselId, () => Context.Navigate("/vessels/" + Uri.EscapeDataString(asked.VesselId)));
                string worker = WorkerChoice.Of(asked.Pipeline, asked.WorkEmployeeId, asked.WorkDuty).Text(T, Context.Names.Employee);
                Overview.Row(String.IsNullOrEmpty(asked.Pipeline) ? "Who does the work" : "Pipeline", worker.Length == 0 ? T("The default pipeline of the vessel") : worker);
                if (!String.IsNullOrEmpty(asked.Instructions)) Overview.Row("Instructions", asked.Instructions);
            }

            Overview.Row("After the server was down", T(asked.CatchUp == WakeCatchUpEnum.RunOnce ? "Wakes once for what it missed" : "Waits for the next time"));
            Overview.Section("Who is behind it");
            Overview.Link("Employee", detail.EmployeeName ?? Context.Names.Employee(order.EmployeeId) ?? order.EmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(order.EmployeeId)));
            Overview.Row("Asked for by", Context.Names.Employee(order.CreatedByEmployeeId) ?? Context.Names.Person(order.RequestedByUserId) ?? "Armada");
            Overview.Row("Created", EntityUi.Date(Context, order.CreatedUtc));
            Overview.Row("ID", order.Id, t => t.Code);
            Chart.SetData(detail.RecentWakes, detail.MinIntervalMinutes, detail.MaxIntervalMinutes);
            Wakes.SetLocalRows(detail.RecentWakes);
            Revisions.Show(order.Id);
        }

        #endregion

        #region Private-Methods

        private StandingOrderDialogs Dialogs()
        {
            return new StandingOrderDialogs(Context);
        }

        // The first line answers "why is it not waking" as well as "when does it wake".
        private void Next(StandingOrderDetail detail)
        {
            StandingOrder order = detail.Order;
            Wake? open = detail.OpenWake;
            if (open != null) Overview.Link("Now", T("Awake now") + ", " + T(WakeText.Source(open.Source)), () => Context.Navigate(TabLinks.Wake(open.Id)));
            if (order.State == StandingOrderStateEnum.Draft) Overview.Row("Next wake", T("None: this is a draft. Press p to start it."), t => t.Warning);
            else if (order.State == StandingOrderStateEnum.Paused)
            {
                Overview.Row("Next wake", T("None while it is paused. Press p to let it go on."), t => t.Warning);
                if (!String.IsNullOrEmpty(order.PausedReason)) Overview.Row("Paused because", order.PausedReason);
            }
            else if (order.IsHeld)
            {
                Overview.Link("Next wake", T("None until somebody answers it in Needs You"), () => Context.Navigate(TabLinks.DecisionsPath));
                Overview.Row("It asks", EntityUi.Dash(order.HeldCondition), t => t.Warning);
            }
            else if (order.State == StandingOrderStateEnum.Frozen) Overview.Link("Next wake", T("None while it is frozen"), () => Context.Navigate(TabLinks.FreezesPath));
            else Overview.Row("Next wake", order.NextDueUtc.HasValue ? WakeText.Until(Context, order.NextDueUtc) + " (" + EntityUi.Date(Context, order.NextDueUtc) + ")" : "-", t => t.Success);
        }

        #endregion
    }
}
