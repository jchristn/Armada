namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Freezes;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Freezes: what is frozen now and was frozen before, who froze it and why. A person can freeze and release here.
    /// Not thread-safe.
    /// </summary>
    public class FreezesScreen : GridScreen<Freeze>
    {
        #region Public-Members

        /// <summary>
        /// Only the freezes in force.
        /// </summary>
        public ToggleField ActiveOnly { get; } = new ToggleField(true);

        /// <summary>
        /// The dialogs.
        /// </summary>
        public FreezeDialogs Dialogs { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public FreezesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Freezes", "A freeze stops new work until somebody releases it.", "freezes", f => f.Id)
        {
            Dialogs = new FreezeDialogs(context);
            Header.AddButton("Freeze", () => Dialogs.Ask(), "F4");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            FilterStrip filters = new FilterStrip();
            filters.Add("Only the ones in force", ActiveOnly, 9);
            ActiveOnly.ValueChanged += (s, e) => Grid.GoToPage(1);
            AddFixed(filters, w => filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<Freeze>("scope", "What is frozen", f => FreezeText.Scope(Context.Loc, f.Scope, f.Scope == FreezeScopeEnum.Lineage ? f.ScopeId : Context.Names.Employee(f.ScopeId))) { Weight = 3, MinWidth = 18, Primary = true });
            Grid.AddColumn(new GridColumn<Freeze>("reason", "Reason", f => f.Reason) { Weight = 3, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<Freeze>("by", "Placed by", PlacedBy) { Width = 14 });
            Grid.AddColumn(new GridColumn<Freeze>("createdUtc", "Since", f => ScreenOps.Relative(Context, f.CreatedUtc)) { Width = 10, Style = (f, t) => t.Muted });
            Grid.AddColumn(new GridColumn<Freeze>("released", "Released", f => ScreenOps.Relative(Context, f.ReleasedUtc)) { Width = 10, Style = (f, t) => t.Muted });
            Grid.EmptyText = "Nothing is frozen.";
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
        protected override void OnActivate(Freeze row)
        {
            ShowRowMenu(row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(Freeze row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            if (MayRelease(row)) items.Add(new ActionMenuItem("Release Freeze", () => Dialogs.Release(row, Refresh), "r"));
            if (row.Scope == FreezeScopeEnum.Lineage && !String.IsNullOrEmpty(row.ScopeId)) items.Add(new ActionMenuItem("Open Lineage", () => Context.Navigate("/lineages/" + Uri.EscapeDataString(row.ScopeId))));
            return items.Concat(base.RowMenu(row));
        }

        /// <inheritdoc />
        protected override string JsonTitle(Freeze row)
        {
            return Context.Loc.T("Freeze") + ": " + row.Id;
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".release", "Release Freeze", () => { if (MayRelease(Grid.Current)) Dialogs.Release(Grid.Current, Refresh); }, () => MayRelease(Grid.Current), "r") };
        }

        #endregion

        #region Private-Methods

        private static bool MayRelease([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] Freeze? freeze)
        {
            return freeze != null && !freeze.ReleasedUtc.HasValue && freeze.MayRelease != false;
        }

        private string PlacedBy(Freeze freeze)
        {
            if (freeze.PlacedBy == FreezePlacerEnum.Person) return Context.Names.Person(freeze.PlacedByUserId) ?? Context.Loc.T("A person");
            if (!String.IsNullOrEmpty(freeze.PlacedByEmployeeId)) return Context.Names.Employee(freeze.PlacedByEmployeeId)!;
            return freeze.Guard.HasValue ? Context.Loc.T("Armada's limits") : Context.Loc.T(freeze.PlacedBy.ToString());
        }

        private async Task<GridPage<Freeze>> LoadAsync(GridQuery query, CancellationToken token)
        {
            FreezeEnumerateRequest request = new FreezeEnumerateRequest { Status = ActiveOnly.Value ? "Active" : null };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<Freeze>? page = await Context.Client.Freezes.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<Freeze>() : new GridPage<Freeze>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
