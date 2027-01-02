namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Voyages (W3.9, the Voyages tab of <c>/missions</c>), the dashboard's Voyages page: server paging with the
    /// user-scope filter, the search and status filters, sortable title and status, multi-select with Cancel
    /// Selected, + Voyage (Create Voyage), and the row menu (View Detail, View Status, View JSON, Cancel, Purge).
    /// Refreshes on <c>voyage.changed</c> and auto-refresh. Not thread-safe.
    /// </summary>
    public class VoyagesScreen : OpsListScreen<Voyage>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string? Subtitle
        {
            get { return "Batches of related missions dispatched together"; }
        }

        /// <summary>
        /// Search in title and ID, over all voyages.
        /// </summary>
        public TextInput Search { get; }

        /// <summary>
        /// Status filter.
        /// </summary>
        public SelectField<string> StatusFilter { get; }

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
        public VoyagesScreen(RouteMatch route, TuiContext context)
            : base(route, context, v => v.Id, "VoyagesScreen", "Voyages")
        {
            Grid.EmptyText = "No voyages found.";
            UserScope = UserScopeFilter();
            List<SelectOption<string>> statuses = new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Statuses")) };
            statuses.AddRange(Enum.GetNames<VoyageStatusEnum>().Select(s => new SelectOption<string>(s, Tr(StatusWords.Name(s)))));
            StatusFilter = SelectFilter("Status", statuses, 16, true);
            Search = TextFilter("Search", 24, "Title or ID", true);

            Column("title", "Title", v => v.Title, 4, null, v => v.Title);
            Column("id", "ID", v => v.Id, 0, 24);
            Column("status", "Status", v => StatusBadge.Label(v.Status, Context.Loc), 0, 14, v => v.Status.ToString(), (v, t) => StatusBadge.Style(v.Status, t));
            Column("landingMode", "Landing Mode", v => Tr(v.LandingMode?.ToString() ?? "Default") + " (" + Tr(LandingModeInfo.ForVoyage(v.LandingMode?.ToString()).Short) + ")", 1);
            GridColumn<Voyage> created = Column("createdUtc", "Created", v => Context.Loc.FormatRelative(v.CreatedUtc, Context.Clock.UtcNow), 0, 14, v => v.CreatedUtc);
            created.DefaultVisible = false;

            OpsScreenAction bulk = new OpsScreenAction("cancel-selected", "Cancel Selected", BulkCancel, "X", () => Grid.Marked.Count > 0);
            bulk.DynamicLabel = () => Tr("Cancel Selected") + " (" + Grid.Marked.Count + ")";
            bulk.Danger = true;
            ScreenActions.Add(bulk);
            ScreenActions.Add(new OpsScreenAction("new", "+ Voyage", () => Context.Navigate("/voyages/create"), "n"));

            RowActions.Add(new OpsAction<Voyage>("view", "View Detail", v => OpenRow(v), "o"));
            RowActions.Add(new OpsAction<Voyage>("status", "View Status", ViewStatus, "u"));
            RowActions.Add(new OpsAction<Voyage>("json", "View JSON", v => ShowJson(Context.Loc.T("Voyage") + ": " + v.Title, v), "j"));
            RowActions.Add(new OpsAction<Voyage>("copy-id", "Copy ID", v => Copy(v.Id, "Voyage ID"), "y"));
            OpsAction<Voyage> cancel = new OpsAction<Voyage>("cancel", "Cancel", v => Cancel(v), "x");
            cancel.Danger = true;
            RowActions.Add(cancel);
            OpsAction<Voyage> purge = new OpsAction<Voyage>("purge", "Purge", v => Purge(v), "del");
            purge.Danger = true;
            RowActions.Add(purge);

            SubscribeCoalesced("voyage.changed", Refresh);
            Start("createdUtc", true);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override async Task<GridPage<Voyage>> FetchAsync(GridQuery query, CancellationToken token)
        {
            ArmadaPageQuery q = new ArmadaPageQuery(query.Paging);
            q.With("search", Search.Value.Trim());
            q.With("status", StatusFilter.Value);
            q.With("userId", UserScope?.Value);
            EnumerationResult<Voyage>? result = await Context.Client.Voyages.ListAsync(q, token).ConfigureAwait(false);
            List<Voyage> rows = result?.Objects ?? new List<Voyage>();
            return new GridPage<Voyage>(rows, result?.TotalRecords ?? rows.Count);
        }

        /// <inheritdoc />
        protected override void OnLoaded(IReadOnlyList<Voyage> rows)
        {
            Grid.EmptyText = String.IsNullOrWhiteSpace(Search.Value) && String.IsNullOrEmpty(StatusFilter.Value) ? "No voyages found." : "No voyages match the current filters.";
        }

        /// <inheritdoc />
        protected override void OpenRow(Voyage row)
        {
            Context.Navigate("/voyages/" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override string RowTitle(Voyage row)
        {
            return row.Title;
        }

        #endregion

        #region Private-Methods

        private void ViewStatus(Voyage v)
        {
            Call((c, t) => c.Voyages.GetStatusAsync(v.Id, t), status => ShowJsonText(Tr("Voyage Status"), status?.Json ?? ""), null, ex => ShowMessage(FailureText.Of(Context.Loc, "Failed to load voyage status.", ex)));
        }

        private void Cancel(Voyage v)
        {
            Confirm("Cancel Voyage", Tr("Cancel voyage \"{{title}}\"? Missions that wait are cancelled. Missions that already run go on.", LocalizationArgs.Of("title", v.Title)), () =>
            {
                Call((c, t) => c.Voyages.CancelAsync(v.Id, t), result =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Voyage \"{{title}}\" cancelled.", LocalizationArgs.Of("title", v.Title)));
                    if (VoyageRemainderText.Of(Context.Loc, result) is string left) ScreenOps.ShowText(Context, "Cancelled, but not everything stopped", left);
                    Refresh();
                }, null, ex => ShowMessage(FailureText.Of(Context.Loc, "Cancel failed.", ex)));
            }, "Cancel Voyage");
        }

        private void Purge(Voyage v)
        {
            Confirm("Purge Voyage", Tr("Purge voyage \"{{title}}\"? This will permanently remove the voyage and all associated missions. This cannot be undone.", LocalizationArgs.Of("title", v.Title)), () =>
            {
                DeleteProgress.RunVoid(Context, "Purging voyage", t => Context.Client.Voyages.PurgeAsync(v.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Voyage \"{{title}}\" purged.", LocalizationArgs.Of("title", v.Title)));
                    Refresh();
                }, "Purge failed.");
            }, "Purge");
        }

        private void BulkCancel()
        {
            List<string> ids = Grid.Marked.ToList();
            if (ids.Count == 0) return;
            Confirm("Cancel Selected Voyages", Tr("Cancel {{count}} selected voyage(s)?", LocalizationArgs.Of("count", ids.Count)) + " " + Tr("Missions that wait are cancelled. Missions that already run go on."), () =>
            {
                Grid.ClearMarks();
                Call(async (c, t) =>
                {
                    List<VoyageCancelResult?> results = new List<VoyageCancelResult?>();
                    foreach (string id in ids)
                    {
                        try { results.Add(await c.Voyages.CancelAsync(id, t).ConfigureAwait(false)); }
                        catch (Armada.Client.ArmadaApiException) { }
                    }

                    return results;
                }, results =>
                {
                    int success = results?.Count ?? 0;
                    int failed = ids.Count - success;
                    string? left = VoyageRemainderText.Of(Context.Loc, (results ?? new List<VoyageCancelResult?>()).ToArray());
                    if (success > 0)
                    {
                        Toast(failed > 0 || left != null ? NotificationSeverityEnum.Warning : NotificationSeverityEnum.Success, failed > 0
                            ? Tr("Voyages cancelled: {{success}}. Failed: {{failed}}.", LocalizationArgs.Of("success", success, "failed", failed))
                            : Tr("Voyages cancelled: {{success}}.", LocalizationArgs.Of("success", success)));
                    }

                    if (failed > 0) ShowMessage(Tr("Voyages cancelled: {{success}}. Failed: {{failed}}.", LocalizationArgs.Of("success", success, "failed", failed)));
                    if (left != null) ScreenOps.ShowText(Context, "Cancelled, but not everything stopped", left);
                    Refresh();
                }, "Cancel failed.");
            }, "Cancel Voyages");
        }

        #endregion
    }
}
