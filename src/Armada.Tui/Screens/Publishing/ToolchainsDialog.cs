namespace Armada.Tui.Screens.Publishing
{
    using System;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The tools publishing relies on, with their versions, on every host.
    /// </summary>
    public static class ToolchainsDialog
    {
        #region Public-Methods

        /// <summary>
        /// Show the list. An administrator's opening asks the hosts again first.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <returns>The viewer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static ViewerModal Show(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArmadaGrid<HostToolchain> grid = new ArmadaGrid<HostToolchain>(t => t.HostId + "|" + t.Tool) { MultiSelect = false, Dispatcher = context.Dispatcher, ModalHost = context.Modals };
            grid.EmptyText = "No host has said yet which tools it has.";
            grid.AddColumn(new GridColumn<HostToolchain>("host", "Host", t => t.HostName) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<HostToolchain>("tool", "Tool", t => t.Tool) { Weight = 2, MinWidth = 10, Primary = true });
            grid.AddColumn(new GridColumn<HostToolchain>("version", "Version", t => t.Available ? t.Version ?? context.Loc.T("Installed") : context.Loc.T("Missing")) { Weight = 2, MinWidth = 10, Style = (t, theme) => t.Available ? theme.Text : theme.Warning });
            grid.AddColumn(new GridColumn<HostToolchain>("asked", "Asked", t => ScreenOps.Relative(context, t.ProbedUtc)) { Width = 10, Style = (t, theme) => theme.Muted });
            grid.Loader = async (query, token) =>
            {
                EnumerationQuery paging = new EnumerationQuery();
                paging.CopyPagingFrom(query.Paging);
                EnumerationResult<HostToolchain>? page = await context.Client.Harbors.ListToolchainsAsync(null, paging, token).ConfigureAwait(false);
                return page == null ? new GridPage<HostToolchain>() : new GridPage<HostToolchain>(page.Objects, page.TotalRecords);
            };
            ViewerModal modal = new ViewerModal("Tools on each host", grid, context.Loc, context.Theme.Current);
            context.Modals.Show(modal);
            grid.Reload();
            if (SecretGrantDialogs.CanManage(context)) ScreenOps.Quiet(context, () => context.Client.Harbors.ProbeToolchainsAsync(), _ => grid.Reload());
            return modal;
        }

        #endregion
    }
}
