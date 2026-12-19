namespace Armada.Tui.Screens.Guards
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Guards, Budgets: what people allowed to be used, and how much of it is. UI-thread only.
    /// </summary>
    public class BudgetsScreen : GridScreen<Budget>
    {
        #region Public-Members

        /// <summary>
        /// Budget forms.
        /// </summary>
        public BudgetDialogs Dialogs { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public BudgetsScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Budgets", "Limits you set on what work uses. Without one, nothing is limited.", "budgets", b => b.Id)
        {
            Dialogs = new BudgetDialogs(context);
            Header.AddButton("Set A Budget", () => Dialogs.Open(Refresh), "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<Budget>("scope", "For", Dialogs.Name) { Weight = 3, MinWidth = 16, Primary = true });
            Grid.AddColumn(new GridColumn<Budget>("used", "Used", b => BudgetWords.Used(Context.Loc, b)) { Weight = 4, MinWidth = 20, Style = (b, t) => b.Status?.Reached == true ? t.Warning : t.Text });
            Grid.AddColumn(new GridColumn<Budget>("measure", "What is counted", b => Context.Loc.T(BudgetWords.Measure(b.Measure))) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<Budget>("period", "For how long", b => Context.Loc.T(BudgetWords.Period(b.Period))) { Width = 15 });
            Grid.AddColumn(new GridColumn<Budget>("action", "When it is used up", b => Context.Loc.T(BudgetWords.Action(b.Action))) { Weight = 2, MinWidth = 14 });
            Grid.EmptyText = "No budget is set, so nothing is limited.";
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
        /// Everything about a budget, in sentences.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="budget"/> is null.</exception>
        public void Explain(Budget budget)
        {
            ArgumentNullException.ThrowIfNull(budget);
            List<string> lines = new List<string>
            {
                Context.Loc.T(BudgetWords.Measure(budget.Measure)) + ", " + Context.Loc.T(BudgetWords.Period(budget.Period)),
                Context.Loc.T("Used") + ": " + BudgetWords.Used(Context.Loc, budget),
                Context.Loc.T("When it is used up") + ": " + Context.Loc.T(BudgetWords.Action(budget.Action))
            };
            if (!String.IsNullOrEmpty(budget.Reason)) lines.Add(Context.Loc.T("Reason") + ": " + budget.Reason);
            if (budget.Status?.PeriodEndUtc != null) lines.Add(Context.Loc.T("Starts again") + ": " + EntityUi.Date(Context, budget.Status.PeriodEndUtc));
            if (!String.IsNullOrEmpty(budget.SetByUserId)) lines.Add(Context.Loc.T("Set by") + ": " + Context.Names.Person(budget.SetByUserId));
            if (!String.IsNullOrEmpty(budget.Status?.Note)) lines.Add("\n" + Context.Loc.T("In the server's words") + ":\n" + budget.Status.Note);
            ScreenOps.ShowText(Context, Dialogs.Name(budget), String.Join("\n", lines));
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(Budget row)
        {
            Explain(row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Budget row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem("Explain", () => Explain(row), "Enter"),
                new ActionMenuItem("Change Amount", () => Dialogs.Change(row, Refresh), "e"),
                new ActionMenuItem("Clear Budget", () => Dialogs.Clear(row, Refresh), "x") { Destructive = true }
            };
            if (!String.IsNullOrEmpty(row.Status?.FreezeId)) items.Add(new ActionMenuItem("Freezes", () => Context.Navigate(TabLinks.FreezesPath)));
            if (row.Scope == BudgetScopeEnum.Lineage && !String.IsNullOrEmpty(row.ScopeId)) items.Add(new ActionMenuItem("Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(row.ScopeId))));
            return items.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(Budget row)
        {
            return Context.Loc.T("Budget") + ": " + row.Id;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".set", "Set A Budget", () => Dialogs.Open(Refresh), () => true, "n"),
                Command(ScreenKey + ".change", "Change Amount", () => { if (Grid.Current != null) Dialogs.Change(Grid.Current, Refresh); }, () => Grid.Current != null, "e"),
                Command(ScreenKey + ".clear", "Clear Budget", () => { if (Grid.Current != null) Dialogs.Clear(Grid.Current, Refresh); }, () => Grid.Current != null, "x")
            };
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<Budget>> LoadAsync(GridQuery query, CancellationToken token)
        {
            BudgetEnumerateRequest request = new BudgetEnumerateRequest();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Budget>? page = await Context.Client.Budgets.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<Budget>() : new GridPage<Budget>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
