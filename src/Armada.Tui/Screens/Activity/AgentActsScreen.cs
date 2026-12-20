namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Activity, Agent Acts: every tool call an agent made, whether it was allowed, and the permission it used, which can be
    /// taken back from here. <c>?employee=</c> and <c>?lineage=</c> fill the filters. Not thread-safe.
    /// </summary>
    public class AgentActsScreen : GridScreen<AgentAct>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Employee id filter, or empty.
        /// </summary>
        public InputField EmployeeFilter { get; } = new InputField();

        /// <summary>
        /// Lineage id filter, or empty.
        /// </summary>
        public InputField LineageFilter { get; } = new InputField();

        /// <summary>
        /// Tool name filter, or empty.
        /// </summary>
        public InputField ToolFilter { get; } = new InputField();

        /// <summary>
        /// Answer filter, or empty for all.
        /// </summary>
        public SelectField<string> DecisionFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Also list the calls that only read.
        /// </summary>
        public ToggleField Reads { get; } = new ToggleField(false);

        #endregion

        #region Private-Members

        private readonly DateTime? _Since = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public AgentActsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Agent Acts", "What each agent did, and which permission let it.", "agent-acts", a => a.Id)
        {
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            if (route.Query.TryGetValue("employee", out string? employee)) EmployeeFilter.Value = employee;
            if (route.Query.TryGetValue("lineage", out string? lineage)) LineageFilter.Value = lineage;
            EmployeeFilter.Placeholder = "Name or ID";
            LineageFilter.Placeholder = "lin_...";
            // A brief's count opens the same acts it counted: one answer, from one moment on.
            if (route.Query.TryGetValue("createdAfter", out string? after) && DateTime.TryParse(after, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime since))
            {
                _Since = since;
                Banner = context.Loc.T("Only what was done since {{time}}", LocalizationArgs.Of("time", context.Loc.FormatDateTime(since)));
                BannerStyle = t => t.Info;
            }

            DecisionFilter.ModalHost = context.Modals;
            DecisionFilter.PickerTitle = "Answer";
            DecisionFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("All")) };
            DecisionFilter.Options.AddRange(Enum.GetValues<AgentActDecisionEnum>().Select(d => new SelectOption<string>(d.ToString(), context.Loc.T(DecisionText(d)))));
            DecisionFilter.SetValue(route.Query.TryGetValue("decision", out string? decision) && Enum.TryParse(decision, true, out AgentActDecisionEnum known) ? known.ToString() : "");
            Filters.Add("Answer", DecisionFilter, 14);
            Filters.Add("Tool", ToolFilter, 16);
            Filters.Add("Employee", EmployeeFilter, 18);
            Filters.Add("Lineage", LineageFilter, 18);
            Filters.Add("Show reads", Reads, 9);
            foreach (InputField field in new InputField[] { EmployeeFilter, LineageFilter, ToolFilter }) field.ValueChanged += (s, e) => Grid.GoToPage(1);
            DecisionFilter.ValueChanged += (s, e) => Grid.GoToPage(1);
            Reads.ValueChanged += (s, e) => Grid.GoToPage(1);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<AgentAct>("who", "Who", a => Who(a)) { Width = 16, Style = (a, t) => t.Link });
            Grid.AddColumn(new GridColumn<AgentAct>("tool", "Act", a => String.IsNullOrEmpty(a.Summary) ? a.Tool : a.Summary) { Weight = 3, MinWidth = 18, Primary = true });
            Grid.AddColumn(new GridColumn<AgentAct>("decision", "Answer", a => Context.Loc.T(DecisionText(a.Decision))) { Width = 14, Style = (a, t) => a.Decision == AgentActDecisionEnum.Allowed ? t.Text : t.Warning });
            Grid.AddColumn(new GridColumn<AgentAct>("result", "Result", a => Context.Loc.T(ResultText(a.Result))) { Width = 12 });
            Grid.AddColumn(new GridColumn<AgentAct>("createdUtc", "Time", a => ScreenOps.Relative(Context, a.CreatedUtc)) { Width = 10, Style = (a, t) => t.Muted });
            Grid.EmptyText = "No agent did anything here yet.";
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
        /// The answer an act got, in English.
        /// </summary>
        /// <param name="decision">Decision.</param>
        /// <returns>Label.</returns>
        public static string DecisionText(AgentActDecisionEnum decision)
        {
            return decision == AgentActDecisionEnum.NeedsApproval ? "Had to ask" : decision.ToString();
        }

        /// <summary>
        /// How an act ended, in English.
        /// </summary>
        /// <param name="result">Result.</param>
        /// <returns>Label.</returns>
        public static string ResultText(AgentActResultEnum result)
        {
            return result == AgentActResultEnum.NotPerformed ? "Not done" : result.ToString();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(AgentAct row)
        {
            ShowRowMenu(row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(AgentAct row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            if (!String.IsNullOrEmpty(row.AuthorityItemId) && !String.IsNullOrEmpty(row.EmployeeId)) items.Add(new ActionMenuItem("Take back the permission it used", () => Revoke(row), "t"));
            if (!String.IsNullOrEmpty(row.EmployeeId)) items.Add(new ActionMenuItem("Open Employee", () => Context.Navigate("/employees/" + Uri.EscapeDataString(row.EmployeeId) + "?tab=authority")));
            if (!String.IsNullOrEmpty(row.MissionId)) items.Add(new ActionMenuItem("Open Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(row.MissionId))));
            if (!String.IsNullOrEmpty(row.LineageId)) items.Add(new ActionMenuItem("Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(row.LineageId))));
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(AgentAct row)
        {
            return row.Tool + ": " + row.Id;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".revoke", "Take back the permission it used", () => { if (Grid.Current != null) Revoke(Grid.Current); }, () => !String.IsNullOrEmpty(Grid.Current?.AuthorityItemId), "t") };
        }

        #endregion

        #region Private-Methods

        private string Who(AgentAct act)
        {
            return Context.Names.Employee(act.EmployeeId) ?? act.PeerId ?? Context.Names.Person(act.UserId) ?? "-";
        }

        private void Revoke(AgentAct row)
        {
            if (String.IsNullOrEmpty(row.AuthorityItemId) || String.IsNullOrEmpty(row.EmployeeId)) return;
            new AuthorityDialogs(Context).Revoke(row.EmployeeId, row.AuthorityItemId, Who(row) + ": " + row.Tool, Refresh);
        }

        private async Task<GridPage<AgentAct>> LoadAsync(GridQuery query, CancellationToken token)
        {
            AgentActQuery request = new AgentActQuery
            {
                EmployeeId = Context.Names.EmployeeId(EmployeeFilter.Value),
                LineageId = Blank(LineageFilter.Value),
                Tool = Blank(ToolFilter.Value),
                Decision = String.IsNullOrEmpty(DecisionFilter.Value) ? null : Enum.Parse<AgentActDecisionEnum>(DecisionFilter.Value),
                IncludeReads = Reads.Value,
                CreatedAfter = _Since
            };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<AgentAct>? page = await Context.Client.AgentAudit.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<AgentAct>() : new GridPage<AgentAct>(page.Objects, page.TotalRecords);
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
