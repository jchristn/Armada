namespace Armada.Tui.Screens.Feedback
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
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One consult: the question, what it refers to, and the answer. UI-thread only.
    /// </summary>
    public class ConsultScreen : EntityDetailScreen<Consult>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Consult"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConsultScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { ArmadaEventTypes.ConsultChanged }; }
        }

        /// <inheritdoc />
        protected override Task<Consult?> FetchAsync(CancellationToken token)
        {
            return Context.Client.Consults.GetAsync(EntityId, token);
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
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(Consult entity)
        {
            return LongText.Start(entity.QuestionText, 120);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(Consult entity)
        {
            return new[] { FeedbackText.State(entity.State) };
        }

        /// <inheritdoc />
        protected override void Populate(Consult consult)
        {
            Overview.Reset();
            Overview.Row("State", T(FeedbackText.State(consult.State)), t => StatusBadge.Style(FeedbackText.Severity(consult.State), t));
            Link("Asked by", FeedbackText.Who(Context, consult.AskerName, consult.AskerEmployeeId, consult.AskerUserId), consult.AskerEmployeeId, "/employees/");
            Link("Asked", FeedbackText.Who(Context, consult.EmployeeName, consult.EmployeeId, null), consult.EmployeeId, "/employees/");
            LongText.Add(Overview, "Question", consult.QuestionText);
            LongText.Add(Overview, "Refers to", String.Join("\n", consult.References));
            Overview.Section("Answer");
            if (String.IsNullOrWhiteSpace(consult.AnswerText)) Overview.Row("", T(Missing(consult.State)), t => t.Muted);
            LongText.Add(Overview, "", consult.AnswerText);
            LongText.Add(Overview, "Why it ended", consult.ErrorText, t => t.Error);
            Overview.Section("Where it belongs");
            Link("Mission", null, consult.AskerMissionId, "/missions/");
            Link("Conversation", null, consult.AskerConversationId, "/conversations/");
            Link("Asked while answering", null, consult.ParentConsultId, "/consults/");
            Link("Task", null, consult.TaskId, "/agent-tasks/");
            Link("Lineage", null, consult.LineageId, "/lineages/");
            Overview.Row("Created", EntityUi.Date(Context, consult.CreatedUtc));
            if (consult.CompletedUtc.HasValue) Overview.Row("Ended", EntityUi.Date(Context, consult.CompletedUtc));
            Overview.Row("ID", consult.Id, t => t.Code);
        }

        #endregion

        #region Private-Methods

        private static string Missing(ConsultStateEnum state)
        {
            return state == ConsultStateEnum.Queued || state == ConsultStateEnum.Running ? "Not yet. The work of the one who asks goes on when it is there." : "There is no answer.";
        }

        private void Link(string label, string? name, string? id, string path)
        {
            if (String.IsNullOrEmpty(id)) return;
            Overview.Link(label, String.IsNullOrEmpty(name) ? id : name, () => Context.Navigate(path + Uri.EscapeDataString(id)));
        }

        #endregion
    }
}
