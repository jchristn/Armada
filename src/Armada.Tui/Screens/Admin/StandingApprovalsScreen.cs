namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Auto-approve: the standing approvals of the employees' proposals for commands on hosts. Off until a tenant
    /// admin turns one on; revoked at any time. UI-thread only.
    /// </summary>
    public class StandingApprovalsScreen : GridScreen<StandingApproval>
    {
        #region Public-Members

        /// <summary>
        /// Forms and questions.
        /// </summary>
        public StandingApprovalDialogs Dialogs { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public StandingApprovalsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Auto-approve", StandingApprovalWords.Explainer, "standing-approvals", a => a.Id)
        {
            Dialogs = new StandingApprovalDialogs(context);
            Header.AddButton("Turn On Auto-Approve", () => Dialogs.Open(Refresh), "n");
            Header.AddButton("What It Allows", ExplainAll, "w");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<StandingApproval>("scope", "Whose requests", Dialogs.Name) { Weight = 2, MinWidth = 16, Primary = true });
            Grid.AddColumn(new GridColumn<StandingApproval>("acts", "What is approved at once", Acts) { Weight = 4, MinWidth = 20 });
            Grid.AddColumn(new GridColumn<StandingApproval>("grantor", "Turned on by", a => Context.Names.Person(a.GrantedByUserId) ?? a.GrantedByUserId ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<StandingApproval>("used", "Approved so far", a => a.UseCount.ToString(System.Globalization.CultureInfo.InvariantCulture)) { Width = 10 });
            Grid.AddColumn(new GridColumn<StandingApproval>("state", "State", State) { Width = 14, Style = (a, t) => a.Active ? t.Warning : t.Muted });
            Grid.EmptyText = "Every request of an employee to run or store a command waits for a person.";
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
        /// What turning auto-approve on allows, and where it never applies.
        /// </summary>
        public void ExplainAll()
        {
            List<string> lines = new List<string>
            {
                Context.Loc.T(StandingApprovalWords.Explainer),
                "",
                Context.Loc.T("What turning it on allows") + ":",
                "- " + Context.Loc.T("The employees you choose may store commands that Armada runs later on your hosts: in workflow profiles, vessels, fleet actions, tool servers, registries and merge entries."),
                "- " + Context.Loc.T("They may run checks with a command of their own, and run fleet actions that run a command."),
                "- " + Context.Loc.T(StandingApprovalWords.InYourName),
                "",
                Context.Loc.T(StandingApprovalWords.Limits)
            };
            ScreenOps.ShowText(Context, Context.Loc.T("Auto-approve"), String.Join("\n", lines));
        }

        /// <summary>
        /// Everything about one standing approval, in sentences.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="approval"/> is null.</exception>
        public void Explain(StandingApproval approval)
        {
            ArgumentNullException.ThrowIfNull(approval);
            List<string> lines = new List<string>
            {
                Context.Loc.T("Whose requests") + ": " + Dialogs.Name(approval),
                Context.Loc.T("What is approved at once") + ": " + Acts(approval),
                Context.Loc.T("Turned on by") + ": " + (Context.Names.Person(approval.GrantedByUserId) ?? approval.GrantedByUserId ?? "-") + ", " + EntityUi.Date(Context, approval.CreatedUtc),
                Context.Loc.T("Approved so far") + ": " + approval.UseCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Context.Loc.T("State") + ": " + State(approval)
            };
            if (!String.IsNullOrEmpty(approval.Reason)) lines.Add(Context.Loc.T("Note") + ": " + approval.Reason);
            lines.Add("");
            lines.Add(Context.Loc.T(StandingApprovalWords.InYourName));
            ScreenOps.ShowText(Context, Dialogs.Name(approval), String.Join("\n", lines));
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(StandingApproval row)
        {
            Explain(row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(StandingApproval row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("Explain", () => Explain(row), "Enter") };
            if (row.Active) items.Add(new ActionMenuItem("Revoke", () => Dialogs.Revoke(row, Refresh), "x") { Destructive = true });
            return items.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(StandingApproval row)
        {
            return Context.Loc.T("Auto-approve") + ": " + row.Id;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".turn-on", "Turn On Auto-Approve", () => Dialogs.Open(Refresh), () => true, "n"),
                Command(ScreenKey + ".explain", "What It Allows", ExplainAll, () => true, "w"),
                Command(ScreenKey + ".revoke", "Revoke", () => { if (Grid.Current != null && Grid.Current.Active) Dialogs.Revoke(Grid.Current, Refresh); }, () => Grid.Current != null && Grid.Current.Active, "x")
            };
        }

        #endregion

        #region Private-Methods

        private string Acts(StandingApproval approval)
        {
            return String.Join("; ", approval.Acts.Select(a => Context.Loc.T(StandingApprovalWords.Act(a))));
        }

        private string State(StandingApproval approval)
        {
            if (approval.Active) return Context.Loc.T("On");
            return Context.Loc.T("Revoked {{time}}", Armada.Client.Localization.LocalizationArgs.Of("time", EntityUi.Date(Context, approval.RevokedUtc)));
        }

        private async Task<GridPage<StandingApproval>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<StandingApproval>? page = await Context.Client.Authority.EnumerateStandingApprovalsAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<StandingApproval>() : new GridPage<StandingApproval>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
