namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Docks (W4.8, the Docks tab of <c>/captains</c>), the dashboard's Docks page: server paging with the admin user
    /// scope, the search, sortable branch, active, and created, Delete Selected, and the row
    /// menu (View Detail, View JSON, the vessel and captain links, copy branch, Delete with worktree cleanup).
    /// Not thread-safe.
    /// </summary>
    public class DocksScreen : OpsListScreen<Dock>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string? Subtitle
        {
            get { return "Git worktrees provisioned for captains. Docks are system-managed and track branch activity."; }
        }

        /// <summary>
        /// Search in branch, worktree path and ID, over all docks.
        /// </summary>
        public TextInput Search { get; }

        /// <summary>
        /// User scope filter (admins only).
        /// </summary>
        public SelectField<string>? UserScope { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public DocksScreen(RouteMatch route, TuiContext context)
            : base(route, context, d => d.Id, "DocksScreen", "Docks")
        {
            Grid.EmptyText = "No docks found.";
            Reference.Ensure("vessels", "captains");
            UserScope = UserScopeFilter();
            Search = TextFilter("Search", 28, "Branch, path or ID", true);

            Column("id", "ID", d => d.Id, 0, 26);
            Column("vessel", "Vessel", d => Reference.VesselName(d.VesselId), 2);
            Column("captain", "Captain", d => Reference.CaptainName(d.CaptainId), 2);
            Column("branchName", "Branch", d => String.IsNullOrEmpty(d.BranchName) ? "-" : d.BranchName!, 3, null, d => (d.BranchName ?? "").ToLowerInvariant());
            Column("worktreePath", "Worktree Path", d => String.IsNullOrEmpty(d.WorktreePath) ? "-" : d.WorktreePath!, 4);
            Column("active", "Active", d => Tr(d.Active ? "Yes" : "No"), 0, 7, d => d.Active ? 1 : 0);
            Column("createdUtc", "Created", d => Context.Loc.FormatRelative(d.CreatedUtc, Context.Clock.UtcNow), 0, 14, d => d.CreatedUtc);

            OpsScreenAction bulk = new OpsScreenAction("delete-selected", "Delete Selected", BulkDelete, "D", () => Grid.Marked.Count > 0);
            bulk.DynamicLabel = () => Tr("Delete Selected") + " (" + Grid.Marked.Count + ")";
            bulk.Danger = true;
            ScreenActions.Add(bulk);

            RowActions.Add(new OpsAction<Dock>("view", "View Detail", d => OpenRow(d), "o"));
            RowActions.Add(new OpsAction<Dock>("json", "View JSON", d => ShowJson(Tr("Dock") + ": " + d.Id, d), "j"));
            RowActions.Add(new OpsAction<Dock>("vessel", "Open Vessel", d => Context.Navigate("/vessels/" + Uri.EscapeDataString(d.VesselId)), "v", d => !String.IsNullOrEmpty(d.VesselId)));
            RowActions.Add(new OpsAction<Dock>("captain", "Open Captain", d => Context.Navigate("/captains/" + Uri.EscapeDataString(d.CaptainId!)), "C", d => !String.IsNullOrEmpty(d.CaptainId)));
            RowActions.Add(new OpsAction<Dock>("copy-id", "Copy ID", d => Copy(d.Id, "Dock ID"), "y"));
            RowActions.Add(new OpsAction<Dock>("copy-branch", "Copy branch", d => Copy(d.BranchName, "Branch"), "Y", d => !String.IsNullOrEmpty(d.BranchName)));
            OpsAction<Dock> delete = new OpsAction<Dock>("delete", "Delete", Delete, "del");
            delete.Danger = true;
            RowActions.Add(delete);

            Start("createdUtc", true);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override async Task<GridPage<Dock>> FetchAsync(GridQuery query, CancellationToken token)
        {
            ArmadaPageQuery q = new ArmadaPageQuery(query.Paging);
            q.With("search", Search.Value.Trim());
            q.With("userId", UserScope?.Value);
            EnumerationResult<Dock>? result = await Context.Client.Docks.ListAsync(q, token).ConfigureAwait(false);
            List<Dock> rows = result?.Objects ?? new List<Dock>();
            return new GridPage<Dock>(rows, result?.TotalRecords ?? rows.Count);
        }

        /// <inheritdoc />
        protected override void OnLoaded(IReadOnlyList<Dock> rows)
        {
            Grid.EmptyText = String.IsNullOrWhiteSpace(Search.Value) ? "No docks found." : "No docks match the current filters.";
        }

        /// <inheritdoc />
        protected override void OpenRow(Dock row)
        {
            Context.Navigate("/docks/" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override string RowTitle(Dock row)
        {
            return Tr("Dock") + ": " + (String.IsNullOrEmpty(row.BranchName) ? row.Id : row.BranchName);
        }

        #endregion

        #region Private-Methods

        private void Delete(Dock dock)
        {
            Confirm("Delete Dock", Tr("Delete dock {{id}}? This will clean up the git worktree and cannot be undone.", LocalizationArgs.Of("id", dock.Id)), () =>
            {
                DeleteProgress.RunVoid(Context, "Deleting dock", t => Context.Client.Docks.DeleteAsync(dock.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Dock {{id}} deleted.", LocalizationArgs.Of("id", dock.Id)));
                    Refresh();
                }, "Delete failed.");
            }, "Delete");
        }

        private void BulkDelete()
        {
            List<string> ids = Grid.Marked.ToList();
            if (ids.Count == 0) return;
            Confirm("Delete Selected Docks", Tr("Delete {{count}} selected dock(s)? This will clean up the git worktrees and cannot be undone.", LocalizationArgs.Of("count", ids.Count)), () =>
            {
                Grid.ClearMarks();
                DeleteProgress.Run(Context, "{count, plural, one {Deleting # dock} other {Deleting # docks}}", async t =>
                {
                    int failed = 0;
                    foreach (string id in ids)
                    {
                        try { await Context.Client.Docks.DeleteAsync(id, t).ConfigureAwait(false); }
                        catch (ArmadaApiException) { failed++; }
                    }

                    return failed;
                }, failed =>
                {
                    int deleted = ids.Count - failed;
                    if (deleted > 0)
                    {
                        Toast(failed > 0 ? NotificationSeverityEnum.Warning : NotificationSeverityEnum.Success, failed > 0
                            ? Tr("Deleted {{deleted}} docks. {{failed}} failed.", LocalizationArgs.Of("deleted", deleted, "failed", failed))
                            : Tr("Deleted {{deleted}} docks.", LocalizationArgs.Of("deleted", deleted)));
                    }

                    if (failed > 0) ShowMessage(Tr("Deleted {{deleted}} docks, {{failed}} failed.", LocalizationArgs.Of("deleted", deleted, "failed", failed)));
                    Refresh();
                }, "Delete failed.", ids.Count);
            }, "Delete");
        }

        #endregion
    }
}
