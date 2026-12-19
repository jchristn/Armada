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
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Activity, Tasks tab (<c>/activity?source=tasks</c>, <c>?employee=</c> and <c>?lineage=</c> to narrow it): what employees
    /// were asked to do by their manager, by a person or by an agent outside, and where each stands. Not thread-safe.
    /// </summary>
    public class AgentTasksScreen : GridScreen<AgentTask>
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
        /// Kind filter.
        /// </summary>
        public SelectField<string> KindFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Employee filter, by name or id.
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
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public AgentTasksScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Tasks", "What employees were asked to do, by whom, and where it stands.", "agent-tasks", t => t.Id)
        {
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            if (route.Query.TryGetValue("lineage", out string? lineage)) LineageFilter.Value = lineage;
            EmployeeFilter.Placeholder = "Name or ID";
            LineageFilter.Placeholder = "lin_...";
            Fill(StateFilter, "State", Enum.GetValues<AgentTaskStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(AgentTaskText.State(s)))));
            Fill(KindFilter, "Kind", Enum.GetValues<AgentTaskKindEnum>().Select(k => new SelectOption<string>(k.ToString(), context.Loc.T(k.ToString()))));
            Filters.Add("State", StateFilter, 20);
            Filters.Add("Kind", KindFilter, 11);
            Filters.Add("Employee", EmployeeFilter, 16);
            Filters.Add("Lineage", LineageFilter, 16);
            Filters.Applied += (s, e) => Search();
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<AgentTask>("title", "Task", t => t.Title) { Weight = 4, MinWidth = 18, Primary = true, Style = (t, theme) => theme.Link });
            Grid.AddColumn(new GridColumn<AgentTask>("state", "State", t => StatusBadge.Marker(AgentTaskText.Severity(t.State)) + " " + Context.Loc.T(AgentTaskText.State(t.State))) { Width = 21, Style = (t, theme) => StatusBadge.Style(AgentTaskText.Severity(t.State), theme) });
            Grid.AddColumn(new GridColumn<AgentTask>("employee", "Employee", t => Context.Names.Employee(t.EmployeeId) ?? "-") { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<AgentTask>("caller", "Asked by", t => AgentTaskText.Caller(Context, t)) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<AgentTask>("kind", "Kind", t => Context.Loc.T(t.Kind.ToString())) { Width = 10 });
            Grid.AddColumn(new GridColumn<AgentTask>("changed", "Changed", t => ScreenOps.Relative(Context, t.LastUpdateUtc)) { Width = 9, Style = (t, theme) => theme.Muted });
            Grid.EmptyText = "No task here yet. A manager assigns them to its team, and a person or a peer can send one to an employee that is open to the outside.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask, then cancel a task with the work it started.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="task">Task that has not ended.</param>
        /// <param name="cancelled">Called after it was cancelled.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> or <paramref name="task"/> is null.</exception>
        public static void Cancel(TuiContext context, AgentTask task, Action? cancelled = null)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(task);
            string work = String.IsNullOrEmpty(task.VoyageId) ? "" : "\n" + context.Loc.T("Its voyage and the missions of it that still run are cancelled too.");
            context.Confirm("Cancel this task?", task.Title + "\n" + context.Loc.T("Whoever asked for it is told. This cannot be undone.") + work, () =>
                ScreenOps.Run(context, () => context.Client.AgentTasks.CancelAsync(task.Id), _ =>
                {
                    ScreenOps.Toast(context, Armada.Tui.Services.NotificationSeverityEnum.Warning, "The task is cancelled.");
                    cancelled?.Invoke();
                }, "The task could not be cancelled."), "Cancel Task");
        }

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _Changes = Context.Events.SubscribeCoalesced(ArmadaEventTypes.TaskChanged, Refresh);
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
        protected override void OnActivate(AgentTask row)
        {
            Context.Navigate("/agent-tasks/" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(AgentTask row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter") };
            if (!String.IsNullOrEmpty(row.EmployeeId)) items.Add(new ActionMenuItem("Open Employee", () => Context.Navigate("/employees/" + Uri.EscapeDataString(row.EmployeeId))));
            if (!String.IsNullOrEmpty(row.LineageId)) items.Add(new ActionMenuItem("Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(row.LineageId))));
            if (!AgentTaskStates.IsFinal(row.State)) items.Add(new ActionMenuItem("Cancel Task", () => Cancel(Context, row, Refresh), "X") { Destructive = true });
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(AgentTask row)
        {
            return Context.Loc.T("Task") + ": " + row.Id;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".cancel", "Cancel Task", () => { if (Grid.Current != null) Cancel(Context, Grid.Current, Refresh); }, () => Grid.Current != null && !AgentTaskStates.IsFinal(Grid.Current.State), "X") };
        }

        #endregion

        #region Private-Methods

        private void Search()
        {
            if (Grid.PageNumber == 1) Grid.Reload();
            else Grid.GoToPage(1);
        }

        private void Fill(SelectField<string> field, string title, IEnumerable<SelectOption<string>> options)
        {
            field.ModalHost = Context.Modals;
            field.PickerTitle = title;
            field.Options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("All")) }.Concat(options).ToList();
            field.SetValue("");
            field.ValueChanged += (s, e) => Search();
        }

        private async Task<GridPage<AgentTask>> LoadAsync(GridQuery query, CancellationToken token)
        {
            AgentTaskEnumerateRequest request = new AgentTaskEnumerateRequest
            {
                Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value,
                Kind = String.IsNullOrEmpty(KindFilter.Value) ? null : Enum.Parse<AgentTaskKindEnum>(KindFilter.Value),
                EmployeeId = Context.Names.EmployeeId(EmployeeFilter.Value),
                LineageId = String.IsNullOrWhiteSpace(LineageFilter.Value) ? null : LineageFilter.Value.Trim()
            };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<AgentTask>? page = await Context.Client.AgentTasks.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<AgentTask>() : new GridPage<AgentTask>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
