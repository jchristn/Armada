namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One finding: what is wrong, what was done about it, the dispute over it with both positions and the decision, and every step. UI-thread only.
    /// </summary>
    public class FindingScreen : EntityDetailScreen<FindingDetail>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Finding"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// The dispute over it, or null.
        /// </summary>
        public Dispute? Dispute { get; private set; } = null;

        /// <summary>
        /// Its steps, oldest first.
        /// </summary>
        public ArmadaGrid<FindingEvent> Steps { get; }

        #endregion

        #region Private-Members

        private readonly FindingDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FindingScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new FindingDialogs(context);
            Steps = new ArmadaGrid<FindingEvent>(e => e.Id) { MultiSelect = false, Dispatcher = context.Dispatcher, ModalHost = context.Modals };
            Steps.EmptyText = "No step was recorded yet.";
            Steps.AddColumn(new GridColumn<FindingEvent>("when", "Time", e => ScreenOps.Relative(Context, e.CreatedUtc)) { Width = 9, Style = (e, t) => t.Muted });
            Steps.AddColumn(new GridColumn<FindingEvent>("what", "Step", e => T(FeedbackText.Act(e))) { Width = 18 });
            Steps.AddColumn(new GridColumn<FindingEvent>("who", "Who", e => Actor(e)) { Width = 16 });
            Steps.AddColumn(new GridColumn<FindingEvent>("text", "What was said", e => EntityUi.Dash(e.Text)) { Weight = 1, MinWidth = 16, Primary = true });
            Steps.Activated += (s, e) => ScreenOps.ShowText(Context, T(FeedbackText.Act(e)) + ", " + Actor(e) + ", " + ScreenOps.DateTimeText(Context, e.CreatedUtc), EntityUi.Dash(e.Text));
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { ArmadaEventTypes.FindingChanged, ArmadaEventTypes.DisputeChanged }; }
        }

        /// <inheritdoc />
        protected override Task<FindingDetail?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Findings.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(FindingDetail entity, CancellationToken token)
        {
            if (entity.Finding.State != FindingStateEnum.Disputed && entity.Finding.DisputeUpheld == null && !entity.Events.Any(e => e.State == FindingStateEnum.Disputed)) return;
            try
            {
                Dispute = await Context.Client.Disputes.GetAsync(EntityId, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // Nobody opened a dispute for it, or the person may not see it: the finding alone is shown.
                Dispute = null;
            }
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
            AddPanel("history", "History", Steps);
            if (Route.Query.TryGetValue("tab", out string? tab)) ShowPanel(tab);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("decide", "Decide", () => _Dialogs.Decide(EntityId, Dispute!.Subject, Reload), () => Dispute?.State == DisputeStateEnum.Open, "d");
            AddAction("answer", "Give Answer", () => _Dialogs.Answer(Entity!.Finding, Reload), () => Entity != null && FindingStates.AwaitsAnswer(Entity.Finding.State), "a");
            AddAction("verify", "Accept", () => _Dialogs.Verify(Entity!.Finding, Reload), () => Entity?.Finding.State == FindingStateEnum.Answered, "v");
            AddAction("reopen", "Send Back", () => _Dialogs.Reopen(Entity!.Finding, Reload), () => Entity?.Finding.State == FindingStateEnum.Answered, "o");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(FindingDetail entity)
        {
            return FeedbackText.FindingSign + " " + LongText.Start(entity.Finding.Scenario, 120);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(FindingDetail entity)
        {
            return new[] { FeedbackText.State(entity.Finding.State) };
        }

        /// <inheritdoc />
        protected override void Populate(FindingDetail detail)
        {
            Finding finding = detail.Finding;
            Overview.Reset();
            Overview.Row("State", T(FeedbackText.State(finding.State)), t => StatusBadge.Style(FeedbackText.Severity(finding.State), t));
            LongText.Add(Overview, "What is wrong", finding.Scenario);
            // Whoever has to decide reads both positions first.
            bool open = Dispute?.State == DisputeStateEnum.Open;
            if (open) ShowDispute(Dispute!);
            if (open) Overview.Section("The finding");
            LongText.Add(Overview, "What fixes it", finding.RequiredFix);
            LongText.Add(Overview, "Evidence", finding.Evidence);
            if (!String.IsNullOrEmpty(finding.File)) Overview.Row("File", finding.File + (finding.Line.HasValue ? ":" + finding.Line.Value : ""), t => t.Code);
            Overview.Row("Severity", T(FeedbackText.Weight(finding.Severity)), t => finding.Severity == HandoffFindingSeverityEnum.Blocking ? t.Error : t.Text);
            Person("Found by", finding.AuthorEmployeeName, finding.AuthorEmployeeId, finding.AuthorUserId);
            if (finding.AddresseeEmployeeId != null || finding.AddresseeUserId != null) Person("For", finding.AddresseeEmployeeName, finding.AddresseeEmployeeId, finding.AddresseeUserId);

            Overview.Section("What was done about it");
            Overview.Row("Outcome", T(FeedbackText.Disposition(finding.Disposition)), t => finding.Disposition == null ? t.Muted : t.Text);
            LongText.Add(Overview, "Reason", finding.DispositionReason);
            if (!String.IsNullOrEmpty(finding.CommitHash)) Overview.Row("Commit", finding.CommitHash, t => t.Code);
            Link("Moved to", null, finding.DeferredObjectiveId, "/backlog/");
            Link("Repeats", null, finding.DuplicateOfFindingId, "/findings/");
            Link("Fixed by", null, finding.DisposedMissionId, "/missions/");
            Link("Change made by", null, finding.AmendmentMissionId, "/missions/");
            if (finding.Verification.HasValue) Overview.Row("Check", T(finding.Verification == FindingVerificationEnum.Verified ? "Accepted" : "Not accepted"), t => finding.Verification == FindingVerificationEnum.Verified ? t.Success : t.Warning);
            LongText.Add(Overview, "What the check found", finding.VerificationEvidence);
            if (Dispute != null && !open) ShowDispute(Dispute);

            Overview.Section("Where it belongs");
            Overview.Row("About", T(FeedbackText.Subject(finding.SubjectKind)));
            Link("Mission", null, finding.SubjectMissionId, "/missions/");
            if (finding.AuthorMissionId != finding.SubjectMissionId) Link("Review|noun", null, finding.AuthorMissionId, "/missions/");
            Link("Voyage", null, finding.VoyageId, "/voyages/");
            Link("Lineage", null, finding.LineageId, "/lineages/");
            Overview.Row("Created", EntityUi.Date(Context, finding.CreatedUtc));
            if (finding.ClosedUtc.HasValue) Overview.Row("Settled", EntityUi.Date(Context, finding.ClosedUtc));
            Overview.Row("ID", finding.Id, t => t.Code);
            Steps.SetLocalRows(detail.Events.OrderBy(e => e.Sequence).ToList());
        }

        #endregion

        #region Private-Methods

        private string Actor(FindingEvent step)
        {
            return String.IsNullOrEmpty(step.ActorEmployeeId) && String.IsNullOrEmpty(step.ActorUserId) ? "Armada" : FeedbackText.Who(Context, null, step.ActorEmployeeId, step.ActorUserId);
        }

        private void ShowDispute(Dispute dispute)
        {
            Overview.Section(FeedbackText.DisputeSign + " " + T("Dispute"));
            Overview.Row("State", T(FeedbackText.State(dispute.State)), t => dispute.State == DisputeStateEnum.Open ? t.Warning : t.Text);
            if (dispute.State == DisputeStateEnum.Open)
                Overview.Row("Waits for", FeedbackText.Holder(Context, dispute.HolderEmployeeId) + ", " + ScreenOps.Relative(Context, dispute.HeldSinceUtc), t => t.Warning);
            Side(dispute.Author);
            Side(dispute.Addressee);
            if (dispute.Decision == null) return;
            Overview.Row("Decision", T(FeedbackText.Decision(dispute.Decision)), t => t.Accent);
            Overview.Row("Decided by", FeedbackText.Who(Context, null, dispute.DecidedByEmployeeId, dispute.DecidedByUserId));
            LongText.Add(Overview, "Reason", dispute.DecisionReason);
        }

        private void Side(DisputePosition side)
        {
            LongText.Add(Overview, Context.Loc.T("{{name}} says", LocalizationArgs.Of("name", FeedbackText.Holder(Context, side.EmployeeId))), side.Text);
            LongText.Add(Overview, "Evidence", side.Evidence, t => t.Muted);
        }

        private void Person(string label, string? name, string? employeeId, string? userId)
        {
            string who = FeedbackText.Who(Context, name, employeeId, userId);
            if (String.IsNullOrEmpty(employeeId)) Overview.Row(label, who);
            else Link(label, who, employeeId, "/employees/");
        }

        private void Link(string label, string? name, string? id, string path)
        {
            if (String.IsNullOrEmpty(id)) return;
            Overview.Link(label, String.IsNullOrEmpty(name) ? id : name, () => Context.Navigate(path + Uri.EscapeDataString(id)));
        }

        #endregion
    }
}
