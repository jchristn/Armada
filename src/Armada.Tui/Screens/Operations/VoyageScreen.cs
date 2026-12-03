namespace Armada.Tui.Screens.Operations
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
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// Voyage detail (W3.9, <c>/voyages/:id</c>), the dashboard's VoyageDetail page: actions (Run Check, Draft Release,
    /// Cancel Voyage while open or in progress, Retry Failed with a count, View JSON, Delete once finished), the
    /// status, details, configuration, captain assignments with fallback tier, timestamps, progress, and playbook
    /// snapshots or selections, the missions table (Diff, Log, Detail), the Failure tab, and the Cascade tab (the
    /// black box cascade graph as a tree: which failure took the others down, each mission with its status, failure
    /// kind, the edge that links it and its entry; Enter opens the entry, <c>m</c> the mission). Reloads on
    /// <c>voyage.changed</c> and <c>mission.changed</c>. Not thread-safe.
    /// </summary>
    public class VoyageScreen : OpsDetailScreen
    {
        #region Public-Members

        /// <summary>
        /// Voyage id.
        /// </summary>
        public string VoyageId { get; }

        /// <summary>
        /// Loaded voyage, or null.
        /// </summary>
        public Voyage? Voyage { get; private set; } = null;

        /// <summary>
        /// Mission counts of the voyage, or null before the first load.
        /// </summary>
        public VoyageProgress? Progress { get; private set; } = null;

        /// <summary>
        /// Missions on the page the table shows (the table pages the voyage's missions from the server).
        /// </summary>
        public List<Mission> Missions { get; private set; } = new List<Mission>();

        /// <summary>
        /// Playbook snapshots of the voyage's first mission (read from that mission's detail), or empty.
        /// </summary>
        public List<MissionPlaybookSnapshot> Snapshots { get; private set; } = new List<MissionPlaybookSnapshot>();

        /// <summary>
        /// Missions per page in the table.
        /// </summary>
        public const int MissionPageSize = 25;

        /// <summary>
        /// Overview panel.
        /// </summary>
        public OpsDocumentView Overview { get; } = new OpsDocumentView();

        /// <summary>
        /// Missions table.
        /// </summary>
        public ArmadaGrid<Mission> MissionGrid { get; }

        /// <summary>
        /// Mission actions.
        /// </summary>
        public MissionOps Ops { get; }

        /// <summary>
        /// Failure panel: the voyage's black box entry (user brief, recovery paths) with its own keys.
        /// </summary>
        public BlackBoxFailurePanel Failure { get; }

        /// <summary>
        /// Cascade panel: the voyage's black box cascade graph in tree order.
        /// </summary>
        public ArmadaGrid<BlackBoxCascadeRow> Cascade { get; }

        /// <summary>
        /// The loaded cascade graph, or null.
        /// </summary>
        public BlackBoxCascadeGraph? CascadeGraph { get; private set; } = null;

        /// <summary>
        /// Tree panel: the voyage's logical missions with their pipeline stages, children indented under their parent.
        /// </summary>
        public ArmadaGrid<MissionTreeRow> Tree { get; }

        /// <summary>
        /// The loaded mission tree, or null.
        /// </summary>
        public VoyageTree? MissionTree { get; private set; } = null;

        /// <summary>
        /// Why the voyage is not finished (R17-6.5), or null until loaded.
        /// </summary>
        public VoyageBlockerReport? Blockers { get; private set; } = null;

        #endregion

        #region Private-Members

        private bool _CascadeLoaded = false;
        private int _CascadeGeneration = 0;
        private bool _TreeLoaded = false;
        private int _TreeGeneration = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public VoyageScreen(RouteMatch route, TuiContext context)
            : base(route, context, "VoyageScreen", "Voyage")
        {
            VoyageId = route.Param("id") ?? "";
            Ops = new MissionOps(this);
            Reference.Ensure("vessels", "captains");
            Reference.Changed += (s, n) => Overview.Invalidate();

            MissionGrid = new ArmadaGrid<Mission>(m => m.Id);
            MissionGrid.MultiSelect = false;
            MissionGrid.PageSize = MissionPageSize;
            MissionGrid.Loader = LoadMissionsAsync;
            MissionGrid.EmptyText = "No missions in this voyage.";
            MissionGrid.ModalHost = context.Modals;
            MissionGrid.AddColumn(new GridColumn<Mission>("title", "Mission", m => m.Title + "  " + m.Id) { Weight = 4 });
            GridColumn<Mission> status = new GridColumn<Mission>("status", "Status", m => StatusBadge.Label(m.Status)) { Width = 16 };
            status.Style = (m, t) => StatusBadge.Style(m.Status, t);
            MissionGrid.AddColumn(status);
            MissionGrid.AddColumn(new GridColumn<Mission>("vessel", "Vessel", m => Reference.VesselName(m.VesselId)) { Weight = 2 });
            MissionGrid.AddColumn(new GridColumn<Mission>("captain", "Captain", m => Reference.CaptainName(m.CaptainId)) { Weight = 2 });
            MissionGrid.AddColumn(new GridColumn<Mission>("branch", "Branch", m => m.BranchName ?? "-") { Weight = 3 });
            MissionGrid.Activated += (s, m) => Context.Navigate("/missions/" + Uri.EscapeDataString(m.Id));

            Action("run-check", "Run Check", RunCheck, "k", () => Voyage != null, true);
            Action("draft-release", "Draft Release", DraftRelease, "R", () => Voyage != null, true);
            Action("cancel", "Cancel Voyage", Cancel, "x", () => Voyage != null && IsActive(Voyage.Status), true, true);
            OpsScreenAction retry = Action("retry-failed", "Retry Failed", RetryFailed, "F", () => FailedCount > 0, true);
            retry.DynamicLabel = () => Tr("Retry Failed") + " (" + FailedCount + ")";
            Action("json", "View JSON", () => ShowJson(Tr("Voyage: {{title}}", LocalizationArgs.Of("title", Voyage!.Title)), Voyage), "j", () => Voyage != null, true);
            Action("delete", "Delete", Delete, "del", () => Voyage != null && !IsActive(Voyage.Status), true, true);
            Action("mission-diff", "Diff", () => Ops.ViewDiff(MissionGrid.Current!.Id, Tr("Diff: {{title}}", LocalizationArgs.Of("title", MissionGrid.Current!.Title))), "d", OnMission);
            Action("mission-log", "Log", () => { Mission m = MissionGrid.Current!; Ops.ViewLog(m.Id, Tr("Log: {{title}}", LocalizationArgs.Of("title", m.Title))); }, "l", OnMission);
            Action("mission-detail", "Detail", () => Context.Navigate("/missions/" + Uri.EscapeDataString(MissionGrid.Current!.Id)), "o", OnMission);
            Action("copy-id", "Copy ID", () => Copy(VoyageId, "Voyage ID"), "y");
            Failure = new BlackBoxFailurePanel(this, BlackBoxPanelSourceEnum.Voyage, () => VoyageId);
            Failure.Changed = Load;
            MissionScreen.AddFailureActions(this, Failure);

            Cascade = new ArmadaGrid<BlackBoxCascadeRow>(r => r.Node.MissionId);
            Cascade.MultiSelect = false;
            Cascade.ShowPagingBar = false;
            Cascade.PageSize = 10000;
            Cascade.ModalHost = context.Modals;
            Cascade.EmptyText = "Open this tab to read the cascade.";
            Cascade.AddColumn(new GridColumn<BlackBoxCascadeRow>("mission", "Mission", r => new string(' ', r.Depth * 2) + (r.Depth > 0 ? "> " : "") + (r.Node.IsRoot ? "* " : "") + (String.IsNullOrEmpty(r.Node.Title) ? r.Node.MissionId : r.Node.Title + "  " + r.Node.MissionId)) { Weight = 5 });
            GridColumn<BlackBoxCascadeRow> cascadeStatus = new GridColumn<BlackBoxCascadeRow>("status", "Status", r => StatusBadge.Label(r.Node.Status)) { Width = 16 };
            cascadeStatus.Style = (r, t) => StatusBadge.Style(r.Node.Status, t);
            Cascade.AddColumn(cascadeStatus);
            Cascade.AddColumn(new GridColumn<BlackBoxCascadeRow>("kind", "Failure", r => r.Node.FailureKind ?? "-") { Width = 18 });
            Cascade.AddColumn(new GridColumn<BlackBoxCascadeRow>("edge", "Linked by", r => CascadeLinks(r)) { Weight = 3 });
            Cascade.AddColumn(new GridColumn<BlackBoxCascadeRow>("entry", "Entry", r => r.Node.EntryId ?? "-") { Weight = 2 });
            Cascade.Activated += (s, r) => OpenCascadeRow(r);
            PanelAction("cascade", "cascade-mission", "Open cascade mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(Cascade.Current!.Node.MissionId)), "m", () => Cascade.Current != null);
            PanelHint("cascade", "Enter", "Open entry");

            Tree = new ArmadaGrid<MissionTreeRow>(r => r.Mission.Id);
            Tree.MultiSelect = false;
            Tree.ShowPagingBar = false;
            Tree.PageSize = 10000;
            Tree.ModalHost = context.Modals;
            Tree.EmptyText = "Open this tab to read the mission tree.";
            Tree.AddColumn(new GridColumn<MissionTreeRow>("mission", "Mission", r => new string(' ', r.Depth * 2) + (r.Depth > 0 ? "> " : "") + MissionTreeText.BaseTitle(r.Mission.Title)) { Weight = 5 });
            GridColumn<MissionTreeRow> treeStatus = new GridColumn<MissionTreeRow>("status", "Status", r => StatusBadge.Label(r.Mission.Status)) { Width = 16 };
            treeStatus.Style = (r, t) => StatusBadge.Style(r.Mission.Status, t);
            Tree.AddColumn(treeStatus);
            Tree.AddColumn(new GridColumn<MissionTreeRow>("pipeline", "Pipeline", r => MissionTreeText.Pipeline(r)) { Weight = 4 });
            Tree.AddColumn(new GridColumn<MissionTreeRow>("branch", "Branch", r => Tr(MissionTreeText.Branch(r.Mission))) { Width = 18 });
            Tree.Activated += (s, r) => Context.Navigate("/missions/" + Uri.EscapeDataString(r.Mission.Id));
            PanelHint("tree", "Enter", "Open mission");

            Overview.Builder = BuildOverview;
            AddPanel("overview", "Overview", Overview);
            AddPanel("missions", "Missions", MissionGrid);
            AddPanel("tree", "Tree", Tree);
            AddPanel("failure", "Failure", Failure);
            AddPanel("cascade", "Cascade", Cascade);
            Tabs.SelectedChanged += (s, e) =>
            {
                if (ReferenceEquals(CurrentPanel, Failure)) Failure.Ensure();
                if (ReferenceEquals(CurrentPanel, Cascade) && !_CascadeLoaded) LoadCascade();
                if (ReferenceEquals(CurrentPanel, Tree) && !_TreeLoaded) LoadTree();
            };
            SubscribeCoalesced("blackbox.", () => { if (Failure.Loaded) Failure.Reload(); });

            SubscribeCoalesced("voyage.changed", Load);
            SubscribeCoalesced("mission.changed", Load);
            SubscribeCoalesced("voyage.blockers_changed", LoadBlockers);
            Load();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Missions with status Complete.
        /// </summary>
        public int CompletedCount
        {
            get { return CountOf(MissionStatusEnum.Complete); }
        }

        /// <summary>
        /// Missions in the voyage.
        /// </summary>
        public int TotalCount
        {
            get { return Progress?.TotalMissions ?? 0; }
        }

        /// <summary>
        /// Missions with status Failed.
        /// </summary>
        public int FailedCount
        {
            get { return CountOf(MissionStatusEnum.Failed); }
        }

        /// <inheritdoc />
        public override void Load()
        {
            bool initial = !Loaded;
            Call((c, t) => c.Voyages.GetDetailAsync(VoyageId, t), d =>
            {
                if (d == null || d.Voyage == null)
                {
                    if (initial) LoadError = Tr("Voyage not found.");
                    return;
                }

                Voyage = d.Voyage;
                Progress = d;
                MissionGrid.Reload();
                if (!String.IsNullOrEmpty(Voyage.LastBlackBoxEntryId) && (Failure.Entry == null || Failure.Entry.Id != Voyage.LastBlackBoxEntryId)) Failure.Reload();
                Loaded = true;
                LoadError = null;
                Heading = String.IsNullOrEmpty(Voyage.Title) ? Voyage.Id : Voyage.Title;
                Status = Voyage.Status.ToString();
                SubtitleText = Tr("Voyages") + " / " + Heading;
                Overview.Invalidate();
                LoadBlockers();
                if (_CascadeLoaded) LoadCascade();
                if (_TreeLoaded) LoadTree();
            }, null, ex =>
            {
                if (initial) LoadError = Tr("Failed to load voyage: {{message}}", LocalizationArgs.Of("message", ex.Message));
            });
        }

        /// <summary>
        /// Load (or reload) why the voyage is not finished into the Overview tab (R17-6.5). Advisory: a failed read keeps
        /// the last report.
        /// </summary>
        public void LoadBlockers()
        {
            Call((c, t) => c.Voyages.GetBlockersAsync(VoyageId, t), r =>
            {
                Blockers = r;
                Overview.Invalidate();
            }, null, ex => { });
        }

        /// <summary>
        /// Load (or reload) the mission tree into the Tree tab.
        /// </summary>
        public void LoadTree()
        {
            _TreeLoaded = true;
            int generation = ++_TreeGeneration;
            if (MissionTree == null) Tree.SetLoading();
            Call((c, t) => c.Concurrency.GetVoyageTreeAsync(VoyageId, t), tree =>
            {
                if (generation != _TreeGeneration) return;
                MissionTree = tree;
                List<MissionTreeRow> rows = tree == null ? new List<MissionTreeRow>() : MissionTreeText.Rows(tree.Roots);
                Tree.EmptyText = "No missions in this voyage.";
                Tree.SetLocalRows(rows);
                if (tree != null && tree.Truncated) Toast(NotificationSeverityEnum.Info, Tr("The tree shows the oldest {{count}} missions.", LocalizationArgs.Of("count", 1000)));
            }, null, ex =>
            {
                if (generation != _TreeGeneration) return;
                MissionTree = null;
                Tree.SetError(Tr("The mission tree could not be loaded: {{message}}", LocalizationArgs.Of("message", ex.Message)));
            });
        }

        /// <summary>
        /// Load (or reload) the cascade graph into the Cascade tab.
        /// </summary>
        public void LoadCascade()
        {
            _CascadeLoaded = true;
            int generation = ++_CascadeGeneration;
            Cascade.SetLoading();
            Call((c, t) => c.BlackBoxInsights.GetVoyageCascadeAsync(VoyageId, t), g =>
            {
                if (generation != _CascadeGeneration) return;
                CascadeGraph = g;
                List<BlackBoxCascadeRow> rows = g == null ? new List<BlackBoxCascadeRow>() : BlackBoxInsightText.CascadeRows(g);
                Cascade.EmptyText = "No missions in the cascade.";
                Cascade.SetLocalRows(rows);
                if (g != null && g.Truncated) Toast(NotificationSeverityEnum.Info, Tr("The cascade shows the first {{count}} missions.", LocalizationArgs.Of("count", g.Nodes.Count)));
            }, null, ex =>
            {
                if (generation != _CascadeGeneration) return;
                CascadeGraph = null;
                Cascade.SetError(ex is ArmadaApiException api && api.StatusCode == 404
                    ? Tr("No cascade: the voyage has no black box failures.")
                    : Tr("The cascade could not be loaded: {{message}}", LocalizationArgs.Of("message", ex.Message)));
            });
        }

        #endregion

        #region Private-Methods

        private int CountOf(MissionStatusEnum status)
        {
            if (Progress == null) return 0;
            return Progress.MissionCountsByStatus.TryGetValue(status.ToString(), out int n) ? n : 0;
        }

        private async Task<GridPage<Mission>> LoadMissionsAsync(GridQuery query, CancellationToken token)
        {
            ArmadaPageQuery page = new ArmadaPageQuery(query.PageNumber, query.PageSize).With("voyageId", VoyageId).With("order", EnumerationOrderEnum.CreatedAscending.ToString());
            EnumerationResult<Mission>? result = await Context.Client.Missions.ListAsync(page, token).ConfigureAwait(false);
            List<Mission> rows = result?.Objects ?? new List<Mission>();
            long total = result?.TotalRecords ?? rows.Count;
            List<MissionPlaybookSnapshot> snapshots = new List<MissionPlaybookSnapshot>();
            if (query.PageNumber == 1 && rows.Count > 0)
            {
                // List reads carry no playbook snapshots; the first mission's detail does (every mission of a voyage
                // gets the voyage's playbook selections).
                try
                {
                    Mission? first = await Context.Client.Missions.GetAsync(rows[0].Id, token).ConfigureAwait(false);
                    snapshots = first?.PlaybookSnapshots ?? new List<MissionPlaybookSnapshot>();
                }
                catch (ArmadaApiException)
                {
                    // The table still shows when the snapshot read fails.
                }
            }

            Context.Dispatcher.Post(() =>
            {
                Missions = rows;
                if (query.PageNumber == 1) Snapshots = snapshots;
                Overview.Invalidate();
            });
            return new GridPage<Mission>(rows, total);
        }

        private static bool IsActive(VoyageStatusEnum status)
        {
            return status == VoyageStatusEnum.Open || status == VoyageStatusEnum.InProgress;
        }

        private string CascadeLinks(BlackBoxCascadeRow row)
        {
            BlackBoxCascadeGraph? g = CascadeGraph;
            if (g == null) return "-";
            List<string> links = g.Edges.Where(e => e.ToMissionId == row.Node.MissionId).Select(e => e.Kind + " " + e.FromMissionId).ToList();
            return links.Count == 0 ? (row.Node.IsRoot ? Tr("root cause") : "-") : String.Join(", ", links);
        }

        private void OpenCascadeRow(BlackBoxCascadeRow row)
        {
            if (!String.IsNullOrEmpty(row.Node.EntryId)) Context.Navigate("/blackbox/" + Uri.EscapeDataString(row.Node.EntryId!));
            else Context.Navigate("/missions/" + Uri.EscapeDataString(row.Node.MissionId));
        }

        private bool OnMission()
        {
            return ReferenceEquals(CurrentPanel, MissionGrid) && MissionGrid.Current != null;
        }

        private string Name()
        {
            return Voyage == null ? VoyageId : (String.IsNullOrEmpty(Voyage.Title) ? Voyage.Id : Voyage.Title);
        }

        private void RunCheck()
        {
            if (Voyage == null) return;
            Dictionary<string, string> q = new Dictionary<string, string>(StringComparer.Ordinal);
            q["tab"] = "checks";
            q["prefill"] = "1";
            q["vesselId"] = Progress?.VesselId ?? Missions.FirstOrDefault()?.VesselId ?? "";
            q["voyageId"] = Voyage.Id;
            string? branch = Missions.FirstOrDefault()?.BranchName;
            if (!String.IsNullOrEmpty(branch)) q["branchName"] = branch!;
            q["label"] = Voyage.Title ?? "";
            Context.Navigate("/delivery" + RouteMatch.BuildQuery(q));
        }

        private void DraftRelease()
        {
            if (Voyage == null) return;
            Dictionary<string, string> q = new Dictionary<string, string>(StringComparer.Ordinal);
            q["prefill"] = "1";
            string? vessel = Progress?.VesselId ?? Missions.FirstOrDefault()?.VesselId;
            if (!String.IsNullOrEmpty(vessel)) q["vesselId"] = vessel!;
            // The release links the voyage; its missions follow from it, so the URL never lists every mission id.
            q["voyageIds"] = Voyage.Id;
            q["title"] = String.IsNullOrEmpty(Voyage.Title) ? "Voyage Release" : Voyage.Title + " Release";
            Context.Navigate("/releases/new" + RouteMatch.BuildQuery(q));
        }

        private void Cancel()
        {
            if (Voyage == null) return;
            string name = Name();
            Confirm("Cancel Voyage", Tr("Cancel this voyage? All pending missions will be cancelled."), () =>
            {
                Run((c, t) => c.Voyages.CancelAsync(VoyageId, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Voyage \"{{title}}\" cancelled.", LocalizationArgs.Of("title", name)));
                    Load();
                }, null, ex => ShowMessage(Tr("Cancel failed: {{message}}", LocalizationArgs.Of("message", ex.Message))));
            }, "Cancel Voyage");
        }

        private void Delete()
        {
            if (Voyage == null) return;
            string name = Name();
            Confirm("Delete Voyage", Tr("Permanently delete this voyage and all its missions? This cannot be undone."), () =>
            {
                DeleteProgress.RunVoid(Context, "Purging voyage", t => Context.Client.Voyages.PurgeAsync(VoyageId, t), () =>
                {
                    Toast(NotificationSeverityEnum.Warning, Tr("Voyage \"{{title}}\" deleted.", LocalizationArgs.Of("title", name)));
                    Context.Navigate("/missions?tab=voyages");
                }, "Delete failed.");
            }, "Delete");
        }

        private void RetryFailed()
        {
            int failedCount = FailedCount;
            if (failedCount == 0) return;
            Confirm("Retry Failed Missions", Tr("Retry {{count}} failed mission(s)? New missions will be created with the same parameters.", LocalizationArgs.Of("count", failedCount)), () =>
            {
                Run(async (c, t) =>
                {
                    // Read every failed mission explicitly, one bounded page at a time, before creating the retries
                    // (the new missions are Pending, so they never join the Failed pages being read).
                    List<Mission> failed = new List<Mission>();
                    for (int pageNumber = 1; ; pageNumber++)
                    {
                        ArmadaPageQuery fq = new ArmadaPageQuery(pageNumber, 100).With("voyageId", VoyageId).With("status", MissionStatusEnum.Failed.ToString());
                        EnumerationResult<Mission>? page = await c.Missions.ListAsync(fq, t).ConfigureAwait(false);
                        if (page == null || page.Objects.Count == 0) break;
                        failed.AddRange(page.Objects);
                        if (pageNumber >= page.TotalPages) break;
                    }

                    foreach (Mission m in failed)
                    {
                        Mission retry = new Mission(m.Title, m.Description);
                        retry.VesselId = m.VesselId;
                        retry.VoyageId = m.VoyageId;
                        retry.Priority = m.Priority;
                        await c.Missions.CreateAsync(retry, t).ConfigureAwait(false);
                    }
                }, () =>
                {
                    Toast(NotificationSeverityEnum.Success, Tr("Retried {{count}} failed mission(s).", LocalizationArgs.Of("count", failedCount)));
                    Load();
                }, null, ex => ShowMessage(Tr("Retry failed: {{message}}", LocalizationArgs.Of("message", ex.Message))));
            }, "Retry");
        }

        private void AddBlockers(OpsDocument doc, DateTime now)
        {
            VoyageBlockerReport? report = Blockers;
            if (report == null || report.Finished) return;
            doc.Section("Why it is not finished");
            if (report.Blockers.Count == 0)
            {
                doc.Text(Tr("Nothing blocks this voyage: {{count}} stages running.", LocalizationArgs.Of("count", report.RunningMissions)), doc.Theme.Success);
                return;
            }
            foreach (VoyageBlocker b in report.Blockers.Take(8))
            {
                CellStyle style = VoyageBlockerText.NeedsPerson(b.Reason) ? doc.Theme.Warning : doc.Theme.Accent;
                string stage = String.IsNullOrEmpty(b.MissionTitle) ? "" : "  " + b.MissionTitle;
                doc.Add(StyledText.From(Tr(VoyageBlockerText.Label(b.Reason)), style).Append(StyledText.From(stage + "  " + Tr("since {{time}}", LocalizationArgs.Of("time", RelativeAge(now - b.SinceUtc))), doc.Theme.Muted)));
                doc.Text("    " + b.Summary, doc.Theme.Muted);
                if (b.Actions.Count > 0)
                    doc.Text("    " + Tr("Suggested") + ": " + String.Join(", ", b.Actions.Select(a => Tr(VoyageBlockerText.ActionLabel(a.Kind)))), doc.Theme.Muted);
            }
            if (report.BlockerCount > 8)
                doc.Text(Tr("{{count}} more blockers", LocalizationArgs.Of("count", report.BlockerCount - 8)), doc.Theme.Muted);
        }

        private static string RelativeAge(TimeSpan age)
        {
            if (age.TotalMinutes < 1) return Math.Max(0, (int)age.TotalSeconds) + " s";
            if (age.TotalHours < 1) return (int)age.TotalMinutes + " min";
            if (age.TotalDays < 1) return age.TotalHours.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " h";
            return age.TotalDays.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " d";
        }

        private OpsDocument BuildOverview(OpsDocument doc)
        {
            Voyage? v = Voyage;
            if (v == null) return doc;
            DateTime now = Context.Clock.UtcNow;
            doc.Section("Status");
            doc.Add(StyledText.From(StatusBadge.Label(v.Status), StatusBadge.Style(v.Status, doc.Theme)));
            AddBlockers(doc, now);
            doc.Section("Details");
            doc.Field("ID", v.Id);
            doc.Field("Description", v.Description);
            doc.Section("Configuration");
            LandingModeInfo landing = LandingModeInfo.ForVoyage(v.LandingMode?.ToString());
            doc.Field("Landing Mode", (v.LandingMode?.ToString() ?? doc.Loc.T("Default")) + " (" + doc.Loc.T(landing.Short) + ")");
            doc.YesNo("Auto-Merge PRs", v.AutoMergePullRequests);

            // 1.6.0 voyages store assignments as rows (CaptainAssignments); older voyages keep the JSON column.
            List<CaptainAssignmentOverride> overrides = v.CaptainAssignments.ToList();
            if (overrides.Count == 0 && !String.IsNullOrEmpty(v.CaptainOverridesJson))
            {
                try { overrides = ArmadaJson.Deserialize<List<CaptainAssignmentOverride>>(v.CaptainOverridesJson) ?? new List<CaptainAssignmentOverride>(); }
                catch (Exception) { overrides = new List<CaptainAssignmentOverride>(); }
            }

            if (overrides.Count > 0)
            {
                doc.Section("Captain Assignments");
                foreach (CaptainAssignmentOverride o in overrides)
                {
                    string captain = String.IsNullOrEmpty(o.CaptainId) ? Tr("Auto") : Reference.CaptainName(o.CaptainId);
                    string tier = o.FallbackTier.HasValue ? "  " + Tr("fallback: {{tier}}", LocalizationArgs.Of("tier", Tr(o.FallbackTier.Value.ToString()))) : "";
                    doc.Field(o.Persona, captain + tier);
                }
            }

            doc.Section("Timestamps");
            doc.Time("Created", v.CreatedUtc, now);
            if (v.CompletedUtc.HasValue) doc.Time("Completed", v.CompletedUtc, now);

            if (TotalCount > 0)
            {
                doc.Section("Progress");
                int pct = (int)Math.Round(CompletedCount * 100.0 / TotalCount);
                int barWidth = 40;
                int filled = pct * barWidth / 100;
                doc.Add(StyledText.From("[" + new string('#', filled), doc.Theme.Accent).Append(StyledText.From(new string('-', barWidth - filled) + "] " + pct + "%", doc.Theme.Muted)));
                doc.Text(Tr("{{completed}}/{{total}} complete, {{failed}} failed", LocalizationArgs.Of("completed", CompletedCount, "total", TotalCount, "failed", FailedCount)), doc.Theme.Muted);
            }

            List<MissionPlaybookSnapshot> snapshots = Snapshots;
            List<SelectedPlaybook> selections = v.SelectedPlaybooks ?? new List<SelectedPlaybook>();
            if (snapshots.Count > 0 || selections.Count > 0)
            {
                doc.Section("Playbooks");
                doc.Note(snapshots.Count > 0
                    ? "These snapshots show the actual playbook content and delivery mode that were applied to the voyage missions."
                    : "This voyage has playbook selections recorded, but mission snapshots are not available yet.");
                if (snapshots.Count > 0)
                {
                    foreach (MissionPlaybookSnapshot s in snapshots)
                    {
                        doc.Text(s.FileName + "  [" + PlaybookDeliveryText.Format(s.DeliveryMode) + "]  " + (s.WorktreeRelativePath ?? s.ResolvedPath ?? "-"));
                        doc.Text("    " + (String.IsNullOrEmpty(s.Description) ? Tr("No description") : s.Description), doc.Theme.Muted);
                    }
                }
                else
                {
                    foreach (SelectedPlaybook s in selections)
                    {
                        doc.Text(s.PlaybookId + "  [" + PlaybookDeliveryText.Format(s.DeliveryMode) + "]");
                        doc.Text("    " + Tr("Playbook details are available after mission snapshots are created."), doc.Theme.Muted);
                    }
                }
            }

            doc.Section("Missions", " (" + TotalCount + ")");
            doc.Note(TotalCount == 0 ? "No missions in this voyage." : "] " + Tr("Missions") + ": d " + Tr("Diff") + "  l " + Tr("Log") + "  Enter " + Tr("Detail"));
            return doc;
        }

        #endregion
    }
}
