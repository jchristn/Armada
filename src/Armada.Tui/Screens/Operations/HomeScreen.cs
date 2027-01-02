namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;
    using TUIKit.Widgets;
    using Button = Armada.Tui.Widgets.Button;
    using ButtonRow = Armada.Tui.Widgets.ButtonRow;

    /// <summary>
    /// Home (W3.1, <c>/</c>), the dashboard's System Status page as a scrolling page of sections: header actions
    /// (Setup Wizard, Dispatch, New Voyage), the executive band (Executives, Needs You, Dispatch, Diagnostics), alert banners
    /// (stalled captains, failed missions, failed landings, pending work with idle captains, pending work with no
    /// captains) with View, KPI tiles (captains, active voyages with memory-pressure deferrals, missions by status,
    /// active fleet action runs), tenant-admin shortcuts (Import repositories, Run fleet action), vessel health tiles,
    /// the Mission History chart (range, fleet, and vessel filters), Voyage Progress, Recent Missions (status,
    /// vessel, captain filters; View Detail, View JSON, Restart, Delete; View All), and Recent Events. Reloads on any
    /// socket message (at most every two seconds), polls every 30 s, and follows the auto-refresh interval.
    /// <c>Tab</c> moves between sections and the page scrolls to keep the focused one visible. Not thread-safe.
    /// </summary>
    public class HomeScreen : OpsScreen
    {
        #region Public-Members

        /// <summary>
        /// Header actions.
        /// </summary>
        public ButtonRow HeaderButtons { get; } = new ButtonRow();

        /// <summary>
        /// Ask band actions.
        /// </summary>
        public ButtonRow AskButtons { get; } = new ButtonRow();

        /// <summary>
        /// Alert banners.
        /// </summary>
        public OpsLinkList Alerts { get; } = new OpsLinkList { Wrap = true };

        /// <summary>
        /// KPI tiles.
        /// </summary>
        public OpsTileRow Kpis { get; } = new OpsTileRow();

        /// <summary>
        /// Tenant-admin shortcuts.
        /// </summary>
        public OpsTileRow Shortcuts { get; } = new OpsTileRow();

        /// <summary>
        /// Vessel health tiles.
        /// </summary>
        public OpsTileRow Health { get; } = new OpsTileRow();

        /// <summary>
        /// Mission History filters (fleet, vessel, range).
        /// </summary>
        public OpsFilterBar HistoryFilters { get; } = new OpsFilterBar();

        /// <summary>
        /// Mission History chart.
        /// </summary>
        public OpsStackedBarChart Chart { get; } = new OpsStackedBarChart();

        /// <summary>
        /// Voyage Progress grid.
        /// </summary>
        public ArmadaGrid<VoyageProgress> Voyages { get; }

        /// <summary>
        /// Recent Missions filters.
        /// </summary>
        public OpsFilterBar MissionFilters { get; } = new OpsFilterBar();

        /// <summary>
        /// Recent Missions grid.
        /// </summary>
        public ArmadaGrid<MissionSummary> Missions { get; }

        /// <summary>
        /// Recent Events.
        /// </summary>
        public OpsLinkList RecentEvents { get; } = new OpsLinkList();

        /// <summary>
        /// Last status.
        /// </summary>
        public ArmadaStatus? Status { get; private set; } = null;

        /// <summary>
        /// The first page of active voyages with progress (at most <see cref="ActiveVoyagePageSize"/>).
        /// </summary>
        public List<VoyageProgress> ActiveVoyages { get; private set; } = new List<VoyageProgress>();

        /// <summary>
        /// Total active voyages (may exceed the page shown).
        /// </summary>
        public long ActiveVoyageTotal { get; private set; } = 0;

        /// <summary>
        /// Active voyages shown on the home screen (one page; the Voyages screen pages the rest).
        /// </summary>
        public const int ActiveVoyagePageSize = 8;

        /// <summary>
        /// Recent missions (unfiltered).
        /// </summary>
        public List<MissionSummary> RecentMissions { get; private set; } = new List<MissionSummary>();

        /// <summary>
        /// Active fleet action runs (pending, running), or null when unavailable.
        /// </summary>
        public int[]? ActiveRuns { get; private set; } = null;

        /// <summary>
        /// Vessel health summary, or null.
        /// </summary>
        public VesselHealthSummary? HealthSummary { get; private set; } = null;

        /// <summary>
        /// Mission history, or null.
        /// </summary>
        public MissionHistorySummaryResult? History { get; private set; } = null;

        /// <summary>
        /// True until the first load finishes.
        /// </summary>
        public bool Loading { get; private set; } = true;

        /// <summary>
        /// Number of full loads (tests).
        /// </summary>
        public int Loads { get; private set; } = 0;

        /// <summary>
        /// Mission History range select (hour, day, week, month).
        /// </summary>
        public SelectField<string> Range { get; }

        /// <summary>
        /// Mission History fleet select.
        /// </summary>
        public SelectField<string> HistoryFleet { get; }

        /// <summary>
        /// Mission History vessel select.
        /// </summary>
        public SelectField<string> HistoryVessel { get; }

        /// <summary>
        /// Recent Missions status filter.
        /// </summary>
        public SelectField<string> StatusFilter { get; }

        /// <summary>
        /// Recent Missions vessel filter.
        /// </summary>
        public SelectField<string> VesselFilter { get; }

        /// <summary>
        /// Recent Missions captain filter.
        /// </summary>
        public SelectField<string> CaptainFilter { get; }

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                List<KeyValuePair<string, string>> hints = new List<KeyValuePair<string, string>>();
                hints.Add(new KeyValuePair<string, string>("Tab", "Next section"));
                hints.Add(new KeyValuePair<string, string>("D", "Dispatch"));
                hints.Add(new KeyValuePair<string, string>("a", "Executives"));
                hints.Add(new KeyValuePair<string, string>("i", "Needs You"));
                return hints;
            }
        }

        #endregion

        #region Private-Members

        private static readonly string[] _RecentStatuses = new string[] { "Pending", "Blocked", "Assigned", "InProgress", "Testing", "Review", "Complete", "Failed", "Cancelled" };
        private readonly MissionOps _Ops;
        private readonly Button _ViewAll;
        private readonly List<OpsScreenAction> _Actions = new List<OpsScreenAction>();
        private Timer? _Poll = null;
        private int _Scroll = 0;
        private DateTime _LastLoadUtc = DateTime.MinValue;
        private bool _LoadPending = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public HomeScreen(RouteMatch route, TuiContext context)
            : base(route, context, "HomeScreen", "System Status")
        {
            _Ops = new MissionOps(this);
            Reference.Ensure("vessels", "captains", "fleets");

            _Actions.Add(new OpsScreenAction("setup", "Setup Wizard", () => Context.Navigate("/setup"), "w", () => IsTenantAdmin));
            _Actions.Add(new OpsScreenAction("dispatch", "+ Dispatch", () => Context.Navigate("/dispatch"), "D"));
            _Actions.Add(new OpsScreenAction("voyage", "+ Voyage", () => Context.Navigate("/voyages/create"), "V", () => IsTenantAdmin));
            _Actions.Add(new OpsScreenAction("ask", "Executives", () => Context.Navigate(TabLinks.ExecutivesPath), "a"));
            _Actions.Add(new OpsScreenAction("inbox", "Needs You", () => Context.Navigate("/inbox"), "i"));
            _Actions.Add(new OpsScreenAction("diagnostics", "Diagnostics", () => Context.Navigate("/server?tab=diagnostics"), "G"));
            _Actions.Add(new OpsScreenAction("import", "Import repositories", () => Context.Navigate("/vessels/import"), "I", () => IsTenantAdmin));
            _Actions.Add(new OpsScreenAction("run-action", "Run fleet action", () => Context.Navigate("/fleet-actions?tab=actions&run=new"), "F", () => IsTenantAdmin));
            _Actions.Add(new OpsScreenAction("missions", "View All", () => Context.Navigate("/missions"), "M"));

            // As in the dashboard, a member starts work from a conversation or the Dispatch button below.
            if (IsTenantAdmin)
            {
                HeaderButtons.Add(Btn("Setup Wizard", "w", () => RunAction("setup")));
                HeaderButtons.Add(Btn("+ Dispatch", "D", () => RunAction("dispatch")));
                HeaderButtons.Add(Btn("+ Voyage", "V", () => RunAction("voyage")));
            }
            AskButtons.Add(Btn("Executives ->", "a", () => RunAction("ask")));
            AskButtons.Add(Btn("Needs You", "i", () => RunAction("inbox")));
            AskButtons.Add(Btn("Dispatch", null, () => RunAction("dispatch")));
            AskButtons.Add(Btn("Diagnostics", "G", () => RunAction("diagnostics")));
            _ViewAll = Btn("View All ->", "M", () => RunAction("missions"));

            Range = NewSelect("Range", new List<SelectOption<string>>
            {
                new SelectOption<string>("hour", Tr("Last Hour")),
                new SelectOption<string>("day", Tr("Last Day")),
                new SelectOption<string>("week", Tr("Last Week")),
                new SelectOption<string>("month", Tr("Last Month")),
            });
            Range.SetValue("week");
            HistoryFleet = NewSelect("Fleet", new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Fleets")) });
            HistoryFleet.SetValue("");
            HistoryVessel = NewSelect("Vessel", new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Vessels")) });
            HistoryVessel.SetValue("");
            HistoryFilters.Add("Fleet", HistoryFleet, 18);
            HistoryFilters.Add("Vessel", HistoryVessel, 18);
            HistoryFilters.Add("Range", Range, 14);
            Range.ValueChanged += (s, e) => LoadHistory();
            HistoryFleet.ValueChanged += (s, e) =>
            {
                HistoryVessel.Options = HistoryVesselOptions();
                HistoryVessel.SetValue("");
                LoadHistory();
            };
            HistoryVessel.ValueChanged += (s, e) => LoadHistory();

            List<SelectOption<string>> statusOptions = new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Statuses")) };
            statusOptions.AddRange(_RecentStatuses.Select(s => new SelectOption<string>(s, Tr(StatusWords.Name(s)))));
            StatusFilter = NewSelect("Status", statusOptions);
            StatusFilter.SetValue("");
            VesselFilter = NewSelect("Vessel", new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Vessels")) });
            VesselFilter.SetValue("");
            CaptainFilter = NewSelect("Captain", new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Captains")) });
            CaptainFilter.SetValue("");
            MissionFilters.Add("Status", StatusFilter, 16);
            MissionFilters.Add("Vessel", VesselFilter, 18);
            MissionFilters.Add("Captain", CaptainFilter, 18);
            StatusFilter.ValueChanged += (s, e) => ApplyMissionFilters();
            VesselFilter.ValueChanged += (s, e) => ApplyMissionFilters();
            CaptainFilter.ValueChanged += (s, e) => ApplyMissionFilters();

            Voyages = new ArmadaGrid<VoyageProgress>(v => v.Voyage?.Id ?? "");
            Voyages.MultiSelect = false;
            Voyages.ShowPagingBar = false;
            Voyages.PageSize = 250;
            Voyages.Dispatcher = context.Dispatcher;
            Voyages.ModalHost = context.Modals;
            Voyages.AddColumn(new GridColumn<VoyageProgress>("voyage", "Voyage", v => (v.Voyage?.Title ?? v.Voyage?.Id ?? "") + "  " + (v.Voyage?.Id ?? "")) { Weight = 4 });
            Voyages.AddColumn(new GridColumn<VoyageProgress>("status", "Status", v => StatusBadge.Label(v.Voyage?.Status, Context.Loc)) { Width = 14, Style = (v, t) => StatusBadge.Style(v.Voyage?.Status, t) });
            Voyages.AddColumn(new GridColumn<VoyageProgress>("vessel", "Vessel", v => String.IsNullOrEmpty(v.VesselId) ? "-" : Reference.VesselName(v.VesselId) + (v.VesselCount > 1 ? " +" + (v.VesselCount - 1) : "")) { Weight = 2 });
            Voyages.AddColumn(new GridColumn<VoyageProgress>("progress", "Progress", v => ProgressBar(Percent(v), 10) + " " + Percent(v) + "%") { Width = 17 });
            Voyages.AddColumn(new GridColumn<VoyageProgress>("missions", "Missions", v => v.CompletedMissions + "/" + v.TotalMissions + " " + Tr("done") + (v.FailedMissions > 0 ? ", " + v.FailedMissions + " " + Tr("failed") : "")) { Weight = 2 });
            Voyages.Activated += (s, v) => { if (v.Voyage != null) Context.Navigate("/voyages/" + Uri.EscapeDataString(v.Voyage.Id)); };
            Voyages.MenuRequested += (s, v) => VoyageMenu(v);

            Missions = new ArmadaGrid<MissionSummary>(m => m.Id);
            Missions.MultiSelect = false;
            Missions.ShowPagingBar = false;
            Missions.PageSize = 250;
            Missions.EmptyText = "No missions found.";
            Missions.Dispatcher = context.Dispatcher;
            Missions.ModalHost = context.Modals;
            Missions.AddColumn(new GridColumn<MissionSummary>("title", "Mission", m => m.Title) { Weight = 4 });
            Missions.AddColumn(new GridColumn<MissionSummary>("id", "ID", m => m.Id) { Width = 24 });
            Missions.AddColumn(new GridColumn<MissionSummary>("status", "Status", m => StatusBadge.Label(m.Status, Context.Loc)) { Width = 24, Style = (m, t) => StatusBadge.Style(m.Status, t) });
            Missions.AddColumn(new GridColumn<MissionSummary>("vessel", "Vessel", m => Reference.VesselName(m.VesselId)) { Weight = 2 });
            Missions.AddColumn(new GridColumn<MissionSummary>("captain", "Captain", m => Reference.CaptainName(m.CaptainId)) { Weight = 2 });
            Missions.AddColumn(new GridColumn<MissionSummary>("created", "Created", m => Context.Loc.FormatRelative(m.CreatedUtc, Context.Clock.UtcNow)) { Width = 16 });
            Missions.Activated += (s, m) => Context.Navigate("/missions/" + Uri.EscapeDataString(m.Id));
            Missions.MenuRequested += (s, m) => MissionMenu(m);

            Health.TileHeight = 4;
            Chart.Buckets = new List<OpsChartBucket>();
            Chart.EmptyText = "Loading mission history...";

            AddChild(HeaderButtons);
            AddChild(AskButtons);
            AddChild(Alerts);
            AddChild(Kpis);
            AddChild(Shortcuts);
            AddChild(Health);
            AddChild(HistoryFilters);
            AddChild(Voyages);
            AddChild(MissionFilters);
            AddChild(_ViewAll);
            AddChild(Missions);
            AddChild(RecentEvents);
            HistoryFilters.Exited += (s, e) => Scope.Move(true);
            HistoryFilters.ExitLabel = "Next section";
            MissionFilters.Exited += (s, e) => Scope.Focus(Missions);
            Reference.Changed += (s, name) => ReferenceArrived(name);
            Scope.Focus(AskButtons);

            SubscribeCoalesced("*", ThrottledLoad);
            _Poll = new Timer(_ => Context.Dispatcher.Post(() => { if (IsLive) LoadAll(); }), null, 30000, 30000);
            Track(new OpsCallbackDisposable(() => { _Poll?.Dispose(); _Poll = null; }));
            BuildTiles();
            LoadAll();
            LoadHistory();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The dashboard's alert banners for the current status (level, message, action, link).
        /// </summary>
        /// <param name="status">Status.</param>
        /// <param name="member">True for a person without administrator rights, who may not restart work or captains and is told to ask an executive.</param>
        /// <returns>Alerts.</returns>
        public static List<HomeAlert> ComputeAlerts(ArmadaStatus? status, bool member = false)
        {
            List<HomeAlert> result = new List<HomeAlert>();
            if (status == null) return result;
            Dictionary<string, int> ms = status.MissionsByStatus ?? new Dictionary<string, int>();
            int stalled = status.StalledCaptains;
            int failed = Count(ms, "Failed");
            int landingFailed = Count(ms, "LandingFailed");
            int pending = Count(ms, "Pending");
            int idle = status.IdleCaptains;
            int working = status.WorkingCaptains;
            int total = status.TotalCaptains;
            if (stalled > 0) result.Add(new HomeAlert(NotificationSeverityEnum.Error, "{{count}} captain(s) stalled -- recovery attempts exhausted.", "Stop and restart stalled captains to resume work.", "/captains", LocalizationArgs.Of("count", stalled)));
            if (failed > 0) result.Add(new HomeAlert(NotificationSeverityEnum.Warning, "{{count}} mission(s) failed.", "Review and restart failed missions.", "/missions", LocalizationArgs.Of("count", failed)));
            if (landingFailed > 0) result.Add(new HomeAlert(NotificationSeverityEnum.Warning, "{{count}} mission(s) failed to land -- work was produced but could not be merged.", "Retry landing or restart these missions.", "/missions", LocalizationArgs.Of("count", landingFailed)));
            if (pending > 0 && idle > 0 && working == 0) result.Add(new HomeAlert(NotificationSeverityEnum.Warning, "{{pending}} pending mission(s) but no captains are working. {{idle}} captain(s) idle.", "Vessels may have concurrent mission limits blocking dispatch, or missions may be assigned to a vessel with an active mission.", null, LocalizationArgs.Of("pending", pending, "idle", idle)));
            if (total == 0 && pending > 0) result.Add(new HomeAlert(NotificationSeverityEnum.Error, "{{count}} pending mission(s) but no captains exist.", "Create a captain to start processing missions.", "/captains", LocalizationArgs.Of("count", pending)));
            if (member) return result.Select(a => new HomeAlert(a.Severity, a.Message, "Ask an executive what to do about it.", TabLinks.ExecutivesPath, a.Args)).ToList();
            return result;
        }

        /// <summary>
        /// Reload status, recent missions, runs, and health.
        /// </summary>
        public void LoadAll()
        {
            _LastLoadUtc = Context.Clock.UtcNow;
            _LoadPending = false;
            Call(async (c, t) =>
            {
                Task<ArmadaStatus?> status = Safe(c.Status.GetAsync(t));
                ArmadaPageQuery mq = new ArmadaPageQuery();
                mq.MaxResults = 10;
                Task<EnumerationResult<MissionSummary>?> missions = Safe(c.Missions.ListSummariesAsync(mq, t));
                FleetActionRunEnumerateQuery pq = new FleetActionRunEnumerateQuery();
                pq.Status = FleetActionRunStatusEnum.Pending;
                pq.MaxResults = 1;
                FleetActionRunEnumerateQuery rq = new FleetActionRunEnumerateQuery();
                rq.Status = FleetActionRunStatusEnum.Running;
                rq.MaxResults = 1;
                Task<EnumerationResult<FleetActionRun>?> pending = Safe(c.FleetActions.EnumerateRunsAsync(pq, t));
                Task<EnumerationResult<FleetActionRun>?> running = Safe(c.FleetActions.EnumerateRunsAsync(rq, t));
                Task<VesselHealthSummary?> health = Safe(c.VesselHealth.GetSummaryAsync(t));
                EnumerationQuery vq = new EnumerationQuery();
                vq.MaxResults = ActiveVoyagePageSize;
                Task<EnumerationResult<VoyageProgress>?> voyages = Safe(c.Voyages.EnumerateProgressAsync(vq, t));
                await Task.WhenAll(status, missions, pending, running, health, voyages).ConfigureAwait(false);
                HomeData data = new HomeData();
                data.Status = status.Result;
                data.Missions = missions.Result?.Objects;
                data.MissionsLoaded = missions.Result != null;
                data.Pending = pending.Result;
                data.Running = running.Result;
                data.Health = health.Result;
                data.ActiveVoyages = voyages.Result;
                return data;
            }, data =>
            {
                Loading = false;
                Loads++;
                if (data.Status != null) Status = data.Status;
                if (data.ActiveVoyages != null)
                {
                    ActiveVoyages = data.ActiveVoyages.Objects ?? new List<VoyageProgress>();
                    ActiveVoyageTotal = data.ActiveVoyages.TotalRecords;
                }
                if (data.MissionsLoaded) RecentMissions = data.Missions ?? new List<MissionSummary>();
                ActiveRuns = data.Pending != null && data.Running != null ? new int[] { (int)data.Pending.TotalRecords, (int)data.Running.TotalRecords } : null;
                HealthSummary = data.Health;
                if (data.Status == null && !data.MissionsLoaded) ShowMessage(Tr("Failed to load dashboard data."));
                BuildTiles();
                ApplyMissionFilters();
            }, "Failed to load dashboard data.");
            Reference.Ensure(true, "vessels", "captains", "fleets");
        }

        /// <summary>
        /// Reload the Mission History chart for the selected range and filters.
        /// </summary>
        public void LoadHistory()
        {
            int hours = RangeHours(Range.Value);
            int step = RangeStep(Range.Value);
            MissionHistoryFilter filter = new MissionHistoryFilter();
            filter.ToUtc = DateTime.UtcNow;
            filter.FromUtc = filter.ToUtc.Value.AddHours(-hours);
            filter.BucketMinutes = step;
            filter.FleetId = String.IsNullOrEmpty(HistoryFleet.Value) ? null : HistoryFleet.Value;
            filter.VesselId = String.IsNullOrEmpty(HistoryVessel.Value) ? null : HistoryVessel.Value;
            Chart.EmptyText = "Loading mission history...";
            Call((c, t) => c.Missions.GetHistoryAsync(filter, t), result =>
            {
                History = result;
                Chart.EmptyText = "No mission data for this time range";
                Chart.Buckets = (result?.Buckets ?? new List<MissionHistoryBucket>()).Select(b => new OpsChartBucket
                {
                    StartUtc = b.StartUtc,
                    Label = BucketLabel(b.StartUtc, step, hours),
                    Complete = b.CompleteCount,
                    Failed = b.FailedCount,
                    Other = b.OtherCount,
                }).ToList();
            }, null, ex =>
            {
                History = null;
                Chart.EmptyText = "No mission data for this time range";
                Chart.Buckets = new List<OpsChartBucket>();
            });
        }

        /// <summary>
        /// Run a page action by id.
        /// </summary>
        /// <param name="id">Action id.</param>
        /// <returns>True when it ran.</returns>
        public bool RunAction(string id)
        {
            OpsScreenAction? a = _Actions.FirstOrDefault(x => x.Id == id);
            if (a == null || !a.Available) return false;
            a.Run();
            return true;
        }

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return () =>
            {
                LoadAll();
                LoadHistory();
            };
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            List<ArmadaCommand> list = new List<ArmadaCommand>();
            foreach (OpsScreenAction a in _Actions)
            {
                OpsScreenAction action = a;
                ArmadaCommand c = new ArmadaCommand("home." + a.Id, a.Label.Replace("+ ", "").Replace(" ->", ""), CommandMenuEnum.Actions, () => { if (action.Available) action.Run(); }, a.Key!);
                c.Group = Title;
                c.Dispatch = false;
                c.IsEnabled = () => action.Available;
                list.Add(c);
            }

            ArmadaCommand mission = new ArmadaCommand("home.mission-menu", "Recent mission actions", CommandMenuEnum.Actions, () => { if (Missions.Current != null) MissionMenu(Missions.Current); });
            mission.Group = Title;
            mission.Dispatch = false;
            mission.IsEnabled = () => Missions.Current != null;
            list.Add(mission);
            return list;
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            IWidget? focused = Scope.Focused;
            bool inFilters = ReferenceEquals(focused, HistoryFilters) || ReferenceEquals(focused, MissionFilters);
            if (!inFilters && key.Code == KeyCode.Character && (key.Modifiers & (KeyModifiers.Ctrl | KeyModifiers.Alt)) == 0)
            {
                if (ReferenceEquals(focused, Missions) && Missions.Current != null && MissionKey(Missions.Current, (char)key.Rune)) return true;
                if (ReferenceEquals(focused, Voyages) && Voyages.Current != null && key.Rune == 'j')
                {
                    ShowVoyageJson(Voyages.Current);
                    return true;
                }

                foreach (OpsScreenAction a in _Actions)
                {
                    if (a.Key != null && a.Key.Length == 1 && a.Key[0] == (char)key.Rune && a.Available)
                    {
                        a.Run();
                        return true;
                    }
                }
            }

            if (ReferenceEquals(focused, Missions) && key.Code == KeyCode.Delete && Missions.Current != null)
            {
                DeleteMission(Missions.Current);
                return true;
            }

            if (Scope.HandleKey(key)) return true;
            if (key.Code == KeyCode.PageDown)
            {
                _Scroll += 5;
                return true;
            }

            if (key.Code == KeyCode.PageUp)
            {
                _Scroll = Math.Max(0, _Scroll - 5);
                return true;
            }

            return false;
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind == MouseEventKind.Wheel && Scope.HandleMouse(mouse)) return true;
            if (mouse.Kind == MouseEventKind.Wheel)
            {
                if (mouse.Button == MouseButton.WheelUp) _Scroll = Math.Max(0, _Scroll - 3);
                else if (mouse.Button == MouseButton.WheelDown) _Scroll += 3;
                return true;
            }

            return Scope.HandleMouse(mouse);
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (width < 30 || height < 6) return;
            List<HomeBlock> blocks = Layout(width);
            int total = blocks.Count == 0 ? 0 : blocks.Max(b => b.Top + b.Height);
            HomeBlock? focusBlock = blocks.FirstOrDefault(b => b.Widget != null && ReferenceEquals(b.Widget, Scope.Focused));
            if (focusBlock != null)
            {
                int top = focusBlock.FocusTop;
                int bottom = focusBlock.Top + focusBlock.Height;
                if (top < _Scroll) _Scroll = top;
                if (bottom > _Scroll + height) _Scroll = Math.Min(top, bottom - height);
            }

            _Scroll = Math.Clamp(_Scroll, 0, Math.Max(0, total - height));
            foreach (HomeBlock block in blocks)
            {
                int y = block.Top - _Scroll;
                if (y + block.Height <= 0 || y >= height) continue;
                if (y < 0) continue;
                int h = Math.Min(block.Height, height - y);
                if (block.Draw != null) block.Draw(new SurfaceView(surface, new Rect(0, y, width, h)));
                if (block.Widget != null)
                {
                    Scope.RenderChild(surface, block.Widget, new Rect(block.Left, y, Math.Max(1, (block.Width > 0 ? block.Width : width) - block.Left), h));
                    if (block.RegionRight > 0) Scope.Place(block.Widget, new Rect(block.Left, y, Math.Max(1, block.RegionRight - block.Left), h));
                }
            }

            foreach (IWidget child in Scope.Children)
            {
                if (!blocks.Any(b => ReferenceEquals(b.Widget, child) && b.Top - _Scroll >= 0 && b.Top - _Scroll < height)) Scope.Place(child, Rect.Empty);
            }
        }

        #endregion

        #region Private-Methods

        private static async Task<T?> Safe<T>(Task<T?> task) where T : class
        {
            try { return await task.ConfigureAwait(false); }
            catch (ArmadaApiException) { return null; }
        }

        private static int Count(Dictionary<string, int> map, string key)
        {
            return map.TryGetValue(key, out int v) ? v : 0;
        }

        private static int Percent(VoyageProgress v)
        {
            if (v.TotalMissions <= 0) return 0;
            return (int)Math.Round((double)v.CompletedMissions / v.TotalMissions * 100);
        }

        private static string ProgressBar(int percent, int width)
        {
            int filled = Math.Clamp((int)Math.Round(percent / 100.0 * width), 0, width);
            return "[" + new string('=', filled) + new string('-', width - filled) + "]";
        }

        private static int RangeHours(string? range)
        {
            switch (range)
            {
                case "hour": return 1;
                case "day": return 24;
                case "month": return 720;
                default: return 168;
            }
        }

        private static int RangeStep(string? range)
        {
            switch (range)
            {
                case "hour": return 1;
                case "day": return 15;
                case "month": return 360;
                default: return 60;
            }
        }

        private static string BucketLabel(DateTime startUtc, int stepMinutes, int hours)
        {
            DateTime local = startUtc.ToLocalTime();
            if (stepMinutes <= 15) return local.ToString("HH:mm", CultureInfo.CurrentCulture);
            if (hours > 48) return local.ToString("MMM d HH:mm", CultureInfo.CurrentCulture);
            return local.ToString("HH:mm", CultureInfo.CurrentCulture);
        }

        private Button Btn(string label, string? key, Action run)
        {
            Button b = new Button(label, run);
            b.Hint = key;
            return b;
        }

        private void ThrottledLoad()
        {
            if ((Context.Clock.UtcNow - _LastLoadUtc).TotalSeconds >= 2)
            {
                LoadAll();
                return;
            }

            if (_LoadPending) return;
            _LoadPending = true;
            _ = Task.Delay(2000).ContinueWith(t => Context.Dispatcher.Post(() =>
            {
                if (IsLive && _LoadPending) LoadAll();
            }), TaskScheduler.Default);
        }

        private void ReferenceArrived(string name)
        {
            if (name == "fleets")
            {
                string? current = HistoryFleet.Value;
                HistoryFleet.Options = new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Fleets")) }.Concat(Reference.Fleets.Select(f => new SelectOption<string>(f.Id, f.Name))).ToList();
                HistoryFleet.SetValue(current ?? "");
            }

            if (name == "vessels")
            {
                string? hv = HistoryVessel.Value;
                HistoryVessel.Options = HistoryVesselOptions();
                HistoryVessel.SetValue(hv ?? "");
                string? mv = VesselFilter.Value;
                VesselFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Vessels")) }.Concat(Reference.Vessels.Select(v => new SelectOption<string>(v.Id, v.Name))).ToList();
                VesselFilter.SetValue(mv ?? "");
            }

            if (name == "captains")
            {
                string? cv = CaptainFilter.Value;
                CaptainFilter.Options = new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Captains")) }.Concat(Reference.Captains.Select(c => new SelectOption<string>(c.Id, c.Name))).ToList();
                CaptainFilter.SetValue(cv ?? "");
            }
        }

        private List<SelectOption<string>> HistoryVesselOptions()
        {
            string fleet = HistoryFleet.Value ?? "";
            IEnumerable<Vessel> vessels = Reference.Vessels.Where(v => fleet.Length == 0 || v.FleetId == fleet);
            return new List<SelectOption<string>> { new SelectOption<string>("", Tr("All Vessels")) }.Concat(vessels.Select(v => new SelectOption<string>(v.Id, v.Name))).ToList();
        }

        private void ApplyMissionFilters()
        {
            string status = StatusFilter.Value ?? "";
            string vessel = VesselFilter.Value ?? "";
            string captain = CaptainFilter.Value ?? "";
            Missions.SetLocalRows(RecentMissions.Where(m =>
                (status.Length == 0 || m.Status.ToString() == status) &&
                (vessel.Length == 0 || m.VesselId == vessel) &&
                (captain.Length == 0 || m.CaptainId == captain)).ToList());
            Voyages.SetLocalRows(ActiveVoyages);
            RecentEvents.Items = (Status?.RecentEvents ?? new List<ArmadaEvent>()).Take(5).Select(e => new OpsLinkItem(
                "[" + e.EventType + "] " + e.Message, () => Context.Navigate("/events/" + Uri.EscapeDataString(e.Id)), null, Context.Loc.FormatRelative(e.CreatedUtc, Context.Clock.UtcNow))).ToList();
            Alerts.Items = ComputeAlerts(Status, !Context.Session.IsGlobalAdmin && !Context.Session.IsTenantAdmin).Select(a =>
            {
                string link = a.Route ?? "";
                bool error = a.Severity == NotificationSeverityEnum.Error;
                string text = (error ? "x " : "! ") + Tr(a.Message, a.Args) + "  " + Tr(a.Hint, a.Args);
                return new OpsLinkItem(text, link.Length > 0 ? () => Context.Navigate(link) : (Action?)null, t => error ? t.Error : t.Warning, link.Length > 0 ? "[" + Tr("View") + "]" : "");
            }).ToList();
        }

        private void BuildTiles()
        {
            ArmadaStatus? s = Status;
            int totalMissions = s?.MissionsByStatus?.Values.Sum() ?? 0;
            string captainDetail = Tr("{{count}} idle", LocalizationArgs.Of("count", s?.IdleCaptains ?? 0)) + "  " + Tr("{{count}} working", LocalizationArgs.Of("count", s?.WorkingCaptains ?? 0))
                + ((s?.StalledCaptains ?? 0) > 0 ? "  " + Tr("{{count}} stalled", LocalizationArgs.Of("count", s!.StalledCaptains)) : "");
            string voyageDetail = (s?.MemoryPressureDeferrals ?? 0) > 0 ? Tr("{{count}} deferred for memory pressure", LocalizationArgs.Of("count", s!.MemoryPressureDeferrals)) : "";
            string missionDetail = s?.MissionsByStatus == null ? "" : String.Join("  ", s.MissionsByStatus.Select(kv => kv.Value + " " + EnumWords.Say(Context.Loc, kv.Key)));
            int[]? runs = ActiveRuns;
            string runsValue = runs != null ? Context.Loc.FormatNumber(runs[0] + runs[1]) : "-";
            string runsDetail = runs != null
                ? Tr("{{count}} running", LocalizationArgs.Of("count", Context.Loc.FormatNumber(runs[1]))) + "  " + Tr("{{count}} pending", LocalizationArgs.Of("count", Context.Loc.FormatNumber(runs[0])))
                : "";
            string runsRoute = runs != null && runs[1] == 0 && runs[0] > 0 ? "/fleet-actions?tab=runs&status=Pending" : "/fleet-actions?tab=runs&status=Running";
            Kpis.Tiles = new List<OpsTile>
            {
                new OpsTile(Tr("Captains"), (s?.TotalCaptains ?? 0).ToString(CultureInfo.InvariantCulture), captainDetail, () => Context.Navigate("/captains")),
                new OpsTile(Tr("Active Voyages"), (s?.ActiveVoyages ?? 0).ToString(CultureInfo.InvariantCulture), voyageDetail, () => Context.Navigate("/missions?tab=voyages")),
                new OpsTile(Tr("Missions"), totalMissions.ToString(CultureInfo.InvariantCulture), missionDetail, () => Context.Navigate("/missions")),
                new OpsTile(Tr("Active fleet action runs"), runsValue, runsDetail, () => Context.Navigate(runsRoute)),
            };
            Shortcuts.Visible = IsTenantAdmin;
            Shortcuts.Tiles = new List<OpsTile>
            {
                new OpsTile(Tr("Import repositories"), "", Tr("Discover local git repositories and onboard them as vessels in bulk."), () => RunAction("import")) { KeyHint = "I" },
                new OpsTile(Tr("Run fleet action"), "", Tr("Run a command or a captain mission across many vessels at once."), () => RunAction("run-action")) { KeyHint = "F" },
            };
            VesselHealthSummary? h = HealthSummary;
            Health.Visible = h != null && h.TotalVessels > 0;
            if (h != null)
            {
                Health.Tiles = new List<OpsTile>
                {
                    new OpsTile(Tr("Vessels failing health"), Context.Loc.FormatNumber(h.Fail), Tr("{{count}} warn, {{unknown}} not evaluated", LocalizationArgs.Of("count", Context.Loc.FormatNumber(h.Warn), "unknown", Context.Loc.FormatNumber(h.NotEvaluated))), () => Context.Navigate("/vessels/health?overall=Fail")) { ValueStyle = t => h.Fail > 0 ? t.Error : t.Muted },
                    new OpsTile(Tr("Outdated majors"), Context.Loc.FormatNumber(h.OutdatedMajorVessels), Tr("Vessels with a dependency a major version behind"), () => Context.Navigate("/vessels/health?deps=Fail&dir=desc&sort=OutdatedMajorCount")) { ValueStyle = t => h.OutdatedMajorVessels > 0 ? t.Warning : t.Muted },
                    new OpsTile(Tr("High/critical vulnerabilities"), Context.Loc.FormatNumber(h.HighOrCriticalVulnerabilityVessels), Tr("Vessels with a high or critical advisory"), () => Context.Navigate("/vessels/health?dir=desc&sort=VulnerableCount")) { ValueStyle = t => h.HighOrCriticalVulnerabilityVessels > 0 ? t.Error : t.Muted },
                };
            }
        }

        private List<HomeBlock> Layout(int width)
        {
            List<HomeBlock> blocks = new List<HomeBlock>();
            // A section that is not shown is not a Tab stop either, so focus never rests on something off the page.
            Alerts.Visible = Alerts.Items.Count > 0;
            Voyages.Visible = ActiveVoyages.Count > 0;
            RecentEvents.Visible = RecentEvents.Items.Count > 0;
            // Every focus region gets a box line above and below it (see RegionStack); blank rows between sections
            // double as those lines.
            RegionStack st = new RegionStack(width, Int32.MaxValue / 2);
            int y = st.Content(1);
            blocks.Add(HomeBlock.Drawn(y, 1, s =>
            {
                int x = SurfaceText.Draw(s, 0, 0, Tr("System Status"), Theme.Accent.WithAttribute(CellAttributes.Bold, true), width);
                SurfaceText.Draw(s, x + 2, 0, Tr("Overview of fleet health, active missions, and recent activity."), Theme.Muted, width - x - 2);
            }));
            string refresh = Context.Refresh.Status(Context.Loc);
            string right = (refresh.Length > 0 ? "[" + refresh + "]  " : "") + "F5 " + Tr("Refresh");
            y = st.Place(HeaderButtons, 1).Y;
            HomeBlock header = HomeBlock.For(HeaderButtons, y, 1, 0, Math.Max(10, width - TextCells.Width(right) - 2));
            header.RegionRight = width;
            blocks.Add(header);
            blocks.Add(HomeBlock.Drawn(y, 1, s => SurfaceText.Draw(s, Math.Max(0, width - TextCells.Width(right)), 0, right, Theme.Muted, width)));
            st.Spacer();
            if (Loading)
            {
                y = st.Content(1);
                blocks.Add(HomeBlock.Drawn(y, 1, s => SurfaceText.Draw(s, 0, 0, Tr("Loading dashboard..."), Theme.Muted, width)));
                st.Spacer();
            }

            y = st.Content(1);
            blocks.Add(HomeBlock.Drawn(y, 1, s =>
            {
                int x = SurfaceText.Draw(s, 0, 0, Tr("Executives"), Theme.Accent.WithAttribute(CellAttributes.Bold, true), width);
                SurfaceText.Draw(s, x + 2, 0, Tr("Ask about fleet state in plain language and dispatch work straight from the conversation."), Theme.Muted, width - x - 2);
            }));
            int askTop = y;
            blocks.Add(HomeBlock.For(AskButtons, st.Place(AskButtons, 1).Y, 1, 0, 0, askTop));
            st.Spacer();
            if (Alerts.Items.Count > 0)
            {
                int alertRows = Alerts.HeightFor(width);
                blocks.Add(HomeBlock.For(Alerts, st.Place(Alerts, alertRows).Y, alertRows));
                st.Spacer();
            }

            blocks.Add(HomeBlock.For(Kpis, st.Place(Kpis, 3).Y, 3));
            st.Spacer();
            if (Shortcuts.Visible)
            {
                blocks.Add(HomeBlock.For(Shortcuts, st.Place(Shortcuts, 3).Y, 3));
                st.Spacer();
            }

            if (Health.Visible)
            {
                int ht = st.Content(1);
                blocks.Add(HomeBlock.Drawn(ht, 1, s => SurfaceText.Draw(s, 0, 0, Tr("Vessel health"), Theme.Accent, width)));
                blocks.Add(HomeBlock.For(Health, st.Place(Health, 4).Y, 4, 0, 0, ht));
                st.Spacer();
            }

            MissionHistorySummaryResult? h = History;
            int historyTop = st.Content(1);
            blocks.Add(HomeBlock.Drawn(historyTop, 1, s =>
            {
                int x = SurfaceText.Draw(s, 0, 0, Tr("Mission History"), Theme.Accent, width) + 3;
                x += SurfaceText.Draw(s, x, 0, (h?.TotalCount ?? 0) + " " + Tr("Total"), Theme.Text, width - x) + 3;
                x += SurfaceText.Draw(s, x, 0, (h?.CompleteCount ?? 0) + " " + Tr("Complete"), Theme.Success, width - x) + 3;
                x += SurfaceText.Draw(s, x, 0, (h?.FailedCount ?? 0) + " " + Tr("Failed"), Theme.Error, width - x) + 3;
                if ((h?.OtherCount ?? 0) > 0) SurfaceText.Draw(s, x, 0, h!.OtherCount + " " + Tr("Other"), Theme.Muted, width - x);
            }));
            int fh = HistoryFilters.PreferredHeight(width);
            blocks.Add(HomeBlock.For(HistoryFilters, st.Place(HistoryFilters, fh).Y, fh, 0, 0, historyTop));
            blocks.Add(HomeBlock.For(Chart, st.Content(12), 12));
            y = st.Content(1);
            blocks.Add(HomeBlock.Drawn(y, 1, s =>
            {
                int x = SurfaceText.Draw(s, 0, 0, "# " + Tr("Complete"), Theme.Success, width) + 3;
                x += SurfaceText.Draw(s, x, 0, "x " + Tr("Failed"), Theme.Error, width - x) + 3;
                SurfaceText.Draw(s, x, 0, ". " + Tr("Other"), Theme.Muted, width - x);
            }));
            st.Spacer();

            if (ActiveVoyages.Count > 0)
            {
                int vt = st.Content(1);
                string voyageTitle = ActiveVoyageTotal > ActiveVoyages.Count
                    ? Tr("Voyage Progress") + " (" + ActiveVoyages.Count + "/" + ActiveVoyageTotal + ")"
                    : Tr("Voyage Progress");
                blocks.Add(HomeBlock.Drawn(vt, 1, s => SurfaceText.Draw(s, 0, 0, voyageTitle, Theme.Accent, width)));
                int rows = Math.Min(ActiveVoyages.Count, ActiveVoyagePageSize) + 1;
                blocks.Add(HomeBlock.For(Voyages, st.Place(Voyages, rows).Y, rows, 0, 0, vt));
                st.Spacer();
            }

            int mt = st.Content(1);
            blocks.Add(HomeBlock.Drawn(mt, 1, s => SurfaceText.Draw(s, 0, 0, Tr("Recent Missions"), Theme.Accent, width)));
            // The filters and the View all button share their rows, side by side, each in its own box (one column
            // between them is the shared edge).
            int split = Math.Max(10, width - 20);
            int mfh = MissionFilters.PreferredHeight(split);
            y = st.Place(MissionFilters, mfh).Y;
            blocks.Add(HomeBlock.For(MissionFilters, y, mfh, 0, split, mt));
            blocks.Add(HomeBlock.For(_ViewAll, y, 1, Math.Min(width - 1, split + 1), width, mt));
            int mrows = Math.Max(2, Math.Min(Missions.Rows.Count, 10) + 1);
            blocks.Add(HomeBlock.For(Missions, st.Place(Missions, mrows).Y, mrows, 0, 0, mt));
            st.Spacer();

            if (RecentEvents.Items.Count > 0)
            {
                int sy = st.Content(1);
                blocks.Add(HomeBlock.Drawn(sy, 1, s => SurfaceText.Draw(s, 0, 0, Tr("Recent Events"), Theme.Accent, width)));
                blocks.Add(HomeBlock.For(RecentEvents, st.Place(RecentEvents, RecentEvents.Items.Count).Y, RecentEvents.Items.Count, 0, 0, sy));
            }

            return blocks;
        }

        private bool MissionKey(MissionSummary m, char c)
        {
            switch (c)
            {
                case 'o':
                    Context.Navigate("/missions/" + Uri.EscapeDataString(m.Id));
                    return true;
                case 'j':
                    ShowJson(Context.Loc.T("Mission") + ": " + m.Title, m);
                    return true;
                case 'r':
                    if (!Restartable(m)) return false;
                    RestartMission(m);
                    return true;
                case 'y':
                    Copy(m.Id, "Mission ID");
                    return true;
                default:
                    return false;
            }
        }

        private static bool Restartable(MissionSummary m)
        {
            return m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.Cancelled || m.Status == MissionStatusEnum.LandingFailed;
        }

        private void MissionMenu(MissionSummary m)
        {
            List<ActionMenuItem> items = new List<ActionMenuItem>
            {
                new ActionMenuItem(Tr("View Detail"), () => Context.Navigate("/missions/" + Uri.EscapeDataString(m.Id)), "o"),
                new ActionMenuItem(Tr("View JSON"), () => ShowJson(Context.Loc.T("Mission") + ": " + m.Title, m), "j"),
            };
            if (Restartable(m)) items.Add(new ActionMenuItem(Tr("Restart"), () => RestartMission(m), "r"));
            items.Add(new ActionMenuItem("! " + Tr("Delete"), () => DeleteMission(m), "Del"));
            ShowMenu(m.Title, items);
        }

        private void RestartMission(MissionSummary m)
        {
            Call((c, t) => c.Missions.RestartAsync(m.Id, t), r => LoadAll(), null, ex => ShowMessage(Tr("Restart failed: {{message}}", LocalizationArgs.Of("message", ex.Message))));
        }

        private void DeleteMission(MissionSummary m)
        {
            Confirm("Delete Mission", Tr("Delete this mission?"), () =>
            {
                Run((c, t) => c.Missions.DeleteAsync(m.Id, t), LoadAll, null, ex => ShowMessage(FailureText.Of(Context.Loc, "Failed to delete mission.", ex)));
            }, "Delete");
        }

        private void VoyageMenu(VoyageProgress v)
        {
            ShowMenu(v.Voyage?.Title ?? v.Voyage?.Id ?? "", new List<ActionMenuItem>
            {
                new ActionMenuItem(Tr("View JSON"), () => ShowVoyageJson(v), "j"),
            });
        }

        private void ShowVoyageJson(VoyageProgress v)
        {
            ShowJson(Context.Loc.T("Voyage") + ": " + (v.Voyage?.Title ?? v.Voyage?.Id ?? ""), v.Voyage);
        }

        #endregion
    }
}
