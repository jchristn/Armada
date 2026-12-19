namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One wake (<c>/wakes/{id}</c>): why the employee woke, what it found, and the run, voyage and lineage it led to. Not
    /// thread-safe; use on the UI thread.
    /// </summary>
    public class WakeScreen : EntityDetailScreen<Wake>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Wake"; }
        }

        /// <summary>
        /// What happened.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private StandingOrderDetail? _Order = null;
        private string? _TriggerName = null;
        private string? _Channel = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public WakeScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { ArmadaEventTypes.WakeChanged }; }
        }

        /// <inheritdoc />
        protected override Task<Wake?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Wakes.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(Wake entity, CancellationToken token)
        {
            try
            {
                if (!entity.IsOnce) _Order = await Context.Client.StandingOrders.GetAsync(entity.StandingOrderId, token).ConfigureAwait(false);
                if (entity.IsListening && !String.IsNullOrEmpty(entity.SourceReference)) _Channel = await ChatSetup.ChatWords.ChannelAsync(Context, entity.SourceReference, token).ConfigureAwait(false);
                if (FromTrigger(entity) && !String.IsNullOrEmpty(entity.SourceReference)) _TriggerName = (await Context.Client.Triggers.GetAsync(entity.SourceReference, token).ConfigureAwait(false))?.Name;
            }
            catch (ArmadaApiException)
            {
                // Ids stand in for the names.
            }
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("order", "Standing order", () => Context.Navigate(TabLinks.StandingOrder(Entity!.StandingOrderId)), () => Entity != null && !Entity.IsOnce, "o");
            AddAction("cancel-wake", "Cancel the wake", () => new OneTimeWakeDialogs(Context).Cancel(Entity!, Reload), () => Entity?.State == WakeStateEnum.Waiting && !Entity.IsListening, "x");
            AddAction("conversation", "Open the conversation", () => Context.Navigate("/conversations/" + Uri.EscapeDataString(Entity!.ConversationId!)), () => !String.IsNullOrEmpty(Entity?.ConversationId), "c");
            AddAction("answer", "Answer in Needs You", () => Context.Navigate(TabLinks.DecisionsPath), () => Entity != null && Entity.Id == _Order?.Order.HeldByWakeId, "a");
            AddAction("lineage", "Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(Entity!.LineageId!)), () => !String.IsNullOrEmpty(Entity?.LineageId), "l");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(Wake entity)
        {
            return _Order?.Order.Definition.Title ?? (entity.IsOnce ? T(OneTimeWakeText.Title(entity)) : entity.Id);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(Wake entity)
        {
            return new[] { OneTimeWakeText.Outcome(entity) };
        }

        /// <inheritdoc />
        protected override void Populate(Wake wake)
        {
            Overview.Reset();
            if (Waits(wake))
            {
                Overview.Row("Status", T("It waits for its time."));
            }
            else
            {
                Overview.Row("Found", T(OneTimeWakeText.Outcome(wake)), t => WakeText.Status(wake.Outcome).Length == 0 ? t.Text : StatusBadge.Style(WakeText.Status(wake.Outcome), t));
                // What an outcome does to the next wake is said of an order only: a one-time wake has none.
                if (!wake.IsOnce) Overview.Row("", T(WakeText.Meaning(wake.Outcome)), t => t.Muted);
                Overview.Row("What it said", EntityUi.Dash(wake.Summary));
            }

            if (!String.IsNullOrEmpty(wake.Condition)) Overview.Row("What it needs", wake.Condition, t => t.Warning);
            Overview.Section(wake.IsOnce && wake.StartedUtc == null ? "Why it wakes" : "Why it woke");
            Reason(wake);
            if (wake.IntervalMinutes.HasValue) Overview.Row("It had waited", WakeText.Length(Context.Loc, wake.IntervalMinutes.Value));
            if (wake.IsPrivate || !String.IsNullOrEmpty(wake.Note)) Overview.Row(wake.IsOnce ? "What for" : "It was told", OneTimeWakeText.Note(Context.Loc, wake));
            if (wake.AskedUtc.HasValue) Overview.Row("Asked on", EntityUi.Date(Context, wake.AskedUtc));
            Overview.Row(Waits(wake) ? "Wakes at" : "Due", EntityUi.Date(Context, wake.DueUtc));
            if (!Waits(wake))
            {
                Overview.Row("Started", EntityUi.Date(Context, wake.StartedUtc));
                Overview.Row("Ended", EntityUi.Date(Context, wake.EndedUtc));
            }

            if (wake.Attempt > 1) Overview.Row("Attempts", Context.Loc.FormatNumber(wake.Attempt));
            if (wake.RequestedNextUtc.HasValue) Overview.Row("It asked to look again", EntityUi.Date(Context, wake.RequestedNextUtc));
            Overview.Section("What it belongs to");
            if (!wake.IsOnce) Overview.Link("Standing order", _Order?.Order.Definition.Title ?? wake.StandingOrderId, () => Context.Navigate(TabLinks.StandingOrder(wake.StandingOrderId)));
            Overview.Link("Employee", _Order?.EmployeeName ?? Context.Names.Employee(wake.EmployeeId) ?? wake.EmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(wake.EmployeeId)));
            if (!String.IsNullOrEmpty(wake.VoyageId)) Overview.Link("Voyage", wake.VoyageId, () => Context.Navigate("/voyages/" + Uri.EscapeDataString(wake.VoyageId)));
            if (!String.IsNullOrEmpty(wake.LineageId)) Overview.Link("Lineage", wake.LineageId, () => Context.Navigate("/lineages/" + Uri.EscapeDataString(wake.LineageId)));
            Overview.Row("ID", wake.Id, t => t.Code);
        }

        #endregion

        #region Private-Methods

        private static bool Waits(Wake wake)
        {
            return wake.State == WakeStateEnum.Waiting;
        }

        private static bool FromTrigger(Wake wake)
        {
            return wake.Source == WakeSourceEnum.Webhook || wake.Source == WakeSourceEnum.Event || wake.Source == WakeSourceEnum.GitHub || (wake.Source == WakeSourceEnum.Chat && !wake.IsListening);
        }

        private void Reason(Wake wake)
        {
            Overview.Row("Reason", T(WakeText.Source(wake.Source)));
            string? reference = wake.SourceReference;
            if (String.IsNullOrEmpty(reference)) return;
            if (FromTrigger(wake)) Overview.Link("Trigger", _TriggerName ?? reference, () => Context.Navigate(TabLinks.Trigger(reference)));
            else if (wake.IsListening) Overview.Row("Channel", _Channel ?? reference);
            else if (wake.Source == WakeSourceEnum.Manual || wake.IsOnce) Overview.Row(wake.IsOnce ? "Who asked" : "Woken by", reference.StartsWith(Armada.Core.Constants.EmployeeIdPrefix, StringComparison.Ordinal) ? Context.Names.Employee(reference) : Context.Names.Person(reference));
        }

        #endregion
    }
}
