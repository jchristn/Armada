namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Captains (W4.7, the Captains tab of <c>/captains</c>), the dashboard's Captains page: every captain (admin user
    /// scope on the server), name, runtime, and state filters, sortable name, runtime, login (ML-8.5: the account, or the login name
    /// or Host default login), state, and created; the tier
    /// badge and quarantine tag; Delete Selected, Stop All (confirmed), and + Captain; and the row menu (View Detail,
    /// Start Planning for idle captains that support it, Open Login for bound captains, Edit, Duplicate, View Tools, View JSON, View Notifications,
    /// Stop, Recall, Restart, Delete). Refreshes on <c>captain.changed</c> and auto-refresh. Not thread-safe.
    /// </summary>
    public class CaptainsScreen : OpsListScreen<Captain>
    {
        private List<UsageSnapshotView> _UsageViews = new List<UsageSnapshotView>();
        private string? _UsageError;

        #region Public-Members

        /// <inheritdoc />
        public override string? Subtitle
        {
            get { return "AI agent harness processes that execute missions. Monitor state, current mission, and captain lifecycle."; }
        }

        /// <summary>
        /// Name filter.
        /// </summary>
        public TextInput NameFilter { get; }

        /// <summary>
        /// Runtime filter.
        /// </summary>
        public TextInput RuntimeFilter { get; }

        /// <summary>
        /// State filter.
        /// </summary>
        public TextInput StateFilter { get; }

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
        public CaptainsScreen(RouteMatch route, TuiContext context)
            : base(route, context, c => c.Id, "CaptainsScreen", "Captains")
        {
            Grid.EmptyText = "No captains configured.";
            Grid.PageSizes = new List<int> { 10, 25, 50, 100 };
            UserScope = UserScopeFilter();
            NameFilter = TextFilter("Name", 16, "Filter...");
            RuntimeFilter = TextFilter("Runtime", 12, "Filter...");
            StateFilter = TextFilter("State", 12, "Filter...");

            Column("active", "Active", c => c.Active ? "Yes" : "No", 1);
            Column("name", "Name", c => c.Name + (c.Tier.HasValue ? "  [" + Tr(c.Tier.Value.ToString()) + "]" : ""), 3, null, c => c.Name.ToLowerInvariant()).Pinned = true;
            Column("id", "ID", c => c.Id, 0, 26);
            Column("usage", "Usage", c => !c.UsageCaptureActive ? Tr("Capture disabled") : _UsageError ?? UsagePresentation.Headline(_UsageViews.Where(v => v.CaptainIds.Contains(c.Id)), Context.Clock.UtcNow, Context.Loc), 0, 25);
            RowActions.Add(new OpsAction<Captain>("usage", "View Usage", c => Context.Navigate("/captains/" + Uri.EscapeDataString(c.Id) + "?section=usage"), "U"));
            Grid.QueryChanged += (sender, query) => LoadUsage();
            SubscribeCoalesced("usage.snapshot", LoadUsage);
            Column("runtime", "Runtime", c => c.Runtime.ToString(), 0, 12, c => c.Runtime.ToString().ToLowerInvariant());
            Column("state", "State", StateText, 0, 28, c => c.State.ToString().ToLowerInvariant(), (c, t) => StatusBadge.Style(c.State, t));
            Column("mission", "Current Mission", c => String.Join(", ", c.ActiveMissionIds.Select(BuildText.Short)), 0, 16);
            Column("login", "Login", LoginText, 0, 26, c => LoginText(c).ToLowerInvariant(), (c, t) => c.Login != null && c.Login.Status != RuntimeLoginStatusEnum.SignedIn ? t.Warning : null);
            Column("heartbeat", "Heartbeat", c => c.LastHeartbeatUtc.HasValue ? Context.Loc.FormatRelative(c.LastHeartbeatUtc.Value, Context.Clock.UtcNow) : "-", 0, 14);
            Column("createdUtc", "Created", c => Context.Loc.FormatRelative(c.CreatedUtc, Context.Clock.UtcNow), 0, 14, c => c.CreatedUtc);

            OpsScreenAction bulk = new OpsScreenAction("delete-selected", "Delete Selected", BulkDelete, "D", () => Grid.Marked.Count > 0);
            bulk.DynamicLabel = () => Tr("Delete Selected") + " (" + Grid.Marked.Count + ")";
            bulk.Danger = true;
            ScreenActions.Add(bulk);
            OpsScreenAction stopAll = new OpsScreenAction("stop-all", "Stop All", StopAll, "X");
            stopAll.Danger = true;
            ScreenActions.Add(stopAll);
            ScreenActions.Add(new OpsScreenAction("new", "+ Captain", () => CaptainForm.Open(this, null, false, c => Refresh()), "n"));

            RowActions.Add(new OpsAction<Captain>("view", "View Detail", c => OpenRow(c), "o"));
            RowActions.Add(new OpsAction<Captain>("planning", "Start Planning", c => Context.Navigate(OpsHandoff.Planning(null, c.Id, null, null, null, null, null, null)), "P", CanStartPlanning));
            RowActions.Add(new OpsAction<Captain>("edit", "Edit", c => CaptainForm.Open(this, c, false, x => Refresh()), "e"));
            RowActions.Add(new OpsAction<Captain>("duplicate", "Duplicate", Duplicate, "u"));
            RowActions.Add(new OpsAction<Captain>("tools", "View Tools", c => CaptainTools.Show(this, c.Id, c.Name), "t"));
            RowActions.Add(new OpsAction<Captain>("json", "View JSON", c => ShowJson(Tr("Captain") + ": " + c.Name, c), "j"));
            RowActions.Add(new OpsAction<Captain>("notifications", "View Notifications", c => Context.Navigate("/inbox"), "i"));
            RowActions.Add(new OpsAction<Captain>("mission", "Open Mission", c => Context.Navigate("/missions/" + Uri.EscapeDataString(c.ActiveMissionIds[0])), "m", c => c.ActiveMissionIds.Count == 1));
            RowActions.Add(new OpsAction<Captain>("login", "Open Login", c => Context.Navigate("/captains/logins/" + Uri.EscapeDataString(c.LoginId!)), "L", c => !String.IsNullOrEmpty(c.LoginId)));
            RowActions.Add(new OpsAction<Captain>("copy-id", "Copy ID", c => Copy(c.Id, "Captain ID"), "y"));
            RowActions.Add(new OpsAction<Captain>("stop", "Stop", Stop, "x"));
            RowActions.Add(new OpsAction<Captain>("recall", "Recall", Recall, "R"));
            RowActions.Add(new OpsAction<Captain>("restart", "Restart", Restart, "r"));
            OpsAction<Captain> delete = new OpsAction<Captain>("delete", "Delete", Delete, "del");
            delete.Danger = true;
            RowActions.Add(delete);

            SubscribeCoalesced("captain.changed", Refresh);
            Start("name", false);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The dashboard's <c>canCaptainStartPlanning</c>: supports planning sessions and is idle.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <returns>True when Start Planning applies.</returns>
        public static bool CanStartPlanning(Captain captain)
        {
            return captain != null && captain.SupportsPlanningSessions && captain.State == CaptainStateEnum.Idle;
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override bool ServerPaging
        {
            get { return false; }
        }

        /// <inheritdoc />
        protected override async Task<GridPage<Captain>> FetchAsync(GridQuery query, CancellationToken token)
        {
            ArmadaPageQuery q = new ArmadaPageQuery();
            q.With("userId", UserScope?.Value);
            EnumerationResult<Captain>? result = await ArmadaPaging.ReadWholeAsync(q, Context.Client.Captains.ListAsync, token).ConfigureAwait(false);
            List<Captain> rows = result?.Objects ?? new List<Captain>();
            return new GridPage<Captain>(rows, rows.Count);
        }

        /// <inheritdoc />
        protected override IEnumerable<Captain> FilterLocal(IEnumerable<Captain> rows)
        {
            string name = NameFilter.Value.Trim();
            string runtime = RuntimeFilter.Value.Trim();
            string state = StateFilter.Value.Trim();
            return rows.Where(c =>
                (name.Length == 0 || c.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) &&
                (runtime.Length == 0 || c.Runtime.ToString().IndexOf(runtime, StringComparison.OrdinalIgnoreCase) >= 0) &&
                (state.Length == 0 || c.State.ToString().IndexOf(state, StringComparison.OrdinalIgnoreCase) >= 0));
        }

        /// <inheritdoc />
        protected override void OnLoaded(IReadOnlyList<Captain> rows)
        {
            _UsageCaptains = rows.ToList();
            if (Grid.PageSize > 100) Grid.SetPageSize(100);
            else LoadUsage();
            Grid.EmptyText = rows.Count == 0 ? "No captains configured." : "No captains match the current filters.";
        }

        /// <inheritdoc />
        private List<Captain> _UsageCaptains = new List<Captain>();
        private void LoadUsage()
        {
            List<string> ids = FilterLocal(_UsageCaptains).Skip((Grid.PageNumber - 1) * Grid.PageSize).Take(Math.Min(100, Grid.PageSize)).Select(c => c.Id).ToList();
            if (ids.Count == 0) return;
            Call((client, token) => client.Usage.GetLatestAsync(new UsageQuery { CaptainIds = ids, MaxResults = 100 }, token), result => { _UsageViews = result?.Objects ?? new List<UsageSnapshotView>(); _UsageError = null; }, null, error => { _UsageError = FailureText.Of(Context.Loc, "Usage could not be loaded.", error); });
        }

        /// <inheritdoc />
        protected override void OpenRow(Captain row)
        {
            Context.Navigate("/captains/" + Uri.EscapeDataString(row.Id));
        }

        /// <inheritdoc />
        protected override string RowTitle(Captain row)
        {
            return row.Name;
        }

        #endregion

        #region Private-Methods

        private string LoginText(Captain c)
        {
            if (c.Login == null) return String.IsNullOrEmpty(c.LoginId) ? Tr(CaptainForm.HostDefaultLabel) : c.LoginId!;
            // The account is what identifies the login at a glance; the login name stands in until it is verified.
            string text = String.IsNullOrEmpty(c.Login.AccountEmail) ? c.Login.Name : c.Login.AccountEmail!;
            if (c.Login.Status != RuntimeLoginStatusEnum.SignedIn) text += "  [" + Tr(RuntimeLoginText.StatusWords(c.Login.Status)) + "]";
            return text;
        }

        private string StateText(Captain c)
        {
            string text = StatusBadge.Label(c.State);
            if (c.State == CaptainStateEnum.Quarantined)
            {
                text += c.QuarantineUntilUtc.HasValue
                    ? "  [" + Tr("until {{time}}", LocalizationArgs.Of("time", Context.Loc.FormatRelative(c.QuarantineUntilUtc.Value, Context.Clock.UtcNow))) + "]"
                    : "  [" + Tr("quarantined") + "]";
            }

            if (c.HarborUpdateRecommended) text += "  [" + Tr("Harbor update recommended") + "]";

            return text;
        }

        private void Duplicate(Captain captain)
        {
            Call((c, t) => c.Captains.CreateAsync(CaptainForm.DuplicatePayload(captain), t), created =>
            {
                if (created == null) return;
                Toast(NotificationSeverityEnum.Success, Tr("Captain \"{{name}}\" duplicated.", LocalizationArgs.Of("name", created.Name)));
                Context.Navigate("/captains/" + Uri.EscapeDataString(created.Id));
            }, null, ex => ShowMessage(ex is ArmadaApiException api ? api.Message : Tr("Duplicate failed.")));
        }

        private void Stop(Captain captain)
        {
            Confirm("Stop Captain", Tr("Stop captain \"{{name}}\"? The captain process will be terminated.", LocalizationArgs.Of("name", captain.Name)), () =>
            {
                Run((c, t) => c.Captains.StopAsync(captain.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Captain \"{{name}}\" stopped.", LocalizationArgs.Of("name", captain.Name)));
                    Refresh();
                }, null, ex => ShowMessage(FailureText.Of(Context.Loc, "Stop failed.", ex)));
            }, "Stop");
        }

        private void Recall(Captain captain)
        {
            Confirm("Recall Captain", Tr("Recall captain \"{{name}}\"? The captain will be recalled from its current mission.", LocalizationArgs.Of("name", captain.Name)), () =>
            {
                Run((c, t) => c.Captains.RecallAsync(captain.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Captain \"{{name}}\" recalled.", LocalizationArgs.Of("name", captain.Name)));
                    Refresh();
                }, null, ex => ShowMessage(FailureText.Of(Context.Loc, "Recall failed.", ex)));
            }, "Recall");
        }

        private void Restart(Captain captain)
        {
            Confirm("Restart Captain", Tr("Restart captain \"{{name}}\"? The captain will be deleted and recreated with the same saved configuration.", LocalizationArgs.Of("name", captain.Name)), () =>
            {
                Run((c, t) => c.Captains.RestartAsync(captain.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Success, Tr("Captain \"{{name}}\" restarted.", LocalizationArgs.Of("name", captain.Name)));
                    Refresh();
                }, null, ex => ShowMessage(FailureText.Of(Context.Loc, "Restart failed.", ex)));
            }, "Restart");
        }

        private void Delete(Captain captain)
        {
            Confirm("Delete Captain", Tr("Delete captain \"{{name}}\"? This cannot be undone.", LocalizationArgs.Of("name", captain.Name)), () =>
            {
                DeleteProgress.RunVoid(Context, "Deleting captain", t => Context.Client.Captains.DeleteAsync(captain.Id, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Captain \"{{name}}\" deleted.", LocalizationArgs.Of("name", captain.Name)));
                    Refresh();
                }, "Delete failed.");
            }, "Delete");
        }

        // Stops everything with a freeze of the tenant. While one holds it, the same action releases it.
        private void StopAll()
        {
            Call((c, t) => c.Freezes.EnumerateAsync(new FreezeEnumerateRequest { Status = nameof(FreezeStateEnum.Active), MaxResults = 100 }, t), page =>
            {
                List<Freeze> active = (page?.Objects ?? new List<Freeze>()).Where(f => f.Scope == FreezeScopeEnum.Tenant || f.Scope == FreezeScopeEnum.Server).ToList();
                if (active.Count > 0)
                {
                    Confirm("Release Freeze", Tr("All work is frozen. Release it? Waiting missions start again."), () =>
                    {
                        Run(async (c, t) =>
                        {
                            foreach (Freeze freeze in active) await c.Freezes.ReleaseAsync(freeze.Id, null, t).ConfigureAwait(false);
                        }, () =>
                        {
                            Toast(NotificationSeverityEnum.Success, Tr("Freeze released."));
                            Refresh();
                        }, "Release failed.");
                    }, "Release");
                    return;
                }

                Confirm("Stop All Captains", Tr("Stop ALL captains? Running missions are cancelled, with what they did kept on their branches. All other work waits until the freeze is released."), () =>
                {
                    Call((c, t) => c.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Tenant, Cancel = true, Reason = "Stop All in the terminal UI" }, t), placed =>
                    {
                        Toast(NotificationSeverityEnum.Warning, placed != null && placed.Failures.Count > 0 ? String.Join(" ", placed.Failures) : Tr("All captains stopped. New work waits until you release the freeze."));
                        Refresh();
                    }, null, ex => ShowMessage(FailureText.Of(Context.Loc, "Stop all failed.", ex)));
                }, "Stop All");
            }, "Stop all failed.");
        }

        private void BulkDelete()
        {
            List<string> ids = Grid.Marked.ToList();
            if (ids.Count == 0) return;
            Confirm("Delete Selected Captains", Tr("Delete {{count}} selected captain(s)? This cannot be undone.", LocalizationArgs.Of("count", ids.Count)), () =>
            {
                Grid.ClearMarks();
                DeleteProgress.Run(Context, "{count, plural, one {Deleting # captain} other {Deleting # captains}}", async t =>
                {
                    int failed = 0;
                    foreach (string id in ids)
                    {
                        try { await Context.Client.Captains.DeleteAsync(id, t).ConfigureAwait(false); }
                        catch (ArmadaApiException) { failed++; }
                    }

                    return failed;
                }, failed =>
                {
                    int deleted = ids.Count - failed;
                    if (deleted > 0)
                    {
                        Toast(failed > 0 ? NotificationSeverityEnum.Warning : NotificationSeverityEnum.Success, failed > 0
                            ? Tr("Deleted {{deleted}} captains. {{failed}} failed.", LocalizationArgs.Of("deleted", deleted, "failed", failed))
                            : Tr("Deleted {{deleted}} captains.", LocalizationArgs.Of("deleted", deleted)));
                    }

                    if (failed > 0) ShowMessage(Tr("Deleted {{deleted}} captains, {{failed}} failed.", LocalizationArgs.Of("deleted", deleted, "failed", failed)));
                    Refresh();
                }, "Delete failed.", ids.Count);
            }, "Delete");
        }

        #endregion
    }
}
