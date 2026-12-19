namespace Armada.Tui.Screens.Tools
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
    /// Configuration, Tool Servers tab (<c>/configuration?tab=tool-servers</c>): the programs that give employees more tools,
    /// what each may do and whether it works. Not thread-safe.
    /// </summary>
    public class ToolServersScreen : GridScreen<ToolServer>
    {
        #region Private-Members

        private readonly ToolServerDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ToolServersScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Tool Servers", "More tools for employees. Each has only the ones you give it.", "tool-servers", s => s.Id)
        {
            _Dialogs = new ToolServerDialogs(context);
            if (ToolServerDialogs.CanManage(context)) Header.AddButton("Add a tool server", OnCreate, "n");
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<ToolServer>("name", "Name", s => s.Name) { Weight = 2, MinWidth = 12, Primary = true, Style = (s, t) => t.Link });
            Grid.AddColumn(new GridColumn<ToolServer>("effect", "Its tools", s => Context.Loc.T(ToolServerText.Effect(s.EffectClass))) { Width = 16, Style = (s, t) => s.EffectClass == Armada.Core.Enums.ToolServerEffectClassEnum.ReadOnly ? t.Text : t.Warning });
            Grid.AddColumn(new GridColumn<ToolServer>("health", "Last check", s => Context.Loc.T(ToolServerText.Health(s.Health))) { Width = 17, Style = (s, t) => StatusBadge.Style(ToolServerText.Severity(s.Health), t) });
            Grid.AddColumn(new GridColumn<ToolServer>("target", "Command or address", s => ToolServerText.Target(s)) { Weight = 3, MinWidth = 14, DefaultVisible = false, Style = (s, t) => t.Muted });
            Grid.AddColumn(new GridColumn<ToolServer>("description", "What it is for", s => String.IsNullOrEmpty(s.Description) ? "-" : s.Description) { Weight = 3, MinWidth = 12 });
            Grid.EmptyText = ToolServerDialogs.CanManage(context)
                ? "No tool server yet. Press n to add a program that gives employees more tools, such as a search or a ticket system."
                : "No tool server yet. An administrator can add one.";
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
        protected override void OnActivate(ToolServer row)
        {
            Context.Navigate(TabLinks.ToolServer(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(ToolServer row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("View Detail", () => OnActivate(row), "Enter") };
            if (ToolServerDialogs.CanManage(Context))
            {
                items.Add(new ActionMenuItem("Give to an employee", () => _Dialogs.GiveTo(row), "g"));
                items.Add(new ActionMenuItem("Check it now", () => _Dialogs.Probe(row, Refresh), "k"));
                items.Add(new ActionMenuItem("Edit", () => _Dialogs.Open(row, _ => Refresh()), "e"));
                items.Add(new ActionMenuItem("Remove", () => OnDeleteRow(row), "Del") { Destructive = true });
            }

            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(ToolServer row)
        {
            return Context.Loc.T("Tool server") + ": " + row.Name;
        }

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return ToolServerDialogs.CanManage(Context);
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            _Dialogs.Open(null, s => Context.Navigate(TabLinks.ToolServer(s.Id)));
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return Changeable();
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(ToolServer row)
        {
            _Dialogs.Remove(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".give", "Give to an employee", () => { if (Grid.Current != null) _Dialogs.GiveTo(Grid.Current); }, Changeable, "g"),
                Command(ScreenKey + ".probe", "Check it now", () => { if (Grid.Current != null) _Dialogs.Probe(Grid.Current, Refresh); }, Changeable, "k"),
                Command(ScreenKey + ".edit", "Edit", () => { if (Grid.Current != null) _Dialogs.Open(Grid.Current, _ => Refresh()); }, Changeable, "e")
            };
        }

        #endregion

        #region Private-Methods

        private bool Changeable()
        {
            return ToolServerDialogs.CanManage(Context) && Grid.Current != null;
        }

        private async Task<GridPage<ToolServer>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery();
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<ToolServer>? page = await Context.Client.ToolServers.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<ToolServer>() : new GridPage<ToolServer>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
