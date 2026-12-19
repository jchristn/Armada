namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One agent task (<c>/agent-tasks/{id}</c>): who asked what of whom, the answer, the work it started and its steps. It
    /// follows the task while it runs.
    /// </summary>
    public class AgentTaskScreen : EntityDetailScreen<AgentTaskDetail>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Task"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// History panel: the steps, oldest first.
        /// </summary>
        public ArmadaGrid<AgentTaskEvent> Steps { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public AgentTaskScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Steps = new ArmadaGrid<AgentTaskEvent>(e => e.Id) { MultiSelect = false, Dispatcher = context.Dispatcher, ModalHost = context.Modals };
            Steps.EmptyText = "No step was recorded yet.";
            Steps.AddColumn(new GridColumn<AgentTaskEvent>("when", "Time", e => ScreenOps.DateTimeText(Context, e.CreatedUtc)) { Width = 18, Style = (e, t) => t.Muted });
            Steps.AddColumn(new GridColumn<AgentTaskEvent>("what", "Step", e => T(StepText(e))) { Width = 20, Style = (e, t) => e.Kind == AgentTaskEventKindEnum.State ? StatusBadge.Style(AgentTaskText.Severity(e.State), t) : t.Text });
            Steps.AddColumn(new GridColumn<AgentTaskEvent>("text", "What was said", e => EntityUi.Dash(e.Text)) { Weight = 1, MinWidth = 20, Primary = true });
            Steps.Activated += (s, e) => Read(e);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a step in full: an artifact or a message as it came, a change of state in its words.
        /// </summary>
        /// <param name="step">Step.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="step"/> is null.</exception>
        public void Read(AgentTaskEvent step)
        {
            ArgumentNullException.ThrowIfNull(step);
            ScreenOps.ShowText(Context, T(StepText(step)), String.IsNullOrEmpty(step.Payload) ? step.Text ?? "-" : step.Payload);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<AgentTaskDetail?> FetchAsync(CancellationToken token)
        {
            return Context.Client.AgentTasks.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { ArmadaEventTypes.TaskChanged }; }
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
            AddAction("decide", "Open Needs You", () => Context.Navigate(TabLinks.DecisionsPath), () => Entity?.Task.State == AgentTaskStateEnum.AuthRequired || Entity?.Task.State == AgentTaskStateEnum.InputRequired, "n");
            AddAction("cancel", "Cancel Task", () => { if (Entity != null) AgentTasksScreen.Cancel(Context, Entity.Task, Reload); }, () => Entity != null && !AgentTaskStates.IsFinal(Entity.Task.State), "X");
            AddAction("acts", "Agent Acts", () => Context.Navigate(TabLinks.AgentActs(null, Entity?.Task.LineageId)), () => !String.IsNullOrEmpty(Entity?.Task.LineageId));
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override string HeaderTitle(AgentTaskDetail entity)
        {
            return String.IsNullOrEmpty(entity.Task.Title) ? entity.Task.Id : entity.Task.Title;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(AgentTaskDetail entity)
        {
            return new[] { AgentTaskText.State(entity.Task.State) };
        }

        /// <inheritdoc />
        protected override void Populate(AgentTaskDetail detail)
        {
            AgentTask task = detail.Task;
            Overview.Reset();
            if (task.State == AgentTaskStateEnum.AuthRequired)
                Overview.Row("", T("The caller cannot approve this. It goes on when one of the employee's own people decides in Needs You."), t => t.Warning);
            Overview.Row("State", StatusBadge.Marker(AgentTaskText.Severity(task.State)) + " " + T(AgentTaskText.State(task.State)), t => StatusBadge.Style(AgentTaskText.Severity(task.State), t));
            Link("Employee", Context.Names.Employee(task.EmployeeId), task.EmployeeId, "/employees/");
            if (String.IsNullOrEmpty(task.CallerEmployeeId)) Overview.Row("Asked by", AgentTaskText.Caller(Context, task));
            else Link("Asked by", AgentTaskText.Caller(Context, task), task.CallerEmployeeId, "/employees/");
            Overview.Row("Kind", T(task.Kind.ToString()));
            if (task.Duty.HasValue) Overview.Row("Duty", Organization.DutyText.Name(task.Duty.Value, T));
            if (!String.IsNullOrEmpty(task.Instructions)) Overview.Markdown("What is asked", task.Instructions);
            if (!String.IsNullOrEmpty(task.ResultText))
            {
                if (UntrustedContent.HasBlock(task.ResultText)) Overview.Row("", T("An agent outside Armada wrote this. Check it before you act on it."), t => t.Warning);
                Overview.Markdown("Answer", UntrustedContent.Unwrap(task.ResultText)!);
            }

            if (!String.IsNullOrEmpty(task.ErrorText)) Overview.Row("Why it ended", task.ErrorText, t => t.Error);
            List<AgentTaskEvent> artifacts = detail.Events.Where(e => e.Kind == AgentTaskEventKindEnum.Artifact).ToList();
            if (artifacts.Count > 0) Overview.Section("Artifacts");
            foreach (AgentTaskEvent artifact in artifacts)
            {
                AgentTaskEvent chosen = artifact;
                Overview.Link("", EntityUi.Dash(artifact.Text), () => Read(chosen));
            }

            Overview.Section("Where it belongs");
            Link("Voyage", null, task.VoyageId, "/voyages/");
            Link("Mission", null, task.MissionId, "/missions/");
            Link("Conversation", null, task.ConversationId, "/conversations/");
            Link("Asked while working on", null, task.ParentTaskId, "/agent-tasks/");
            Link("Lineage", null, task.LineageId, "/lineages/");
            Overview.Row("Created", EntityUi.Date(Context, task.CreatedUtc));
            if (task.CompletedUtc.HasValue) Overview.Row("Ended", EntityUi.Date(Context, task.CompletedUtc));
            Overview.Row("ID", task.Id, t => t.Code);
            Steps.SetLocalRows(detail.Events.OrderBy(e => e.Sequence).ToList());
        }

        #endregion

        #region Private-Methods

        private static string StepText(AgentTaskEvent step)
        {
            return step.Kind == AgentTaskEventKindEnum.State ? AgentTaskText.State(step.State) : step.Kind.ToString();
        }

        private void Link(string label, string? name, string? id, string path)
        {
            if (String.IsNullOrEmpty(id)) return;
            Overview.Link(label, name ?? id, () => Context.Navigate(path + Uri.EscapeDataString(id)));
        }

        #endregion
    }
}
