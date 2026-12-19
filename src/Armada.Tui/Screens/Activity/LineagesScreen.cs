namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Activity, Lineages: each request with all the work that came from it, newest first. Not thread-safe.
    /// </summary>
    public class LineagesScreen : GridScreen<Lineage>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// State filter, or empty for all.
        /// </summary>
        public SelectField<string> StateFilter { get; } = new SelectField<string>();

        /// <summary>
        /// Started-by filter, or empty for all.
        /// </summary>
        public SelectField<string> RootFilter { get; } = new SelectField<string>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public LineagesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Lineages", "Each request, with all the work that came from it.", "lineages", l => l.Id)
        {
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Fill(StateFilter, "State", Enum.GetValues<LineageStateEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(s.ToString()))));
            Fill(RootFilter, "Started by", Enum.GetValues<LineageRootKindEnum>().Select(k => new SelectOption<string>(k.ToString(), context.Loc.T(LineageText.Root(k)))));
            Filters.Add("State", StateFilter, 14);
            Filters.Add("Started by", RootFilter, 22);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<Lineage>("title", "Lineage", l => LineageText.Title(Context.Loc, l)) { Weight = 2, MinWidth = 20, Primary = true, Style = (l, t) => t.Link });
            Grid.AddColumn(new GridColumn<Lineage>("root", "Started by", l => Context.Loc.T(LineageText.Root(l.RootKind))) { Width = 14 });
            Grid.AddColumn(new GridColumn<Lineage>("state", "State", l => Context.Loc.T(l.State.ToString())) { Width = 8, Style = (l, t) => l.State == LineageStateEnum.Frozen ? t.Warning : t.Text });
            Grid.AddColumn(new GridColumn<Lineage>("missions", "Missions", l => Context.Loc.FormatNumber(l.MissionCount)) { Width = 9 });
            Grid.AddColumn(new GridColumn<Lineage>("turns", "Turns", l => Context.Loc.FormatNumber(l.TurnCount)) { Width = 7 });
            Grid.AddColumn(new GridColumn<Lineage>("active", "Last activity", l => ScreenOps.Relative(Context, l.LastActivityUtc)) { Width = 12, Style = (l, t) => t.Muted });
            Grid.EmptyText = "No work was started yet.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void OnActivate(Lineage row)
        {
            Context.Navigate("/lineages/" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Lineage row)
        {
            return new List<ActionMenuItem>
            {
                new ActionMenuItem("Open|verb", () => OnActivate(row), "Enter"),
                new ActionMenuItem("Agent Acts", () => Context.Navigate(TabLinks.AgentActs(null, row.Id)))
            }.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(Lineage row)
        {
            return Context.Loc.T("Lineage") + ": " + LineageText.Title(Context.Loc, row);
        }

        #endregion

        #region Private-Methods

        private void Fill(SelectField<string> field, string title, IEnumerable<SelectOption<string>> options)
        {
            field.ModalHost = Context.Modals;
            field.PickerTitle = title;
            field.Options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("All")) }.Concat(options).ToList();
            field.SetValue("");
            field.ValueChanged += (s, e) => Grid.GoToPage(1);
        }

        private async Task<GridPage<Lineage>> LoadAsync(GridQuery query, CancellationToken token)
        {
            LineageEnumerateRequest request = new LineageEnumerateRequest
            {
                Status = String.IsNullOrEmpty(StateFilter.Value) ? null : StateFilter.Value,
                RootKind = String.IsNullOrEmpty(RootFilter.Value) ? null : Enum.Parse<LineageRootKindEnum>(RootFilter.Value)
            };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Lineage>? page = await Context.Client.Lineages.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<Lineage>() : new GridPage<Lineage>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
