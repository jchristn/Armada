namespace Armada.Tui.Screens.Workspaces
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
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The scratch workspaces: plain directories of missions that need files and no repository. Not thread-safe.
    /// </summary>
    public class ScratchWorkspacesScreen : GridScreen<ScratchWorkspace>
    {
        #region Public-Members

        /// <summary>
        /// Filters.
        /// </summary>
        public FilterStrip Filters { get; } = new FilterStrip();

        /// <summary>
        /// Status filter. Starts with the ones that have a directory.
        /// </summary>
        public SelectField<string> StatusFilter { get; } = new SelectField<string>();

        #endregion

        #region Private-Members

        private readonly ScratchDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ScratchWorkspacesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Scratch Workspaces", "Plain directories for missions that need files and no repository.", "scratch-workspaces", w => w.Id)
        {
            _Dialogs = new ScratchDialogs(context);
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            StatusFilter.ModalHost = context.Modals;
            StatusFilter.PickerTitle = "Status";
            StatusFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("All")) };
            StatusFilter.Options.AddRange(Enum.GetValues<ScratchWorkspaceStatusEnum>().Select(s => new SelectOption<string>(s.ToString(), context.Loc.T(ScratchText.Status(s)))));
            StatusFilter.SetValue("");
            StatusFilter.ValueChanged += (s, e) =>
            {
                if (Grid.PageNumber == 1) Grid.Reload();
                else Grid.GoToPage(1);
            };
            Filters.Add("Status", StatusFilter, 16);
            AddFixed(Filters, w => Filters.HeightFor(w));
            Grid.AddColumn(new GridColumn<ScratchWorkspace>("whose", "Used by", w => ScratchText.Whose(Context, w)) { Weight = 3, MinWidth = 12, Primary = true, Style = (w, t) => t.Link });
            Grid.AddColumn(new GridColumn<ScratchWorkspace>("kind", "What for", w => Context.Loc.T(ScratchText.Kind(w.Kind))) { Weight = 3, MinWidth = 15 });
            Grid.AddColumn(new GridColumn<ScratchWorkspace>("status", "Status", w => Context.Loc.T(ScratchText.Status(w.Status))) { Width = 12, Style = (w, t) => StatusBadge.Style(ScratchText.Severity(w.Status), t) });
            Grid.AddColumn(new GridColumn<ScratchWorkspace>("size", "Space used", w => ScratchText.Used(Context, w)) { Width = 18 });
            Grid.AddColumn(new GridColumn<ScratchWorkspace>("created", "Created", w => ScreenOps.Relative(Context, w.CreatedUtc)) { Width = 10, Style = (w, t) => t.Muted });
            Grid.AddColumn(new GridColumn<ScratchWorkspace>("expires", "Cleaned on", w => w.ExpiresUtc.HasValue ? Context.Loc.FormatDateTime(w.ExpiresUtc.Value) : "-") { Width = 17, Style = (w, t) => t.Muted });
            Grid.EmptyText = "No scratch workspace. A mission without a repository gets one when it needs files.";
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
        protected override void OnActivate(ScratchWorkspace row)
        {
            Context.Navigate(TabLinks.ScratchWorkspace(row.Id));
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(ScratchWorkspace row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem> { new ActionMenuItem("View Detail", () => OnActivate(row), "Enter") };
            if (!String.IsNullOrEmpty(row.MissionId)) items.Add(new ActionMenuItem("Open Mission", () => OpenMission(row), "m"));
            if (_Dialogs.CanChange(row)) items.Add(new ActionMenuItem("Clean up", () => OnDeleteRow(row), "Del") { Destructive = true });
            items.AddRange(base.RowMenu(row));
            return items;
        }

        /// <inheritdoc />
        protected override string JsonTitle(ScratchWorkspace row)
        {
            return Context.Loc.T("Scratch workspace") + ": " + ScratchText.Whose(Context, row);
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanDeleteRows()
        {
            return Grid.Current != null && _Dialogs.CanChange(Grid.Current);
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(ScratchWorkspace row)
        {
            _Dialogs.Clean(row, Refresh);
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand> { Command(ScreenKey + ".mission", "Open Mission", () => { if (Grid.Current != null) OpenMission(Grid.Current); }, () => !String.IsNullOrEmpty(Grid.Current?.MissionId), "m") };
        }

        #endregion

        #region Private-Methods

        private void OpenMission(ScratchWorkspace row)
        {
            Context.Navigate("/missions/" + Uri.EscapeDataString(row.MissionId!));
        }

        private async Task<GridPage<ScratchWorkspace>> LoadAsync(GridQuery query, CancellationToken token)
        {
            EnumerationQuery request = new EnumerationQuery { Status = String.IsNullOrEmpty(StatusFilter.Value) ? null : StatusFilter.Value };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<ScratchWorkspace>? page = await Context.Client.ScratchWorkspaces.EnumerateAsync(request, token).ConfigureAwait(false);
            return page == null ? new GridPage<ScratchWorkspace>() : new GridPage<ScratchWorkspace>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
