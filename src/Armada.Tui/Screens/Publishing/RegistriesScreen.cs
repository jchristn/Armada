namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Delivery, Registries: where packages go, how each key stands, and a question to the registry about a version.
    /// </summary>
    public class RegistriesScreen : GridScreen<PackageRegistry>
    {
        #region Private-Members

        private readonly RegistryDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route match.</param>
        /// <param name="context">TUI context.</param>
        public RegistriesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Registries", "Where releases publish packages, and the key for each.", "registries", r => r.Id)
        {
            _Dialogs = new RegistryDialogs(context);
            if (SecretGrantDialogs.CanManage(context)) Header.AddButton("Add a registry", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<PackageRegistry>("name", "Name", r => r.Name + (r.Enabled ? "" : " (" + Context.Loc.T("Off") + ")")) { Weight = 2, MinWidth = 12, Primary = true, Style = (r, t) => r.Enabled ? t.Link : t.Muted });
            Grid.AddColumn(new GridColumn<PackageRegistry>("kind", "Kind", r => PublishingText.Kind(Context.Loc, r.Kind)) { Width = 18 });
            Grid.AddColumn(new GridColumn<PackageRegistry>("packages", "Packages", r => PublishingText.Packages(r)) { Weight = 3, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<PackageRegistry>("key", "Key", r => PublishingText.Key(Context.Loc, r, Context.Clock.UtcNow, out _)) { Width = 18, Style = (r, t) => { PublishingText.Key(Context.Loc, r, Context.Clock.UtcNow, out StatusSeverityEnum severity); return StatusBadge.Style(severity, t); } });
            Grid.AddColumn(new GridColumn<PackageRegistry>("url", "Address", r => r.Url) { Weight = 3, MinWidth = 14, DefaultVisible = false, Style = (r, t) => t.Muted });
            Grid.EmptyText = SecretGrantDialogs.CanManage(context) ? "No registry yet. Press n to say where your packages go, such as NuGet, npm or a container registry." : "No registry yet. An administrator can add one.";
            Grid.MultiSelect = false;
            Grid.Loader = LoadAsync;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            Scope.Focus(Grid);
            Grid.Reload();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc/>
        protected override void OnActivate(PackageRegistry row)
        {
            Context.Navigate(TabLinks.Registry(row.Id));
        }

        /// <inheritdoc/>
        protected override IEnumerable<ActionMenuItem> RowMenu(PackageRegistry row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("View Detail", () => OnActivate(row), "Enter"), new ActionMenuItem("Ask about a version", () => _Dialogs.Probe(row), "k") };
            if (SecretGrantDialogs.CanManage(Context))
            {
                items.Add(new ActionMenuItem("Edit", () => _Dialogs.Open(row, _ => Refresh()), "e"));
                items.Add(new ActionMenuItem("Remove", () => OnDeleteRow(row), "Del") { Destructive = true });
            }

            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc/>
        protected override string JsonTitle(PackageRegistry row)
        {
            return Context.Loc.T("Registry") + ": " + row.Name;
        }

        /// <inheritdoc/>
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc/>
        protected override bool CanCreate()
        {
            return SecretGrantDialogs.CanManage(Context);
        }

        /// <inheritdoc/>
        protected override void OnCreate()
        {
            _Dialogs.Open(null, r => Context.Navigate(TabLinks.Registry(r.Id)));
        }

        /// <inheritdoc/>
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc/>
        protected override bool CanDeleteRows()
        {
            return SecretGrantDialogs.CanManage(Context) && Grid.Current != null;
        }

        /// <inheritdoc/>
        protected override void OnDeleteRow(PackageRegistry row)
        {
            _Dialogs.Remove(row, Refresh);
        }

        /// <inheritdoc/>
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".probe", "Ask about a version", () => { if (Grid.Current != null) _Dialogs.Probe(Grid.Current); }, () => Grid.Current != null, "k"),
                Command(ScreenKey + ".edit", "Edit", () => { if (Grid.Current != null) _Dialogs.Open(Grid.Current, _ => Refresh()); }, CanDeleteRows, "e")
            };
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<PackageRegistry>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<PackageRegistry>? page = await Context.Client.Registries.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<PackageRegistry>() : new GridPage<PackageRegistry>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
