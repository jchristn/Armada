namespace Armada.Tui.Screens.Feedback
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One escalation: the question, the options and the recommendation, what waits, the answer, and every level it went through. UI-thread only.
    /// </summary>
    public class EscalationScreen : EntityDetailScreen<EscalationDetail>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Escalation"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// The levels it went through, oldest first.
        /// </summary>
        public ArmadaGrid<EscalationStep> Steps { get; }

        #endregion

        #region Private-Members

        private readonly EscalationDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EscalationScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new EscalationDialogs(context);
            Steps = new ArmadaGrid<EscalationStep>(e => e.Id) { MultiSelect = false, Dispatcher = context.Dispatcher, ModalHost = context.Modals };
            Steps.EmptyText = "No step was recorded yet.";
            Steps.AddColumn(new GridColumn<EscalationStep>("when", "Time", e => ScreenOps.Relative(Context, e.CreatedUtc)) { Width = 9, Style = (e, t) => t.Muted });
            Steps.AddColumn(new GridColumn<EscalationStep>("what", "Step", e => T(FeedbackText.Step(e.Step))) { Width = 17 });
            Steps.AddColumn(new GridColumn<EscalationStep>("who", "Who", Actor) { Width = 14 });
            Steps.AddColumn(new GridColumn<EscalationStep>("to", "Goes to", e => GoesTo(e)) { Width = 14 });
            Steps.AddColumn(new GridColumn<EscalationStep>("text", "What was said", e => EntityUi.Dash(e.Text)) { Weight = 1, MinWidth = 14, Primary = true });
            Steps.Activated += (s, e) => ScreenOps.ShowText(Context, T(FeedbackText.Step(e.Step)) + ", " + Actor(e) + ", " + ScreenOps.DateTimeText(Context, e.CreatedUtc), EntityUi.Dash(e.Text));
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { ArmadaEventTypes.EscalationChanged }; }
        }

        /// <inheritdoc />
        protected override Task<EscalationDetail?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Escalations.GetAsync(EntityId, token);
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
            AddAction("answer", "Give Answer", () => _Dialogs.Answer(Entity!.Escalation, Reload), () => Entity?.Escalation.State == EscalationStateEnum.Open, "a");
            AddAction("pass-up", "Pass Up", () => _Dialogs.PassUp(Entity!.Escalation, Reload), () => Entity?.Escalation.State == EscalationStateEnum.Open && Entity.Escalation.HolderEmployeeId != null, "u");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(EscalationDetail entity)
        {
            return FeedbackText.EscalationSign + " " + LongText.Start(entity.Escalation.Question, 120);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(EscalationDetail entity)
        {
            return new[] { FeedbackText.State(entity.Escalation.State) };
        }

        /// <inheritdoc />
        protected override void Populate(EscalationDetail detail)
        {
            Escalation escalation = detail.Escalation;
            bool open = escalation.State == EscalationStateEnum.Open;
            Overview.Reset();
            Overview.Row("State", T(FeedbackText.State(escalation.State)), t => open ? t.Warning : t.Text);
            LongText.Add(Overview, "Question", escalation.Question);
            string asker = FeedbackText.Who(Context, null, escalation.EmployeeId, escalation.UserId);
            if (String.IsNullOrEmpty(escalation.EmployeeId)) Overview.Row("Asked by", asker);
            else Link("Asked by", asker, escalation.EmployeeId, "/employees/");
            if (open)
            {
                Overview.Row("Waits for", FeedbackText.Holder(Context, escalation.HolderEmployeeId) + ", " + ScreenOps.Relative(Context, escalation.HeldSinceUtc), t => t.Warning);
                Overview.Row("What waits", T(escalation.Blocking ? "The work that asked stands still until there is an answer." : "Nothing. The work goes on meanwhile."), t => escalation.Blocking ? t.Warning : t.Muted);
            }

            if (escalation.Severity != EscalationSeverityEnum.Normal) Overview.Row("Severity", T(escalation.Severity.ToString()), t => escalation.Severity == EscalationSeverityEnum.Critical ? t.Error : t.Warning);
            if (escalation.Options.Count > 0) Overview.Section("Options");
            for (int i = 0; i < escalation.Options.Count; i++)
            {
                bool advised = escalation.Recommendation == i + 1;
                Overview.Row("", _Dialogs.OptionText(escalation, i), t => advised ? t.Accent : t.Text);
                LongText.Add(Overview, "", escalation.Options[i].Detail, t => t.Muted);
            }

            if (escalation.State == EscalationStateEnum.Answered)
            {
                Overview.Section("Answer");
                if (escalation.AnswerOption.HasValue && escalation.AnswerOption.Value >= 1 && escalation.AnswerOption.Value <= escalation.Options.Count)
                    Overview.Row("Choice", escalation.Options[escalation.AnswerOption.Value - 1].Label, t => t.Success);
                LongText.Add(Overview, "In their words", escalation.AnswerText);
                Overview.Row("Answered by", FeedbackText.Who(Context, null, escalation.AnsweredByEmployeeId, escalation.AnsweredByUserId));
                Overview.Row("Answered", EntityUi.Date(Context, escalation.AnsweredUtc));
            }

            if (!String.IsNullOrWhiteSpace(escalation.Context)) Overview.Section("What to know");
            LongText.Add(Overview, "", escalation.Context);
            Overview.Section("Where it belongs");
            Link("Mission", null, escalation.MissionId, "/missions/");
            Link("Voyage", null, escalation.VoyageId, "/voyages/");
            Link("Conversation", null, escalation.ConversationId, "/conversations/");
            Link("Lineage", null, escalation.LineageId, "/lineages/");
            Overview.Row("Created", EntityUi.Date(Context, escalation.CreatedUtc));
            Overview.Row("ID", escalation.Id, t => t.Code);
            Steps.SetLocalRows(detail.Steps.OrderBy(s => s.Sequence).ToList());
        }

        #endregion

        #region Private-Methods

        private string Actor(EscalationStep step)
        {
            return String.IsNullOrEmpty(step.ByEmployeeId) && String.IsNullOrEmpty(step.ByUserId) ? "Armada" : FeedbackText.Who(Context, null, step.ByEmployeeId, step.ByUserId);
        }

        private string GoesTo(EscalationStep step)
        {
            return step.Step == EscalationStepEnum.Answered || step.Step == EscalationStepEnum.Cancelled ? "-" : FeedbackText.Holder(Context, step.ToEmployeeId);
        }

        private void Link(string label, string? name, string? id, string path)
        {
            if (String.IsNullOrEmpty(id)) return;
            Overview.Link(label, String.IsNullOrEmpty(name) ? id : name, () => Context.Navigate(path + Uri.EscapeDataString(id)));
        }

        #endregion
    }
}
