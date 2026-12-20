namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Which vessels of a fleet use what another one publishes.
    /// </summary>
    public class FleetDependenciesPanel
    {
        #region Public-Members

        /// <summary>
        /// The uses. Never null.
        /// </summary>
        public ArmadaGrid<FleetDependency> Grid { get; } = new ArmadaGrid<FleetDependency>(d => d.VesselId + "|" + d.PackageName + "|" + d.ManifestPath);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly string _FleetId;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="fleetId">Fleet.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FleetDependenciesPanel(TuiContext context, string fleetId)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _FleetId = fleetId ?? throw new ArgumentNullException(nameof(fleetId));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "No vessel of this fleet uses what another one publishes. Press s to read their package files.";
            Grid.AddColumn(new GridColumn<FleetDependency>("vessel", "Vessel", d => d.VesselName ?? d.VesselId) { Weight = 2, MinWidth = 12, Primary = true, Style = (d, t) => t.Link });
            Grid.AddColumn(new GridColumn<FleetDependency>("uses", "Uses package", d => d.PackageName + (String.IsNullOrEmpty(d.VersionSpec) ? "" : " " + d.VersionSpec)) { Weight = 3, MinWidth = 14 });
            Grid.AddColumn(new GridColumn<FleetDependency>("from", "Published by", d => d.PublisherVesselName ?? d.PublisherVesselId ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<FleetDependency>("circle", "In a circle", d => context.Loc.T(d.InCycle ? "Yes" : "No")) { Width = 11, Style = (d, t) => d.InCycle ? t.Warning : t.Muted });
            Grid.AddColumn(new GridColumn<FleetDependency>("file", "File", d => d.ManifestPath) { Weight = 2, MinWidth = 10, DefaultVisible = false });
            Grid.Activated += (s, d) => context.Navigate("/vessels/" + Uri.EscapeDataString(d.VesselId));
            Grid.Loader = async (query, token) =>
            {
                EnumerationQuery request = new EnumerationQuery();
                request.CopyPagingFrom(query.Paging);
                EnumerationResult<FleetDependency>? page = await context.Client.Fleets.ListDependenciesAsync(_FleetId, request, token).ConfigureAwait(false);
                return page == null ? new GridPage<FleetDependency>() : new GridPage<FleetDependency>(page.Objects, page.TotalRecords);
            };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the package files of every vessel of the fleet again.
        /// </summary>
        public void Scan()
        {
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "Reading the package files of the fleet.");
            ScreenOps.Run(_Context, () => _Context.Client.Fleets.ScanDependenciesAsync(_FleetId), result =>
            {
                Grid.Reload();
                if (result == null) return;
                if (result.Unread.Count == 0) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{count}} vessels read.", LocalizationArgs.Of("count", result.Scanned));
                else ScreenOps.ShowText(_Context, _Context.Loc.T("Not everything could be read"), String.Join("\n", result.Unread.Select(u => "- " + u)));
            }, "The package files could not be read.");
        }

        #endregion
    }
}
