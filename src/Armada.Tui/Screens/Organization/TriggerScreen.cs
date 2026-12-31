namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One trigger (<c>/triggers/{id}</c>): what it starts, how its sender is set up, and every delivery it received with
    /// what came of it. Not thread-safe; use on the UI thread.
    /// </summary>
    public class TriggerScreen : EntityDetailScreen<Trigger>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Trigger"; }
        }

        /// <summary>
        /// What it starts and how it is set up.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// Deliveries, newest first.
        /// </summary>
        public ArmadaGrid<TriggerFire> Fires { get; } = new ArmadaGrid<TriggerFire>(f => f.Id);

        #endregion

        #region Private-Members

        private StandingOrder? _Order = null;
        private string? _Employee = null;
        private string? _Vessel = null;
        private string? _Pipeline = null;
        private string? _Channel = null;
        private IDisposable? _Changes = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public TriggerScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Fires.Dispatcher = context.Dispatcher;
            Fires.ModalHost = context.Modals;
            Fires.MultiSelect = false;
            Fires.EmptyText = "Nothing arrived yet. Press t to try it with a sample.";
            Fires.AddColumn(new GridColumn<TriggerFire>("when", "When", f => ScreenOps.Relative(context, f.CreatedUtc)) { Width = 9, Style = (f, t) => t.Muted });
            Fires.AddColumn(new GridColumn<TriggerFire>("outcome", "Answer", f => context.Loc.T(TriggerText.Outcome(f.Outcome))) { Width = 15, Style = (f, t) => TriggerText.Status(f.Outcome).Length == 0 ? t.Muted : StatusBadge.Style(TriggerText.Status(f.Outcome), t) });
            Fires.AddColumn(new GridColumn<TriggerFire>("summary", "What arrived", f => EntityUi.Dash(f.Summary ?? f.EventName)) { Weight = 4, MinWidth = 18, Primary = true });
            Fires.AddColumn(new GridColumn<TriggerFire>("result", "What came of it", f => context.Loc.T(TriggerText.Result(f)) + (f.IsTest ? " (" + context.Loc.T("test") + ")" : "")) { Weight = 2, MinWidth = 15, Style = (f, t) => f.Result == TriggerFireResultEnum.Failed ? t.Error : t.Text });
            Fires.AddColumn(new GridColumn<TriggerFire>("source", "From", f => EntityUi.Dash(f.SourceId)) { Width = 16, DefaultVisible = false });
            Fires.Activated += (s, f) => Read();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.TriggerFired, Reload);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _Changes?.Dispose();
            _Changes = null;
            base.OnDeactivated();
        }

        /// <summary>
        /// Show the delivery under the cursor: the answer, what it started and the payload.
        /// </summary>
        public void Read()
        {
            TriggerFire? row = Fires.Current;
            if (row == null) return;
            ScreenOps.Run(Context, () => Context.Client.Triggers.GetFireAsync(EntityId, row.Id), full =>
            {
                if (full != null) ScreenOps.ShowText(Context, "Delivery", Describe(full));
            }, "The details could not be loaded.");
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override int MaxActionLines(int height)
        {
            return height < 24 ? 1 : base.MaxActionLines(height);
        }

        /// <inheritdoc />
        protected override Task<Trigger?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Triggers.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(Trigger entity, CancellationToken token)
        {
            try
            {
                _Order = String.IsNullOrEmpty(entity.StandingOrderId) ? null : (await Context.Client.StandingOrders.GetAsync(entity.StandingOrderId, token).ConfigureAwait(false))?.Order;
                _Employee = (await Context.Client.Employees.GetAsync(entity.EmployeeId, token).ConfigureAwait(false))?.Name;
                string? vesselId = entity.Kind == TriggerKindEnum.Event && String.IsNullOrEmpty(entity.VesselId) ? entity.Filter : entity.VesselId;
                _Vessel = String.IsNullOrEmpty(vesselId) ? null : (await Context.Client.Vessels.GetAsync(vesselId, token).ConfigureAwait(false))?.Name;
                _Channel = String.IsNullOrEmpty(entity.ChatLinkId) ? null : await ChatSetup.ChatWords.ChannelAsync(Context, entity.ChatLinkId, token).ConfigureAwait(false);
                _Pipeline = String.IsNullOrEmpty(entity.PipelineId) ? null : (await EntityLookups.PipelinesAsync(Context.Client, token).ConfigureAwait(false)).Find(p => p.Id == entity.PipelineId)?.Name;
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
            AddPanel("fires", "Deliveries", Fires);
            if (Route.Query.TryGetValue("tab", out string? tab)) ShowPanel(tab);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("test", "Try it", () => Dialogs().Test(Entity!, Reload), Changeable, "t");
            AddAction("edit", "Edit", () => Dialogs().Open(Entity!, _ => Reload()), Changeable, "e");
            AddAction("switch", "Turn off", () => Dialogs().Switch(Entity!, Reload), () => Changeable() && Entity!.Enabled, "p");
            AddAction("switch-on", "Turn on", () => Dialogs().Switch(Entity!, Reload), () => Changeable() && !Entity!.Enabled, "p");
            AddAction("rotate", "New signing secret", () => Dialogs().Rotate(Entity!, Reload), () => Changeable() && Entity!.TakesDeliveries, "N");
            AddAction("read", "Read the delivery", Read, () => ActivePanel == "fires" && Fires.Current != null);
            AddAction("started", "Open what it started", OpenStarted, () => ActivePanel == "fires" && Fires.Current != null && TriggerText.StartedAt(Fires.Current, Entity?.EmployeeId) != null, "o");
            AddAction("delete", "Delete", () => Dialogs().Delete(Entity!, () => Context.Navigate(TabLinks.TriggersPath)), Changeable, "delete");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(Trigger entity)
        {
            return entity.Name;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(Trigger entity)
        {
            return new[] { entity.Enabled ? "On" : "Off" };
        }

        /// <inheritdoc />
        protected override void Populate(Trigger trigger)
        {
            bool gitHub = trigger.Kind == TriggerKindEnum.GitHub;
            Overview.Reset();
            Overview.Row("Listens to", T(TriggerText.Kind(trigger.Kind)));
            if (gitHub || trigger.Kind == TriggerKindEnum.Event) Overview.Row("Events", trigger.EventTypes.Count == 0 ? T("All of them") : String.Join(", ", trigger.EventTypes));
            if (!String.IsNullOrEmpty(trigger.ChatLinkId)) Overview.Row("Channel", _Channel ?? trigger.ChatLinkId);
            if (!String.IsNullOrEmpty(trigger.ChatSender)) Overview.Row("Person", Context.Names.Person(trigger.ChatSender) ?? trigger.ChatSender);
            if (trigger.Kind == TriggerKindEnum.Chat && !String.IsNullOrEmpty(trigger.Filter)) Overview.Row("Words", trigger.Filter);
            else if (!String.IsNullOrEmpty(trigger.Filter)) Overview.Row(gitHub ? "Only this repository" : "Only about this vessel", gitHub ? trigger.Filter : _Vessel ?? trigger.Filter);
            Overview.Row("Does", T(TriggerText.Target(trigger.TargetKind)) + (trigger.IntakeAction.HasValue ? ": " + T(TriggerText.Intake(trigger.IntakeAction.Value)) : ""));
            if (!String.IsNullOrEmpty(trigger.StandingOrderId)) Overview.Link("Standing order", _Order?.Definition.Title ?? trigger.StandingOrderId, () => Context.Navigate(TabLinks.StandingOrder(trigger.StandingOrderId)));
            if (!String.IsNullOrEmpty(trigger.PipelineId)) Overview.Row("Pipeline", _Pipeline ?? trigger.PipelineId);
            if (!String.IsNullOrEmpty(trigger.WorkEmployeeId) || trigger.WorkDuty.HasValue)
                Overview.Row("Who does the work", WorkerChoice.Of(null, trigger.WorkEmployeeId, trigger.WorkDuty).Text(T, Context.Names.Employee));
            if (!String.IsNullOrEmpty(trigger.VesselId)) Overview.Link("Vessel", _Vessel ?? trigger.VesselId, () => Context.Navigate("/vessels/" + Uri.EscapeDataString(trigger.VesselId)));
            Overview.Link("As", _Employee ?? Context.Names.Employee(trigger.EmployeeId) ?? trigger.EmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(trigger.EmployeeId)));
            Overview.Row("May do without asking", TriggerText.May(Context.Loc, trigger.AuthorityKinds));
            if (trigger.LabelMappings.Count > 0) Overview.Row("Labels", TriggerText.Labels(trigger.LabelMappings));
            Overview.Row("Deliveries a minute", Context.Loc.FormatNumber(trigger.RatePerMinute));
            Overview.Row("Last delivery", trigger.LastFiredUtc.HasValue ? EntityUi.When(Context, trigger.LastFiredUtc) + ", " + T(TriggerText.Outcome(trigger.LastOutcome)) : T("Never"));
            string? setup = Dialogs().Setup(trigger);
            if (setup != null)
            {
                Overview.Section("How the sender is set up");
                Overview.Row("Address", Context.Client.BaseUrl.TrimEnd('/') + trigger.WebhookPath, t => t.Code);
                if (!trigger.HasSigningSecret) Overview.Row("Signing secret", T("None: every delivery is refused. Press s to make one."), t => t.Error);
                Overview.Row("", setup);
            }

            Overview.Section("Record");
            Overview.Row("Created by", Context.Names.Person(trigger.CreatedByUserId) ?? "-");
            Overview.Row("Created", EntityUi.Date(Context, trigger.CreatedUtc));
            Overview.Row("ID", trigger.Id, t => t.Code);
            Fires.Loader = LoadFiresAsync;
            Fires.Reload();
        }

        #endregion

        #region Private-Methods

        private TriggerDialogs Dialogs()
        {
            return new TriggerDialogs(Context);
        }

        private bool Changeable()
        {
            return Entity != null && PeersScreen.CanManage(Context);
        }

        private void OpenStarted()
        {
            string? address = Fires.Current == null ? null : TriggerText.StartedAt(Fires.Current, Entity?.EmployeeId);
            if (address != null) Context.Navigate(address);
        }

        private async Task<GridPage<TriggerFire>> LoadFiresAsync(GridQuery query, CancellationToken token)
        {
            TriggerEnumerateRequest request = new TriggerEnumerateRequest();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<TriggerFire>? page = await Context.Client.Triggers.EnumerateFiresAsync(EntityId, request, token).ConfigureAwait(false);
            return page == null ? new GridPage<TriggerFire>() : new GridPage<TriggerFire>(page.Objects, page.TotalRecords);
        }

        private string Describe(TriggerFire fire)
        {
            StringBuilder text = new StringBuilder();
            Line(text, "Arrived", EntityUi.Date(Context, fire.CreatedUtc));
            Line(text, "Answer", T(TriggerText.Outcome(fire.Outcome)));
            string? advice = TriggerText.Advice(fire.Outcome);
            if (advice != null) text.Append(T(advice)).Append('\n');
            if (fire.Result.HasValue) Line(text, "What came of it", T(TriggerText.Result(fire)) + (String.IsNullOrEmpty(fire.StartedId) ? "" : " (" + fire.StartedId + ")"));
            if (!String.IsNullOrEmpty(fire.ResultMessage)) Line(text, "Detail", fire.ResultMessage);
            if (!String.IsNullOrEmpty(fire.EventName)) Line(text, "Event", fire.EventName + (String.IsNullOrEmpty(fire.Action) ? "" : ", " + fire.Action));
            if (!String.IsNullOrEmpty(fire.SourceId)) Line(text, "From", fire.SourceId);
            if (!String.IsNullOrEmpty(fire.LineageId)) Line(text, "Lineage", fire.LineageId);
            if (fire.IsTest) text.Append(T("This was a test.")).Append('\n');
            Line(text, "Size", EntityUi.Bytes(fire.PayloadBytes));
            if (!String.IsNullOrEmpty(fire.Payload)) text.Append('\n').Append(T("Payload")).Append(":\n\n").Append(fire.Payload);
            return text.ToString().TrimEnd();
        }

        private void Line(StringBuilder text, string label, string? value)
        {
            text.Append(T(label)).Append(": ").Append(EntityUi.Dash(value)).Append('\n');
        }

        #endregion
    }
}
