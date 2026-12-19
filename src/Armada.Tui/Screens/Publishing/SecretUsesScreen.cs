namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Settings, Vault, Uses: which run received which secret, where and when. No value is shown.
    /// </summary>
    public class SecretUsesScreen : GridScreen<SecretUse>
    {
        #region Private-Members

        private readonly PublishingNames _Names = new PublishingNames();
        private readonly string? _SecretId;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route match.</param>
        /// <param name="context">TUI context.</param>
        public SecretUsesScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Uses", "Which run received which secret. It had the value until it ended.", "secret-uses", u => u.Id)
        {
            route.Query.TryGetValue("secret", out _SecretId);
            Header.AddButton("Refresh", Refresh, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            Grid.AddColumn(new GridColumn<SecretUse>("time", "Time", u => ScreenOps.Relative(Context, u.CreatedUtc)) { Width = 10, Style = (u, t) => t.Muted });
            Grid.AddColumn(new GridColumn<SecretUse>("secret", "Secret", u => u.SecretName) { Weight = 2, MinWidth = 12, Primary = true, Style = (u, t) => t.Link });
            Grid.AddColumn(new GridColumn<SecretUse>("employee", "Employee", u => Context.Names.Employee(u.EmployeeId) ?? "-") { Weight = 2, MinWidth = 12 });
            Grid.AddColumn(new GridColumn<SecretUse>("vessel", "Vessel", u => u.VesselId == null ? "-" : _Names.Vessels.TryGetValue(u.VesselId, out string? name) ? name : u.VesselId) { Weight = 2, MinWidth = 10 });
            Grid.AddColumn(new GridColumn<SecretUse>("host", "Host", u => SecretText.Host(Context.Loc, u.HarborId, _Names.Harbors)) { Weight = 1, MinWidth = 11 });
            Grid.AddColumn(new GridColumn<SecretUse>("ended", "Run ended", u => u.EndedUtc.HasValue ? ScreenOps.Relative(Context, u.EndedUtc) : Context.Loc.T("Still running")) { Width = 13, Style = (u, t) => u.EndedUtc.HasValue ? t.Muted : t.Info });
            Grid.AddColumn(new GridColumn<SecretUse>("run", "Run", u => u.RunId) { Width = 30, DefaultVisible = false, Style = (u, t) => t.Code });
            Grid.EmptyText = "No run has received a secret yet.";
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
        protected override void OnActivate(SecretUse row)
        {
            if (!String.IsNullOrEmpty(row.MissionId)) Context.Navigate("/missions/" + Uri.EscapeDataString(row.MissionId));
            else ShowRowMenu(row);
        }

        /// <inheritdoc/>
        protected override IEnumerable<ActionMenuItem> RowMenu(SecretUse row)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            if (!String.IsNullOrEmpty(row.MissionId)) items.Add(new ActionMenuItem("Open the mission", () => OnActivate(row), "Enter"));
            items.AddRange(base.RowMenu(row));
            return items;
        }

        #endregion

        #region Private-Methods

        private async Task<GridPage<SecretUse>> LoadAsync(GridQuery query, CancellationToken token)
        {
            SecretUseQuery request = new SecretUseQuery { SecretId = _SecretId };
            request.CopyPagingFrom(query.Paging);
            EnumerationResult<SecretUse>? page = await Context.Client.SecretGrants.EnumerateUsesAsync(request, token).ConfigureAwait(false);
            await _Names.ReadAsync(Context.Client, token).ConfigureAwait(false);
            return page == null ? new GridPage<SecretUse>() : new GridPage<SecretUse>(page.Objects, page.TotalRecords);
        }

        #endregion
    }
}
