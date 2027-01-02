namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Workspaces;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit;

    /// <summary>
    /// Mission detail (W3.8, <c>/missions/:id</c>), the dashboard's MissionDetail page: header actions (Resolve Review,
    /// Mark Complete, Diff, Log, Instructions, Run Check, Land or Retry Landing), the More menu (Edit, Transition
    /// Status, View JSON, Restart, Purge, Delete, and the rest), and panels for the overview (Landing Preview, GitHub
    /// Pull Request with refresh and open, every field, failure reason, review comment), the description (Markdown, copy
    /// raw), linked checks and deployments, playbook snapshots, and captain selection (see <see cref="MissionSelectionPanel"/>); the overview also shows the CLI tool permission
    /// policy the captain launched with (the note the Admiral writes at the top of the mission log). Reloads on
    /// <c>mission.changed</c>. Not thread-safe.
    /// </summary>
    public class MissionScreen : OpsDetailScreen
    {
        #region Public-Members

        /// <summary>
        /// The mission's recorded scheduling waits (the first 100, oldest first), or empty.
        /// </summary>
        public List<MissionWaitInterval> Waits { get; private set; } = new List<MissionWaitInterval>();

        /// <summary>
        /// Child missions that build on this one (the first 50), or empty.
        /// </summary>
        public List<MissionSummary> Children { get; private set; } = new List<MissionSummary>();

        /// <summary>
        /// Total child missions.
        /// </summary>
        public long ChildCount { get; private set; } = 0;

        /// <summary>
        /// Mission id from the route.
        /// </summary>
        public string MissionId { get; }

        /// <summary>
        /// Loaded mission, or null.
        /// </summary>
        public Mission? Mission { get; private set; } = null;

        /// <summary>
        /// Landing preview, or null.
        /// </summary>
        public LandingPreviewResult? LandingPreview { get; private set; } = null;

        /// <summary>
        /// Pull request evidence, or null.
        /// </summary>
        public GitHubPullRequestDetail? PullRequest { get; private set; } = null;

        /// <summary>
        /// Newest reviews of the pull request (one page of <see cref="PullRequestPageSize"/>).
        /// </summary>
        public List<GitHubPullRequestReview> PullRequestReviews { get; private set; } = new List<GitHubPullRequestReview>();

        /// <summary>
        /// Checks of the pull request head commit (one page of <see cref="PullRequestPageSize"/>).
        /// </summary>
        public List<GitHubPullRequestCheck> PullRequestChecks { get; private set; } = new List<GitHubPullRequestCheck>();

        /// <summary>
        /// Reviews and checks shown per pull request (the counts say how many there are in all).
        /// </summary>
        public const int PullRequestPageSize = 10;

        /// <summary>
        /// Linked check runs.
        /// </summary>
        public List<CheckRun> LinkedChecks { get; private set; } = new List<CheckRun>();

        /// <summary>
        /// Linked deployments.
        /// </summary>
        public List<Deployment> LinkedDeployments { get; private set; } = new List<Deployment>();

        /// <summary>
        /// Lines read from the top of the mission log for the policy note.
        /// </summary>
        public const int NoteLogLines = 60;

        /// <summary>
        /// The CLI tool permission note of the captain's launch (from the mission log), or null.
        /// </summary>
        public string? CliPermissionNote { get; private set; } = null;

        /// <summary>
        /// Mission actions.
        /// </summary>
        public MissionOps Ops { get; }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public OpsDocumentView Overview { get; } = new OpsDocumentView();

        /// <summary>
        /// Description panel.
        /// </summary>
        public OpsDocumentView Description { get; } = new OpsDocumentView();

        /// <summary>
        /// Linked checks and deployments panel.
        /// </summary>
        public OpsDocumentView Linked { get; } = new OpsDocumentView();

        /// <summary>
        /// Playbook snapshots panel.
        /// </summary>
        public OpsDocumentView Playbooks { get; } = new OpsDocumentView();

        /// <summary>
        /// Attempts panel: recovery counters, tier-ups and each attempt (RS-12.9).
        /// </summary>
        public OpsDocumentView Attempts { get; } = new OpsDocumentView();

        /// <summary>
        /// The mission's attempt history, or null before it loads (or when the Admiral has no attempts route).
        /// </summary>
        public MissionAttemptHistory? AttemptHistory { get; private set; } = null;

        /// <summary>
        /// Failure panel: the mission's black box entry (user brief, recovery paths) with its own keys.
        /// </summary>
        public BlackBoxFailurePanel Failure { get; }

        /// <summary>
        /// The files the mission handed in, the directory it works in without a repository, and why its captain has it.
        /// </summary>
        public MissionWork Work { get; }

        /// <summary>
        /// Captain Selection panel: selection summary, comparison, history, preview and recovery permissions.
        /// </summary>
        public MissionSelectionPanel Selection { get; }

        #endregion

        #region Private-Members

        private bool _LoadingPreview = false;
        private bool _LoadingPullRequest = false;
        private string? _PullRequestFor = null;
        private bool _LoadingNote = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public MissionScreen(RouteMatch route, TuiContext context)
            : base(route, context, "MissionScreen", "Mission")
        {
            MissionId = route.Param("id") ?? "";
            Ops = new MissionOps(this);
            Work = new MissionWork(context, MissionId, Invalidate);
            Reference.Ensure("vessels", "captains");
            Reference.Changed += (s, n) => Invalidate();

            Action("resolve-review", "Resolve Review", () => Ops.ResolveReview(MissionId, Mission!.Title, Mission.ReviewComment, Load, Mission.ReviewRequestedUtc), "R", () => CanResolveReview, true);
            Action("review-plan", "Review Plan", () => Context.Navigate(TabLinks.Plan(MissionId)), "s", () => Mission != null && DutyResolver.OfOrBuild(Mission) == DutyEnum.Plan, true);
            Action("artifacts", "Artifacts", Work.OpenArtifacts, "a", () => Work.ArtifactCount > 0, true);
            Action("findings", "Findings", () => Work.OpenFindings(Mission), "F", () => Work.FindingCount > 0, true);
            Action("scratch", "Open Scratch Directory", Work.OpenWorkspace, "w", () => Work.Workspace != null, true);
            Action("why", "Who Does This and Why", Work.Explain, "W", () => Mission != null);
            Action("mark-complete", "Mark Complete", () => Ops.MarkComplete(MissionId, Mission!.Title, Load), "M", () => CanMarkComplete, true);
            Action("diff", "Diff", () => Ops.ViewDiff(MissionId, Tr("Diff: {{title}}", LocalizationArgs.Of("title", Mission?.Title ?? MissionId))), "d", () => MissionWork.HasRepository(Mission), true);
            Action("log", "Log", ViewLog, "l", () => Mission != null, true);
            Action("instructions", "Instructions", () => Ops.ViewInstructions(MissionId), "i", () => Mission != null, true);
            Action("run-check", "Run Check", RunCheck, "k", () => Mission != null && !String.IsNullOrEmpty(Mission.VesselId), true);
            OpsScreenAction land = Action("land", "Land", () => Ops.RetryLanding(MissionId, Mission!.Title, true, Load), "L", () => CanLand && !ManualLandingOnly, true);
            land.DynamicLabel = () => Mission != null && Mission.Status == MissionStatusEnum.LandingFailed ? "Retry Landing" : "Land";
            Action("merge-branches", "Merge in Manage Branches", () => OpenManualMerge(), "b", () => CanLand && ManualLandingOnly && !String.IsNullOrEmpty(Mission!.VesselId) && !String.IsNullOrEmpty(Mission.BranchName), true);
            Action("edit", "Edit", () => Ops.Edit(Mission!, Load), "e", () => Mission != null);
            Action("transition", "Transition Status", () => Ops.Transition(MissionId, Mission!.Title, Mission.Status.ToString(), true, Load), "t", () => Mission != null);
            Action("json", "View JSON", () => ShowJson(Tr("Mission: {{title}}", LocalizationArgs.Of("title", Mission!.Title)), Mission), "j", () => Mission != null);
            Action("restart", "Restart", () => Ops.Restart(MissionId, Mission!.Title, true, Load), "r", () => Mission != null);
            Action("pr-open", "Open GitHub", () => Context.External.OpenUrl(Mission!.PrUrl!), "o", () => Mission != null && !String.IsNullOrEmpty(Mission.PrUrl));
            Action("pr-refresh", "Refresh pull request", () => LoadPullRequest(true), "p", () => Mission != null && !String.IsNullOrEmpty(Mission.PrUrl));
            Action("copy-id", "Copy ID", () => Copy(MissionId, "Mission ID"), "y");
            Action("copy-description", "Copy raw markdown", () => Copy(Mission?.Description, "Description"), "Y", () => Mission != null && !String.IsNullOrEmpty(Mission.Description));
            Action("voyage", "Open Voyage", () => Context.Navigate("/voyages/" + Uri.EscapeDataString(Mission!.VoyageId!)), "V", () => Mission != null && !String.IsNullOrEmpty(Mission.VoyageId));
            Action("vessel", "Open Vessel", () => Context.Navigate("/vessels/" + Uri.EscapeDataString(Mission!.VesselId!)), "v", () => Mission != null && !String.IsNullOrEmpty(Mission.VesselId));
            Action("captain", "Open Captain", () => Context.Navigate("/captains/" + Uri.EscapeDataString(Mission!.CaptainId!)), "C", () => Mission != null && !String.IsNullOrEmpty(Mission.CaptainId));
            Action("rescue-origin", "Rescue of", () => Context.Navigate("/missions/" + Uri.EscapeDataString(Mission!.RescueOfMissionId!)), null, () => !String.IsNullOrEmpty(Mission?.RescueOfMissionId));
            Action("parent", "Open Parent Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(Mission!.ParentMissionId!)), null, () => Mission != null && !String.IsNullOrEmpty(Mission.ParentMissionId));
            Action("depends-on", "Open Depends On", () => Context.Navigate("/missions/" + Uri.EscapeDataString(Mission!.DependsOnMissionId!)), null, () => Mission != null && !String.IsNullOrEmpty(Mission.DependsOnMissionId));
            Action("dock", "Open Dock", () => Context.Navigate("/docks/" + Uri.EscapeDataString(Mission!.DockId!)), null, () => Mission != null && !String.IsNullOrEmpty(Mission.DockId));
            Action("purge", "Purge", () => Ops.Purge(MissionId, Mission!.Title, true, Load), "P", () => Mission != null, false, true);
            Action("delete", "Delete", () => Ops.Delete(MissionId, Mission!.Title, () => Context.Navigate("/missions")), "del", () => Mission != null, false, true);
            Failure = new BlackBoxFailurePanel(this, BlackBoxPanelSourceEnum.Mission, () => MissionId);
            Failure.Changed = Load;
            AddFailureActions(this, Failure);
            Selection = new MissionSelectionPanel(this, () => MissionId, () => Mission?.Status.ToString());

            Overview.Builder = BuildOverview;
            Description.Builder = BuildDescription;
            Description.Empty = "No description.";
            Linked.Builder = BuildLinked;
            Playbooks.Builder = BuildPlaybooks;
            Playbooks.Empty = "No playbooks.";
            AddPanel("overview", "Overview", Overview);
            AddPanel("description", "Description", Description);
            AddPanel("selection", "Captain Selection", Selection);
            AddPanel("linked", "Linked Checks and Deployments", Linked);
            AddPanel("playbooks", "Playbooks", Playbooks);
            Attempts.Builder = doc => MissionAttemptsText.Build(doc, AttemptHistory, s => Tr(s));
            Attempts.Empty = "No attempts recorded yet.";
            AddPanel("attempts", "Attempts", Attempts);
            AddPanel("failure", "Failure", Failure);
            Tabs.SelectedChanged += (s, e) =>
            {
                if (ReferenceEquals(CurrentPanel, Failure)) Failure.Ensure();
                if (ReferenceEquals(CurrentPanel, Selection)) Selection.Ensure();
            };

            SubscribeCoalesced("mission.changed", Load);
            SubscribeCoalesced(ArmadaEventTypes.MissionAttemptChanged, LoadAttempts);
            SubscribeCoalesced(ArmadaEventTypes.MissionTieredUp, LoadAttempts);
            SubscribeCoalesced(ArmadaEventTypes.MissionRepaired, LoadAttempts);
            SubscribeCoalesced("blackbox.", () => { if (Failure.Loaded) Failure.Reload(); });
            Track(Context.Events.Subscribe(ArmadaEventTypes.CaptainSelectionChanged, Selection.OnSocketMessage));
            Load();
            LoadLinked();
            LoadAttempts();
        }

        #endregion

        #region Public-Members-Computed

        /// <summary>
        /// Review gate waiting (Resolve Review).
        /// </summary>
        public bool CanResolveReview
        {
            get { return Mission != null && Mission.Status == MissionStatusEnum.Review && Mission.RequiresReview; }
        }

        /// <summary>
        /// In Review without a gate (Mark Complete).
        /// </summary>
        public bool CanMarkComplete
        {
            get { return Mission != null && Mission.Status == MissionStatusEnum.Review && !Mission.RequiresReview; }
        }

        /// <summary>
        /// Landable (WorkProduced, LandingFailed, or Review without a gate).
        /// </summary>
        public bool CanLand
        {
            get
            {
                return MissionWork.HasRepository(Mission) && (Mission!.Status == MissionStatusEnum.WorkProduced || Mission.Status == MissionStatusEnum.LandingFailed
                    || (Mission.Status == MissionStatusEnum.Review && !Mission.RequiresReview));
            }
        }

        /// <summary>
        /// Landing Mode None for this mission (from the landing preview): Armada will not land the branch, so the screen
        /// offers Merge in Manage Branches instead of Land.
        /// </summary>
        public bool ManualLandingOnly
        {
            get { return LandingPreview != null && LandingPreview.ManualLandingOnly; }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open the vessel's Manage Branches dialog with this mission's branch preselected to merge into the target branch.
        /// The mission reloads when the dialog closes (the server completes it once the branch is merged).
        /// </summary>
        /// <returns>The dialog, or null when the mission has no vessel or branch.</returns>
        public Armada.Tui.Screens.Build.VesselBranchesDialog? OpenManualMerge()
        {
            if (Mission == null || String.IsNullOrEmpty(Mission.VesselId) || String.IsNullOrEmpty(Mission.BranchName)) return null;
            Armada.Tui.Screens.Build.VesselBranchesDialog dialog = new Armada.Tui.Screens.Build.VesselBranchesDialog(this, Mission.VesselId!, Reference.VesselName(Mission.VesselId));
            dialog.PreselectMerge(Mission.BranchName, LandingPreview?.TargetBranch);
            Context.Modals.Show(dialog, r => Load());
            return dialog;
        }

        /// <inheritdoc />
        public override void Load()
        {
            Call((c, t) => c.Missions.GetAsync(MissionId, t), m =>
            {
                if (m == null)
                {
                    LoadError = Tr("Mission not found.");
                    return;
                }

                Mission = m;
                Loaded = true;
                LoadError = null;
                Heading = m.Title;
                Status = m.Status.ToString();
                SubtitleText = Tr("Missions") + " > " + m.Title + "   " + m.Id;
                Invalidate();
                if (!String.IsNullOrEmpty(m.LastBlackBoxEntryId) && (Failure.Entry == null || Failure.Entry.Id != m.LastBlackBoxEntryId)) Failure.Reload();
                if (MissionWork.HasRepository(m)) LoadPreview();
                else RemovePanel("linked");
                Work.Load(m);
                LoadPolicyNote();
                LoadHierarchyAndWaits();
                if (!String.IsNullOrEmpty(m.PrUrl) && _PullRequestFor != m.Id + m.PrUrl) LoadPullRequest(false);
                if (String.IsNullOrEmpty(m.PrUrl)) PullRequest = null;
            }, null, ex =>
            {
                LoadError = Tr("Failed to load mission: {{message}}", LocalizationArgs.Of("message", ex.Message));
            });
        }

        /// <summary>
        /// Add the Failure panel's actions to a detail screen's action menu (no keys: the panel's own keys run them while
        /// it has focus, and the menu and palette reach them from anywhere).
        /// </summary>
        /// <param name="screen">Screen.</param>
        /// <param name="panel">Failure panel.</param>
        /// <param name="panelKey">The panel's tab key.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void AddFailureActions(OpsDetailScreen screen, BlackBoxFailurePanel panel, string panelKey = "failure")
        {
            if (screen == null) throw new ArgumentNullException(nameof(screen));
            if (panel == null) throw new ArgumentNullException(nameof(panel));
            Func<bool> has = () => panel.Entry != null;
            screen.Actions.Add(new OpsScreenAction("failure-open", "Open Failure tab", () => { screen.SelectPanel(panelKey); panel.Ensure(); }, null, () => panel.Entry != null || !panel.Loaded) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-copy", "Copy FIX THIS brief", () => panel.CopyBrief(), null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-export", "Export failure brief", panel.ExportBrief, null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-recovery", "Failure recovery paths", panel.ShowRecovery, null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-ask", "Ask your executive about this failure", panel.AskArmada, null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-json", "Black box JSON", panel.ShowJson, null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-resolve", "Resolve failure", () => panel.Resolve(), null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-pin", "Pin or unpin black box entry", panel.TogglePin, null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-note", "Add failure note", () => panel.AddNote(), null, has) { Toolbar = false });
            screen.Actions.Add(new OpsScreenAction("failure-armada-fix", "Draft Armada fix mission", () => panel.DraftArmadaFix(), null, () => BlackBoxResilienceText.TopChange(panel.Entry) != null) { Toolbar = false });
        }

        #endregion

        #region Private-Methods

        private void Invalidate()
        {
            Overview.Invalidate();
            Description.Invalidate();
            Linked.Invalidate();
            Playbooks.Invalidate();
        }

        private void LoadPreview()
        {
            _LoadingPreview = LandingPreview == null;
            Call((c, t) => c.Missions.GetLandingPreviewAsync(MissionId, t), p =>
            {
                LandingPreview = p;
                _LoadingPreview = false;
                Invalidate();
            }, null, ex =>
            {
                LandingPreview = null;
                _LoadingPreview = false;
                Invalidate();
            });
        }

        private void LoadPolicyNote()
        {
            // The note is written once per launch, before the captain starts; read it until it is there.
            if (CliPermissionNote != null || _LoadingNote) return;
            _LoadingNote = true;
            Call((c, t) => c.Missions.GetLogAsync(MissionId, NoteLogLines, t), log =>
            {
                _LoadingNote = false;
                string? note = CliPermissionPolicyResolver.FindMissionLogNote(log?.Log);
                if (note == null) return;
                CliPermissionNote = note;
                Invalidate();
            }, null, ex => _LoadingNote = false);
        }

        private void LoadPullRequest(bool force)
        {
            if (Mission == null || String.IsNullOrEmpty(Mission.PrUrl)) return;
            _PullRequestFor = Mission.Id + Mission.PrUrl;
            _LoadingPullRequest = true;
            Invalidate();
            Call(async (c, t) =>
            {
                GitHubPullRequestDetail? pr = await c.Missions.GetGitHubPullRequestAsync(MissionId, t).ConfigureAwait(false);
                EnumerationQuery page = new EnumerationQuery();
                page.MaxResults = PullRequestPageSize;
                EnumerationResult<GitHubPullRequestReview>? reviews = pr == null || pr.ReviewCount == 0 ? null : await c.Missions.EnumeratePullRequestReviewsAsync(MissionId, page, t).ConfigureAwait(false);
                EnumerationResult<GitHubPullRequestCheck>? checks = pr == null || pr.CheckCount == 0 ? null : await c.Missions.EnumeratePullRequestChecksAsync(MissionId, page, t).ConfigureAwait(false);
                return new PullRequestEvidence(pr, reviews?.Objects, checks?.Objects);
            }, evidence =>
            {
                PullRequest = evidence.Detail;
                PullRequestReviews = evidence.Reviews;
                PullRequestChecks = evidence.Checks;
                _LoadingPullRequest = false;
                Invalidate();
            }, null, ex =>
            {
                PullRequest = null;
                _LoadingPullRequest = false;
                Invalidate();
            });
        }

        private void LoadAttempts()
        {
            Call((c, t) => c.Reliability.GetMissionAttemptsAsync(MissionId, t), r =>
            {
                AttemptHistory = r;
                Invalidate();
            }, null, ex => { });
        }

        private void LoadLinked()
        {
            Call((c, t) =>
            {
                ArmadaPageQuery q = new ArmadaPageQuery();
                q.MaxResults = 1000;
                q.With("missionId", MissionId);
                return ArmadaPaging.ReadWholeAsync(q, c.CheckRuns.ListAsync, t);
            }, r =>
            {
                LinkedChecks = r?.Objects ?? new List<CheckRun>();
                Invalidate();
            }, null, ex => { });
            Call((c, t) =>
            {
                DeploymentQuery q = new DeploymentQuery();
                q.MaxResults = 1000;
                q.MissionId = MissionId;
                return ArmadaPaging.ReadWholeAsync(q, c.Deployments.ListAsync, t);
            }, r =>
            {
                LinkedDeployments = r?.Objects ?? new List<Deployment>();
                Invalidate();
            }, null, ex => { });
        }

        private void LoadHierarchyAndWaits()
        {
            Call((c, t) => ArmadaPaging.ReadWholeAsync(new PagedQuery(), (q, ct) => c.Concurrency.GetMissionWaitsAsync(MissionId, q, ct), t), page =>
            {
                Waits = page?.Objects ?? new List<MissionWaitInterval>();
                Invalidate();
            }, null, ex => { });
            Call((c, t) => c.Missions.ListSummariesAsync(new ArmadaPageQuery(50).With("parentMissionId", MissionId).With("order", "CreatedAscending"), t), page =>
            {
                Children = page?.Objects ?? new List<MissionSummary>();
                ChildCount = page?.TotalRecords ?? 0;
                Invalidate();
            }, null, ex => { });
        }

        private void ViewLog()
        {
            if (Mission == null) return;
            Ops.ViewLog(MissionId, Tr("Log: {{title}}", LocalizationArgs.Of("title", Mission.Title)), () => Mission != null && MissionOps.LogCompleted(Mission.Status), Load);
        }

        private void RunCheck()
        {
            if (Mission == null || String.IsNullOrEmpty(Mission.VesselId)) return;
            Ops.RunCheck(Mission.VesselId!, Mission.Id, Mission.VoyageId, Mission.BranchName, Mission.CommitHash, Mission.Title);
        }

        private string FormatDuration(long? ms)
        {
            if (ms == null || ms < 0) return Tr("N/A");
            double totalSeconds = ms.Value / 1000.0;
            if (totalSeconds < 60) return Tr("{{seconds}}s", LocalizationArgs.Of("seconds", totalSeconds.ToString("0.0", CultureInfo.InvariantCulture)));
            long hours = (long)(totalSeconds / 3600);
            long minutes = (long)((totalSeconds % 3600) / 60);
            long seconds = (long)(totalSeconds % 60);
            if (hours > 0) return Tr("{{hours}}h {{minutes}}m", LocalizationArgs.Of("hours", hours, "minutes", minutes));
            if (minutes > 0 && seconds > 0) return Tr("{{minutes}}m {{seconds}}s", LocalizationArgs.Of("minutes", minutes, "seconds", seconds));
            return Tr("{{minutes}}m", LocalizationArgs.Of("minutes", minutes));
        }

        private string CaptainRef(string? id)
        {
            return String.IsNullOrEmpty(id) ? "-" : Reference.CaptainName(id) + "  (" + id + ")";
        }

        private OpsDocument BuildOverview(OpsDocument doc)
        {
            Mission? m = Mission;
            if (m == null) return doc;
            DateTime now = Context.Clock.UtcNow;
            string meta = LandingPreview?.SourceBranch != null
                ? LandingPreview.SourceBranch + " -> " + LandingPreview.TargetBranch
                : (m.BranchName ?? Tr("No branch selected"));
            if ((m.Status == MissionStatusEnum.Pending || m.Status == MissionStatusEnum.AwaitingAmendment) && m.AssignmentBlocker != null) RenderBlocker(doc, m, m.AssignmentBlocker);
            else MissionStandingText.Render(doc, m, null);
            // Near the top, because it is what a person who opens a failed mission came for.
            if (!String.IsNullOrEmpty(m.FailureReason))
            {
                doc.Section("Failure Reason");
                doc.Text(m.FailureReason, doc.Theme.Error);
            }

            string? waitLine = MissionWaitText.Summary(Waits, now, Tr);
            if (waitLine != null)
            {
                doc.Section("Wait Time");
                doc.Text(waitLine);
                double? slot = MissionWaitText.SlotWait(m.ReadyUtc, m.AssignedUtc);
                if (slot.HasValue) doc.Note(Tr("Slot wait") + " " + MissionWaitText.Duration(slot.Value));
                foreach (MissionWaitInterval w in Waits.Skip(Math.Max(0, Waits.Count - 10)))
                    doc.Text("  " + Tr(MissionWaitText.GateLabel(w.Gate)) + "  " + MissionWaitText.Duration(MissionWaitText.Seconds(w, now))
                        + (w.EndedUtc.HasValue ? "" : " " + Tr("(ongoing)")) + (String.IsNullOrEmpty(w.Detail) ? "" : "  " + Tr(MissionWaitText.Detail(w.Detail)!)), doc.Theme.Muted);
                if (Waits.Count > 10) doc.Note(Tr("Showing the last 10 of {{count}} waits.", LocalizationArgs.Of("count", Waits.Count)));
            }
            if (Children.Count > 0)
            {
                doc.Section("Children");
                foreach (MissionSummary child in Children)
                    doc.Text("  " + StatusBadge.Label(child.Status, Context.Loc) + "  " + MissionTreeText.BaseTitle(child.Title) + "  " + Tr(MissionTreeText.Branch(child)) + "  " + child.Id);
                if (ChildCount > Children.Count) doc.Note(Tr("Showing the first {{shown}} of {{count}} children.", LocalizationArgs.Of("shown", Children.Count, "count", ChildCount)));
            }
            bool repository = MissionWork.HasRepository(m);
            Work.Build(doc, m);
            if (repository) OpsLandingPreview.Render(doc, LandingPreview, _LoadingPreview, meta, true);

            if (!String.IsNullOrEmpty(m.PrUrl))
            {
                doc.Section("GitHub Pull Request");
                doc.Note("o " + Tr("Open GitHub") + "   p " + Tr(_LoadingPullRequest ? "Refreshing..." : "Refresh"));
                if (_LoadingPullRequest) doc.Note("Loading GitHub pull-request evidence...");
                else if (PullRequest == null) doc.Note("GitHub pull-request evidence is unavailable for this mission.");
                else
                {
                    GitHubPullRequestDetail pr = PullRequest;
                    doc.Field("Repository", pr.Repository);
                    doc.Field("Review Status", pr.ReviewStatus);
                    doc.Field("State", pr.State);
                    doc.Field("Mergeability", pr.MergeableState);
                    doc.Text(pr.Title, doc.Theme.Muted);
                    doc.Note(Tr("Reviews") + (pr.ReviewCount > PullRequestReviews.Count ? " (" + PullRequestReviews.Count + "/" + pr.ReviewCount + ")" : ""), doc.Theme.Accent);
                    if (PullRequestReviews.Count == 0) doc.Note("No reviews");
                    else foreach (GitHubPullRequestReview r in PullRequestReviews) doc.Text("  " + (r.ReviewerLogin ?? Tr("Unknown")) + "  " + r.State);
                    doc.Note(Tr("Checks") + (pr.CheckCount > PullRequestChecks.Count ? " (" + PullRequestChecks.Count + "/" + pr.CheckCount + ")" : ""), doc.Theme.Accent);
                    if (PullRequestChecks.Count == 0) doc.Note("No provider checks");
                    else foreach (GitHubPullRequestCheck c in PullRequestChecks) doc.Text("  " + c.Name + "  " + c.Status + (String.IsNullOrEmpty(c.Conclusion) ? "" : " / " + c.Conclusion));
                }
            }

            doc.Section("Mission");
            doc.Field("ID", m.Id);
            doc.Field("Tenant ID", m.TenantId);
            doc.Field("Status", StatusBadge.Label(m.Status, Context.Loc), StatusBadge.Style(m.Status, doc.Theme));
            if (repository) doc.Field("Mode", Tr(m.Mode.ToString()));
            doc.Field("Review Gate", m.RequiresReview ? Tr(m.Status == MissionStatusEnum.Review ? "Waiting Review" : "Required") : Tr("None"));
            doc.Field("On Deny", m.RequiresReview ? Tr(m.ReviewDenyAction == ReviewDenyActionEnum.FailPipeline ? "Fail pipeline" : "Retry stage") : "-");
            doc.Field("Review Requested", m.ReviewRequestedUtc.HasValue ? Context.Loc.FormatDateTime(m.ReviewRequestedUtc.Value) : "-");
            doc.Field("Reviewed", m.ReviewedUtc.HasValue ? Context.Loc.FormatDateTime(m.ReviewedUtc.Value) : "-");
            doc.Field("Reviewed By", m.ReviewedByUserId);
            doc.Field("Priority", m.Priority.ToString(CultureInfo.InvariantCulture));
            doc.Field("Voyage", m.VoyageId);
            if (repository) doc.Field("Vessel", String.IsNullOrEmpty(m.VesselId) ? "-" : Reference.VesselName(m.VesselId));
            else doc.Field("Works in", Work.Place(m));
            string preferred = CaptainRef(m.RequestedCaptainId);
            if (!String.IsNullOrEmpty(m.RequestedCaptainId) && !String.IsNullOrEmpty(m.CaptainId) && m.CaptainId != m.RequestedCaptainId) preferred += "  " + Tr("(fell back to tier)");
            doc.Field("Preferred Captain", preferred);
            doc.Field("Actual Captain", CaptainRef(m.CaptainId));
            if (m.RescueOfMissionId != null) doc.Field("Rescue of", m.RescueOfMissionId);
            doc.Field("Parent Mission", m.ParentMissionId);
            doc.Field("Employee", String.IsNullOrEmpty(m.EmployeeName) ? Tr("Software Engineer") : m.EmployeeName);
            if (!String.IsNullOrEmpty(m.DependsOnMissionId)) doc.Field("Depends On", m.DependsOnMissionId);
            if (m.Status == MissionStatusEnum.WorkProduced && m.DependsOnMissionId == null && DutyResolver.OfOrBuild(m) != DutyEnum.Build)
                doc.Field("Pipeline Status", Tr("Work complete -- handed off to the next pipeline stage"));
            if (repository)
            {
                doc.Field("Branch Name", m.BranchName);
                doc.Field("Dock", m.DockId);
                doc.Field("PR URL", m.PrUrl);
                doc.Field("Commit Hash", m.CommitHash);
            }

            doc.Field("Process ID", m.ProcessId?.ToString(CultureInfo.InvariantCulture));
            doc.Time("Created", m.CreatedUtc, now);
            doc.Time("Started", m.StartedUtc, now);
            doc.Time("Completed", m.CompletedUtc, now);
            doc.Field("Total Runtime", FormatDuration(m.TotalRuntimeMs));
            doc.Time("Last Updated", m.LastUpdateUtc, now);
            if (repository)
            {
                doc.Field("Linked Checks", LinkedChecks.Count.ToString(CultureInfo.InvariantCulture));
                doc.Field("Linked Deployments", LinkedDeployments.Count.ToString(CultureInfo.InvariantCulture));
            }

            if (CliPermissionNote != null)
            {
                doc.Section("CLI Tool Permissions");
                doc.Text(CliPermissionNote, doc.Theme.Muted);
            }

            if (!String.IsNullOrEmpty(m.ReviewComment))
            {
                doc.Section("Review Comment");
                doc.Text(m.ReviewComment, doc.Theme.Warning);
            }

            return doc;
        }

        private void RenderBlocker(OpsDocument doc, Mission mission, MissionAssignmentBlocker blocker)
        {
            doc.Section("Why This Mission Is Waiting");
            doc.Field("Reason", Tr(MissionBlockerText.ReasonLabel(blocker.Reason)));
            doc.Text(ServerWords.Say(Context.Loc, blocker.SummaryKey, blocker.SummaryParams, blocker.Summary), blocker.Reason == MissionAssignmentBlockerReasonEnum.AwaitingDispatch ? doc.Theme.Text : doc.Theme.Warning);
            if (blocker.Advice.Count > 0)
            {
                doc.Field("Next steps", String.Join(Environment.NewLine, blocker.Advice.Select(advice => advice.Text)));
            }

            MissionStandingText.Render(doc, mission, blocker);
            if (blocker.UntilUtc.HasValue) doc.Field("Expected to clear", Context.Loc.FormatDateTime(blocker.UntilUtc.Value));
            if (!String.IsNullOrEmpty(blocker.DependsOnMissionId)) doc.Field("Depends On", blocker.DependsOnMissionId);
            if (blocker.BlockingMissionIds.Count > 0) doc.Field("Held by", String.Join(", ", blocker.BlockingMissionIds));
            foreach (MissionAssignmentCaptainStatus captain in blocker.Captains)
            {
                doc.Text("  " + (captain.CaptainName ?? captain.CaptainId) + ": " + captain.Detail, doc.Theme.Muted);
            }
        }

        private OpsDocument BuildDescription(OpsDocument doc)
        {
            Mission? m = Mission;
            if (m == null || String.IsNullOrEmpty(m.Description)) return doc;
            doc.Note("Y " + Tr("Copy raw markdown"));
            doc.Blank();
            doc.Markdown(m.Description);
            return doc;
        }

        private OpsDocument BuildLinked(OpsDocument doc)
        {
            if (Mission == null) return doc;
            doc.Section("Linked Checks");
            if (LinkedChecks.Count == 0) doc.Note("No checks are linked to this mission yet.");
            else foreach (CheckRun c in LinkedChecks) doc.Text((String.IsNullOrEmpty(c.Label) ? Tr(c.Type.ToString()) : c.Label) + "  " + c.Id + "  " + c.Status);
            doc.Section("Linked Deployments");
            if (LinkedDeployments.Count == 0) doc.Note("No deployments are linked to this mission yet.");
            else
            {
                foreach (Deployment d in LinkedDeployments)
                {
                    doc.Text(d.Title + "  " + d.Id);
                    doc.Text("    " + (String.IsNullOrEmpty(d.EnvironmentName) ? Tr("No environment") : d.EnvironmentName) + " - " + d.Status + " - " + d.VerificationStatus, doc.Theme.Muted);
                }
            }

            return doc;
        }

        private OpsDocument BuildPlaybooks(OpsDocument doc)
        {
            Mission? m = Mission;
            if (m == null || m.PlaybookSnapshots == null || m.PlaybookSnapshots.Count == 0) return doc;
            foreach (MissionPlaybookSnapshot s in m.PlaybookSnapshots)
            {
                doc.Section(s.FileName, "  [" + PlaybookDeliveryText.Format(s.DeliveryMode) + "]");
                doc.Text(String.IsNullOrEmpty(s.Description) ? Tr("No description") : s.Description, doc.Theme.Muted);
                doc.Field("Resolved Path", s.ResolvedPath);
                doc.Field("Worktree Path", s.WorktreeRelativePath);
                doc.Field("Source Updated", s.SourceLastUpdateUtc.HasValue ? Context.Loc.FormatDateTime(s.SourceLastUpdateUtc.Value) : "-");
                doc.Blank();
                doc.Text(s.Content, doc.Theme.Code);
            }

            return doc;
        }

        #endregion
    }
}
