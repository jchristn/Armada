namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Tui.Approvals;
    using Armada.Tui.Input;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit.Input;
    using TUIKit.Widgets;
    using Button = Armada.Tui.Widgets.Button;
    using ButtonRow = Armada.Tui.Widgets.ButtonRow;

    /// <summary>
    /// Settings, Server tab (dashboard <c>Server.tsx</c> with <c>RepositoryHealthSettingsSection</c>,
    /// <c>ImportFleetActionSettings</c>, <c>CliPermissionSettings</c>, <c>RetentionSettings</c>, <c>ExecutiveSettings</c>, and
    /// <c>WeathertopSettings</c>):
    /// the minimum for reviewers; health, uptime, connection, and tunnel
    /// cards; server detail fields; every settings group with its own Save (and Discard where the dashboard has it),
    /// the dashboard's validation messages, and <c>Ctrl+S</c> saving the group that holds focus; MCP snippets and
    /// system paths to copy; database backup to a chosen path and restore from a chosen file; and the server actions
    /// (setup wizard, health check, restart, rebuild with a live build log, roll back, stop, factory reset), with
    /// proxy-mode blocking and admin gating as on the dashboard. Not thread-safe.
    /// </summary>
    public class ServerSettingsScreen : StackScreen
    {
        #region Public-Members

        /// <summary>
        /// Page header.
        /// </summary>
        public ScreenHeader Header { get; }

        /// <summary>
        /// Health, uptime, connection, and remote tunnel cards.
        /// </summary>
        public KpiBar StatusCards { get; } = new KpiBar();

        /// <summary>
        /// The scrolling settings form.
        /// </summary>
        public FormView Form { get; } = new FormView();

        /// <summary>
        /// Last health result, or null.
        /// </summary>
        public HealthResult? Health { get; private set; } = null;

        /// <summary>
        /// Last settings, or null.
        /// </summary>
        public SettingsData? Settings { get; private set; } = null;

        /// <summary>
        /// Proxy session context from the last load, or null.
        /// </summary>
        public ProxySessionContext? ProxyContext { get; private set; } = null;

        /// <summary>
        /// Latest rebuild status, or null before a rebuild starts.
        /// </summary>
        public RebuildStatus? Rebuild { get; private set; } = null;

        /// <summary>
        /// True while rebuild status polling runs.
        /// </summary>
        public bool RebuildPolling { get; private set; } = false;

        /// <summary>
        /// Rebuild status poll interval in milliseconds (the dashboard's 1.5 s).
        /// </summary>
        public int RebuildPollIntervalMs
        {
            get { return _RebuildPollIntervalMs; }
            set { _RebuildPollIntervalMs = Math.Clamp(value, 10, 60000); }
        }

        /// <summary>
        /// Settings groups by key (server, rebuild, agent, planning, repositoryHealth, import, fleetActions,
        /// permissions, retention, ask, remoteControl).
        /// </summary>
        public IReadOnlyDictionary<string, ServerSettingsGroup> Groups
        {
            get { return _Groups; }
        }

        /// <summary>
        /// True when connected through Armada.Proxy with a deployment selected (local-only actions are blocked).
        /// </summary>
        public bool ProxyMode
        {
            get { return !String.IsNullOrEmpty(ProxyContext?.SelectedInstanceId ?? Context.Session.Proxy?.SelectedInstanceId); }
        }

        /// <summary>
        /// True for global administrators (backup, server actions, repository health editing).
        /// </summary>
        public bool IsAdmin
        {
            get { return Context.Session.IsGlobalAdmin; }
        }

        /// <summary>Admiral port.</summary>
        public InputField AdmiralPort { get; } = new InputField();

        /// <summary>MCP port.</summary>
        public InputField McpPort { get; } = new InputField();

        /// <summary>Max captains.</summary>
        public InputField MaxCaptains { get; } = new InputField();

        /// <summary>Self vessel (the vessel with Armada's source).</summary>
        public SelectField<string> SelfVessel { get; } = new SelectField<string>();

        /// <summary>Build slot retention.</summary>
        public InputField SlotRetention { get; } = new InputField();

        /// <summary>Heartbeat interval.</summary>
        public InputField HeartbeatInterval { get; } = new InputField();

        /// <summary>Stall threshold.</summary>
        public InputField StallThreshold { get; } = new InputField();

        /// <summary>Stage check timeout.</summary>
        public InputField StageCheckTimeout { get; } = new InputField();

        /// <summary>Default landing mode.</summary>
        public SelectField<string> DefaultLandingMode { get; } = new SelectField<string>();

        /// <summary>Require a Harbor for launch; hidden while the server does not report the setting.</summary>
        public ToggleField RequireHarborForLaunch { get; } = new ToggleField();

        /// <summary>Agent: mark stages after a failed one Blocked instead of Cancelled.</summary>
        public ToggleField BlockDependentsOfFailedStages { get; } = new ToggleField();

        /// <summary>Agent: captain that runs the format-only repair turn (blank: the stage's own captain).</summary>
        public InputField OutputRepairNormalizer { get; } = new InputField();

        /// <summary>Minutes a conversation on a vessel stays idle before its reading dock is reclaimed.</summary>
        public InputField ReadingDockIdle { get; } = new InputField();

        /// <summary>Repository health numeric fields by key (intervalMinutes, ..., thresholds.behindWarn, ...).</summary>
        public Dictionary<string, InputField> HealthFields { get; } = new Dictionary<string, InputField>(StringComparer.Ordinal);

        /// <summary>Repository health: fetch before evaluating.</summary>
        public ToggleField FetchBeforeEvaluate { get; } = new ToggleField();

        /// <summary>Repository health scored criteria toggles.</summary>
        public Dictionary<VesselHealthCriterionEnum, ToggleField> Criteria { get; } = new Dictionary<VesselHealthCriterionEnum, ToggleField>();

        /// <summary>Vessel import allowed roots (one per line).</summary>
        public MultilineField AllowedRoots { get; } = new MultilineField();

        /// <summary>Vessel import excluded folder names (one per line).</summary>
        public MultilineField ExcludedNames { get; } = new MultilineField();

        /// <summary>Vessel import max depth.</summary>
        public InputField ImportMaxDepth { get; } = new InputField();

        /// <summary>Vessel import inline batch limit.</summary>
        public InputField ImportInlineLimit { get; } = new InputField();

        /// <summary>Vessel import categorization time limit.</summary>
        public InputField ImportCategorization { get; } = new InputField();

        /// <summary>Fleet actions max concurrency.</summary>
        public InputField FleetMaxConcurrency { get; } = new InputField();

        /// <summary>Fleet actions default timeout.</summary>
        public InputField FleetDefaultTimeout { get; } = new InputField();

        /// <summary>Fleet actions max output bytes.</summary>
        public InputField FleetMaxOutput { get; } = new InputField();

        /// <summary>Fleet actions run retention.</summary>
        public InputField FleetRetention { get; } = new InputField();

        /// <summary>Retention: archive conversations after.</summary>
        public InputField RetentionAskArchive { get; } = new InputField();

        /// <summary>Retention: delete conversations after.</summary>
        public InputField RetentionAskDelete { get; } = new InputField();

        /// <summary>Retention: jobs.</summary>
        public InputField RetentionJobs { get; } = new InputField();

        /// <summary>Retention: import batches.</summary>
        public InputField RetentionImports { get; } = new InputField();

        /// <summary>Retention: decided CLI tool permission requests.</summary>
        public InputField RetentionCliPermissions { get; } = new InputField();

        /// <summary>Retention: wakes.</summary>
        public InputField RetentionWakes { get; } = new InputField();

        /// <summary>Retention: what arrived at triggers.</summary>
        public InputField RetentionFires { get; } = new InputField();

        /// <summary>Retention: handled incoming items.</summary>
        public InputField RetentionInbox { get; } = new InputField();

        /// <summary>Retention: sent notifications.</summary>
        public InputField RetentionDeliveries { get; } = new InputField();

        /// <summary>Retention: archive reports after.</summary>
        public InputField RetentionReportArchive { get; } = new InputField();

        /// <summary>Retention: delete reports after.</summary>
        public InputField RetentionReportDelete { get; } = new InputField();

        /// <summary>Black box retention: days until an unpinned entry expires.</summary>
        public InputField BlackBoxRetentionDays { get; } = new InputField();

        /// <summary>Black box retention: days after resolution until a resolved entry expires.</summary>
        public InputField BlackBoxResolvedRetentionDays { get; } = new InputField();

        /// <summary>Black box retention: most entries per vessel.</summary>
        public InputField BlackBoxMaxEntriesPerVessel { get; } = new InputField();

        /// <summary>Black box retention: global cap in megabytes.</summary>
        public InputField BlackBoxMaxTotalMegabytes { get; } = new InputField();

        /// <summary>Black box retention: minutes between garbage collection runs.</summary>
        public InputField BlackBoxGcInterval { get; } = new InputField();

        /// <summary>Black box retention: keep the current entry of a mission that still exists.</summary>
        public ToggleField BlackBoxKeepLatest { get; } = new ToggleField();

        /// <summary>Black box retention: delete a mission's entries when it is purged.</summary>
        public ToggleField BlackBoxDeleteWithMission { get; } = new ToggleField();

        /// <summary>Black box retention: delete a vessel's entries when it is deleted.</summary>
        public ToggleField BlackBoxDeleteWithVessel { get; } = new ToggleField();

        /// <summary>Executives: the captain reports the outcome of finished work.</summary>
        public ToggleField AskReportResults { get; } = new ToggleField();

        /// <summary>Executives: the captain narrates milestones when idle.</summary>
        public ToggleField AskNarrateMilestones { get; } = new ToggleField();

        /// <summary>Executives: messages replayed to the captain each turn.</summary>
        public InputField AskHistoryTurns { get; } = new InputField();

        /// <summary>Executives: work tracker interval in seconds.</summary>
        public InputField AskTrackerInterval { get; } = new InputField();

        /// <summary>Executives: narration timeout in seconds.</summary>
        public InputField AskNarrationTimeout { get; } = new InputField();

        /// <summary>Executives: turn timeout in minutes.</summary>
        public InputField AskTurnTimeout { get; } = new InputField();

        /// <summary>Executives: the captains that answer when neither the conversation nor the employee names one.</summary>
        public RecordListField<EmployeeCaptainPriority> AskCaptains { get; } = new RecordListField<EmployeeCaptainPriority>(p => "");

        /// <summary>Executives: what a turn does when no listed captain is free.</summary>
        public SelectField<string> AskCaptainsExhaustion { get; } = new SelectField<string>();

        /// <summary>Executives: warning that no captain matches the list, empty when there is none.</summary>
        public TextBlock AskCaptainsWarning { get; } = new TextBlock("", t => t.Warning);

        /// <summary>Usage cost: show the API-equivalent cost priced from Weathertop rate cards.</summary>
        public ToggleField WeathertopEnabled { get; } = new ToggleField();

        /// <summary>Usage cost: Weathertop base URL.</summary>
        public InputField WeathertopBaseUrl { get; } = new InputField();

        /// <summary>Usage cost: minutes between rate card refreshes.</summary>
        public InputField WeathertopRefreshMinutes { get; } = new InputField();

        /// <summary>Usage cost: seconds to wait for one Weathertop request.</summary>
        public InputField WeathertopTimeoutSeconds { get; } = new InputField();

        /// <summary>Usage cost: Test connection (refresh the rate cards now and show the status).</summary>
        public Button WeathertopTestButton { get; }

        /// <summary>Minimum for reviewers: percent of the planted defects for Economy work, or empty.</summary>
        public InputField MinimumEconomy { get; } = new InputField();

        /// <summary>Minimum for reviewers: percent of the planted defects for Standard work, or empty.</summary>
        public InputField MinimumStandard { get; } = new InputField();

        /// <summary>Minimum for reviewers: percent of the planted defects for Premium work, or empty.</summary>
        public InputField MinimumPremium { get; } = new InputField();

        /// <summary>Last Weathertop pricing status, or null before it loads (or when the server predates it).</summary>
        public UsagePricingStatus? WeathertopStatus { get; private set; } = null;

        /// <summary>CLI tool permissions: default policy of turns.</summary>
        public SelectField<string> PermissionsTurnDefault { get; } = new SelectField<string>();

        /// <summary>CLI tool permissions: mission default policy.</summary>
        public SelectField<string> PermissionsMissionDefault { get; } = new SelectField<string>();

        /// <summary>CLI tool permissions: owners may approve their own requests.</summary>
        public ToggleField PermissionsOwnerApproval { get; } = new ToggleField();

        /// <summary>CLI tool permissions: how long a run waits for an answer before it is stopped, in seconds.</summary>
        public InputField PermissionsParkSeconds { get; } = new InputField();

        /// <summary>Remote tunnel enabled.</summary>
        public ToggleField RemoteEnabled { get; } = new ToggleField();

        /// <summary>Tunnel URL.</summary>
        public InputField TunnelUrl { get; } = new InputField();

        /// <summary>Instance id override.</summary>
        public InputField InstanceId { get; } = new InputField();

        /// <summary>Enrollment token (masked).</summary>
        public InputField EnrollmentToken { get; } = new InputField();

        /// <summary>Proxy shared password (masked).</summary>
        public InputField ProxyPassword { get; } = new InputField();

        /// <summary>Connect timeout.</summary>
        public InputField ConnectTimeout { get; } = new InputField();

        /// <summary>Tunnel heartbeat interval.</summary>
        public InputField TunnelHeartbeat { get; } = new InputField();

        /// <summary>Reconnect base delay.</summary>
        public InputField ReconnectBase { get; } = new InputField();

        /// <summary>Reconnect max delay.</summary>
        public InputField ReconnectMax { get; } = new InputField();

        /// <summary>Allow invalid certificates.</summary>
        public ToggleField AllowInvalidCertificates { get; } = new ToggleField();

        /// <summary>Rebuild branch picker.</summary>
        public SelectField<string> BranchPicker { get; } = new SelectField<string>();

        /// <summary>Rebuild ref (branch, tag, or commit; blank for HEAD).</summary>
        public InputField BuildRef { get; } = new InputField();

        /// <summary>Read-only detail and path values by English label.</summary>
        public Dictionary<string, ServerTextField> Values { get; } = new Dictionary<string, ServerTextField>(StringComparer.Ordinal);

        /// <summary>Backup and restore buttons (null for non-admins).</summary>
        public ButtonRow? BackupButtons { get; private set; } = null;

        /// <summary>Server action buttons (null for non-admins).</summary>
        public List<ButtonRow> ActionRows { get; } = new List<ButtonRow>();

        #endregion

        #region Private-Members

        private static readonly VesselHealthCriterionEnum[] _AllCriteria = new VesselHealthCriterionEnum[]
        {
            VesselHealthCriterionEnum.GitDivergence, VesselHealthCriterionEnum.WorkingTree, VesselHealthCriterionEnum.Branches,
            VesselHealthCriterionEnum.CommitRecency, VesselHealthCriterionEnum.Dependencies, VesselHealthCriterionEnum.Vulnerabilities,
            VesselHealthCriterionEnum.TestInfrastructure, VesselHealthCriterionEnum.ContinuousIntegration,
            VesselHealthCriterionEnum.ArmadaReadiness, VesselHealthCriterionEnum.MissionOutcomes,
        };

        private readonly SelectField<string> _UsageEnabled = new SelectField<string>();
        private readonly SelectField<string> _UsagePty = new SelectField<string>();
        private readonly InputField _UsageInterval = new InputField();
        private readonly InputField _UsageTimeout = new InputField();
        private readonly InputField _UsageConcurrency = new InputField();
        private readonly InputField _UsageHostConcurrency = new InputField();
        private readonly InputField _UsageBackoff = new InputField();
        private readonly SelectField<string> _SelectionMode = new SelectField<string>();
        private readonly SelectField<string> _SelectionStrategy = new SelectField<string>();
        private readonly SelectField<string> _SelectionUnknown = new SelectField<string>();
        private readonly InputField _SelectionReserve = new InputField();
        private readonly InputField _SelectionComfortable = new InputField();
        private readonly InputField _SelectionPerAttempt = new InputField();
        private readonly InputField _SelectionFreshness = new InputField();
        private readonly InputField _SelectionUnknownRetry = new InputField();
        private readonly InputField _SelectionCooldown = new InputField();
        private readonly InputField _SelectionSettlementLag = new InputField();
        private readonly InputField _SelectionMaxUnsettled = new InputField();
        private readonly InputField _SelectionRetention = new InputField();
        private readonly InputField _SelectionMaxCandidates = new InputField();
        private readonly Dictionary<string, string> _AskCaptainNames = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly TextBlock _SelectionNote = new TextBlock("", t => t.Muted);
        private readonly TextBlock _SelectionCross = new TextBlock("", t => t.Error);
        private readonly InputField _SelectionApiKeyWindow = new InputField();
        private readonly SelectField<string> _LoginVerification = new SelectField<string>();
        private readonly InputField _LoginVerifyInterval = new InputField();
        private readonly InputField _LoginProbeTimeout = new InputField();
        private readonly InputField _LoginExpiryWarning = new InputField();
        private readonly InputField _LoginUsageRefresh = new InputField();
        private readonly SelectField<string> _LoginRenewal = new SelectField<string>();
        private readonly InputField _LoginRenewalLead = new InputField();
        private readonly SelectField<string> _LoginIdentity = new SelectField<string>();
        private readonly SelectField<string> _LoginAdmiralTerminal = new SelectField<string>();
        private readonly InputField _LoginManagedRoot = new InputField();
        private readonly InputField _LoginKeyFile = new InputField();
        private readonly InputField _LoginKeyBytes = new InputField();
        private readonly SelectField<string> _LoginGeminiFile = new SelectField<string>();
        private readonly MultilineField _LoginKeyVariables = new MultilineField();
        private readonly MultilineField _LoginInherited = new MultilineField();
        private readonly InputField _LoginAgyMinimum = new InputField();
        private readonly InputField _LoginAgyTimeout = new InputField();
        private readonly MultilineField _LoginAgyKnown = new MultilineField();
        private readonly TextBlock _LoginCross = new TextBlock("", t => t.Error);
        private readonly Dictionary<string, ServerSettingsGroup> _Groups = new Dictionary<string, ServerSettingsGroup>(StringComparer.Ordinal);
        private readonly Dictionary<IWidget, ServerSettingsGroup> _MemberGroups = new Dictionary<IWidget, ServerSettingsGroup>();
        private readonly List<KeyValuePair<FormRow, TextBlock>> _Notes = new List<KeyValuePair<FormRow, TextBlock>>();
        private readonly List<IWidget> _LockableFields = new List<IWidget>();
        private readonly List<IWidget> _HealthEditable = new List<IWidget>();
        private readonly List<IWidget> _AdminOnlyEditable = new List<IWidget>();
        private readonly TextBlock _HealthCross = new TextBlock("", t => t.Error);
        private readonly TextBlock _HealthNoCriteria = new TextBlock("", t => t.Warning);
        private readonly TextBlock _ProxyNote = new TextBlock("", t => t.Warning);
        private FormRow? _HealthCrossRow = null;
        private readonly Dictionary<string, TextBlock> _DirtyMarkers = new Dictionary<string, TextBlock>(StringComparer.Ordinal);
        private Button? _RestoreButton = null;
        private Button? _BackupButton = null;
        private Button? _SetupButton = null;
        private Button? _RestartButton = null;
        private Button? _RebuildButton = null;
        private Button? _BuildLogButton = null;
        private Button? _RollbackButton = null;
        private Button? _StopButton = null;
        private Button? _ResetButton = null;
        private bool _BackupLoading = false;
        private bool _SuppressRemoteConfirm = false;
        private bool _WeathertopTesting = false;
        private readonly TextBlock _WeathertopStatusText = new TextBlock("", t => t.Muted);
        private string? _BranchesFor = null;
        private int _RebuildPollIntervalMs = 1500;
        private CancellationTokenSource? _PollCts = null;
        private LogViewer? _RebuildLog = null;
        private ViewerModal? _RebuildModal = null;
        private bool _Loaded = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate and load.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public ServerSettingsScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            WeathertopTestButton = new Button("Test connection", TestWeathertop);
            Header = new ScreenHeader("Server Settings", "Admiral server health, configuration, and operational controls.");
            Header.AddButton("Refresh", LoadData, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            AddFixed(StatusCards, w => StatusCards.PreferredHeight);
            Form.ShowButtons = false;
            BuildForm();
            AddFill(Form);
            Scope.Focus(Form);
            Form.Scope.FocusFirst();
            UpdateCards();
            LoadData();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> TypingHints
        {
            get
            {
                return new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Ctrl+S", "Save section"),
                    new KeyValuePair<string, string>("Ctrl+R", "Reveal")
                };
            }
        }

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                return new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Tab", "Next field"),
                    new KeyValuePair<string, string>("Ctrl+S", "Save section"),
                    new KeyValuePair<string, string>("y", "Copy"),
                    new KeyValuePair<string, string>("Ctrl+R", "Reveal"),
                };
            }
        }

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return LoadData;
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            string p = ScreenKey + ".";
            List<ArmadaCommand> list = new List<ArmadaCommand>();
            list.Add(Cmd(p + "save", "Save section", SaveFocusedGroup, () => FocusedGroup() != null));
            if (IsAdmin)
            {
                list.Add(Cmd(p + "backup", "Backup Now", Backup, () => !_BackupLoading));
                list.Add(Cmd(p + "restore", "Restore from Backup", Restore, () => !ProxyMode));
                list.Add(Cmd(p + "setup", "Setup Wizard", OpenSetupWizard, () => !ProxyMode));
                list.Add(Cmd(p + "health", "Health Check", HealthCheck, null));
                list.Add(Cmd(p + "restart", "Restart Server", RestartServer, () => !ProxyMode));
                list.Add(Cmd(p + "rebuild", "Rebuild Armada", RebuildServer, () => !ProxyMode));
                list.Add(Cmd(p + "build-log", "Build Log", OpenBuildLog, () => Rebuild != null && Rebuild.Status != null));
                list.Add(Cmd(p + "rollback", "Roll Back", Rollback, () => !ProxyMode && Rebuild != null && Rebuild.Status == ServerRebuildStatusEnum.Succeeded && !String.IsNullOrEmpty(Rebuild.PreviousSlot)));
                list.Add(Cmd(p + "stop", "Stop Server", StopServer, () => !ProxyMode));
                list.Add(Cmd(p + "reset", "Factory Reset", FactoryReset, () => !ProxyMode));
            }

            return list;
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (key.Code == KeyCode.Character && (key.Modifiers & KeyModifiers.Ctrl) != 0 && Char.ToLowerInvariant((char)key.Rune) == 's')
            {
                SaveFocusedGroup();
                return true;
            }

            return base.HandleKey(key);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            StopPolling();
            base.OnDeactivated();
        }

        /// <summary>
        /// Load health, settings, and the proxy context (F5 and auto-refresh). Groups with unsaved edits keep them.
        /// </summary>
        public void LoadData()
        {
            Task.Run(async () =>
            {
                HealthResult? health = null;
                SettingsData? settings = null;
                ProxySessionContext? proxy = null;
                Exception? healthFailure = null;
                Exception? settingsFailure = null;
                try { health = await Context.Client.Status.GetHealthAsync().ConfigureAwait(false); } catch (Exception ex) { healthFailure = ex; }
                try { settings = await Context.Client.Server.GetSettingsAsync().ConfigureAwait(false); } catch (Exception ex) { settingsFailure = ex; }
                try { proxy = await Context.Client.Auth.GetProxySessionContextAsync().ConfigureAwait(false); } catch (Exception) { }
                Context.Dispatcher.Post(() =>
                {
                    if (health != null) Health = health;
                    ProxyContext = proxy;
                    if (settings != null)
                    {
                        Settings = settings;
                        ApplySettings(settings, null);
                    }

                    if (health == null && settings == null) Banner = FailureText.Of(Context.Loc, "Failed to load server data.", settingsFailure ?? healthFailure);
                    else if (settings == null) Banner = FailureText.Of(Context.Loc, "Failed to load server settings. Health data is available, but configuration and backup sections could not be loaded.", settingsFailure);
                    else Banner = "";
                    _Loaded = true;
                    ApplyLocks();
                    UpdateCards();
                    UpdateValues();
                    LoadBranches();
                });
            });
            LoadWeathertopStatus();
            ScreenOps.Quiet(Context, () => ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), Context.Client.Vessels.ListAsync), r =>
            {
                string current = SelfVessel.Value ?? "";
                List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("-- none --")) };
                foreach (Vessel v in r?.Objects ?? new List<Vessel>()) options.Add(new SelectOption<string>(v.Id, v.Name + " (" + v.Id + ")"));
                bool dirty = _Groups["rebuild"].IsDirty;
                SelfVessel.Options = options;
                SelfVessel.SetValue(current);
                if (!dirty) _Groups["rebuild"].MarkClean();
            });
        }

        /// <summary>
        /// Save the group that holds focus (what <c>Ctrl+S</c> does).
        /// </summary>
        public void SaveFocusedGroup()
        {
            ServerSettingsGroup? group = FocusedGroup();
            if (group != null) group.SaveButton.Press();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void BeforeRender(int width, int height)
        {
            BannerStyle = ProxyMode ? (Func<Armada.Tui.Theming.ArmadaTheme, TUIKit.CellStyle>)(t => t.Warning) : t => t.Error;
            if (ProxyMode)
            {
                string instance = ProxyContext?.SelectedInstance?.InstanceId ?? ProxyContext?.SelectedInstanceId ?? Context.Session.Proxy?.SelectedInstanceId ?? "";
                Banner = Context.Loc.T("This page is connected through Armada.Proxy for {{instanceId}}. Local server settings, tunnel settings, setup, restore, shutdown, and factory reset are blocked in remote mode.",
                    LocalizationArgs.Of("instanceId", instance.Length > 0 ? instance : Context.Loc.T("the selected deployment")));
            }

            int dirtyGroups = _Groups.Values.Count(g => g.Editable && g.IsDirty);
            Header.Status = dirtyGroups > 0 ? Context.Loc.T("Unsaved changes") + " (" + dirtyGroups + ")" : "";
            Header.StatusStyle = t => t.Warning;
            foreach (ServerSettingsGroup g in _Groups.Values)
            {
                g.UpdateButtons();
                if (_DirtyMarkers.TryGetValue(g.Key, out TextBlock? marker)) marker.Text = g.Editable && g.IsDirty ? "Unsaved changes" : "";
            }

            ServerSettingsGroup weathertop = _Groups["weathertop"];
            WeathertopTestButton.Enabled = weathertop.Editable && !weathertop.IsDirty && !_WeathertopTesting && (WeathertopStatus?.Enabled ?? Settings?.Weathertop?.Enabled ?? false);
            List<string> cross = HealthCrossErrors();
            _HealthCross.Text = String.Join("\n", cross);
            if (_HealthCrossRow != null) _HealthCrossRow.Height = Math.Max(1, cross.Count);
            _SelectionCross.Text = String.Join("\n", SelectionCrossErrors());
            _LoginCross.Text = String.Join("\n", RuntimeLoginCrossErrors());
            _HealthNoCriteria.Text = Criteria.Values.Any(c => c.Value) ? "" : "With no scored criteria every vessel is Unknown overall.";
            int noteWidth = Math.Max(20, width * 2 / 3 - 2);
            foreach (KeyValuePair<FormRow, TextBlock> note in _Notes)
            {
                note.Key.Height = Math.Max(1, note.Value.Lines(noteWidth).Count);
            }

            UpdateCards();
            UpdateActionButtons();
        }

        #endregion

        #region Private-Methods

        private static ArmadaCommand Cmd(string id, string title, Action handler, Func<bool>? enabled)
        {
            ArmadaCommand c = new ArmadaCommand(id, title, CommandMenuEnum.Actions, handler);
            c.IsEnabled = enabled;
            return c;
        }

        private ServerSettingsGroup? FocusedGroup()
        {
            IWidget? focused = Form.Scope.Focused;
            if (focused != null && _MemberGroups.TryGetValue(focused, out ServerSettingsGroup? group)) return group;
            return null;
        }

        private void BuildForm()
        {
            string[] details = new string[] { "Version", "API URL", "Admiral Port", "MCP Port", "WebSocket Port", "Tunnel State", "Tunnel Instance", "Tunnel Latency", "Tunnel Last Heartbeat" };
            string[] detailHelp = new string[]
            {
                "Currently running Armada server build version.",
                "Base URL of the Armada REST API serving this dashboard.",
                "REST API port currently serving the Armada dashboard and API.",
                "Port currently serving the Armada MCP HTTP endpoint.",
                "Port currently serving the Armada WebSocket endpoint.",
                "Current outbound tunnel connection state reported by the server.",
                "Remote tunnel instance identifier currently advertised to Armada.Proxy.",
                "Most recent measured round-trip latency for the remote tunnel.",
                "Timestamp of the most recent remote tunnel heartbeat.",
            };
            for (int i = 0; i < details.Length; i++) AddValue(details[i], null);

            // Server Configuration.
            Form.AddSection("Server Configuration");
            ServerSettingsGroup server = Group("server", "Save Server Config", SaveServerConfig, null);
            AddNumber(server, "Admiral Port", AdmiralPort, "REST API port (1-65535)", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 65535));
            AddNumber(server, "MCP Port", McpPort, "MCP server port (1-65535)", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 65535));
            AddNumber(server, "Max Captains", MaxCaptains, "Maximum captains (0 = unlimited)", v => ServerSettingsRules.AtLeast(Context.Loc, v, 0, null));
            AddButtons(server);

            // Rebuild Armada.
            Form.AddSection("Rebuild Armada");
            AddNote("Designate the vessel that holds Armada's own source so the \"Rebuild Armada\" button knows what to build. Rebuilding forces a server restart; if you are running Harbor, restart it manually afterward.");
            ServerSettingsGroup rebuild = Group("rebuild", "Save Rebuild Settings", SaveRebuildSettings, null);
            SelfVessel.ModalHost = Context.Modals;
            SelfVessel.PickerTitle = "Self Vessel ID";
            SelfVessel.Options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("-- none --")) };
            SelfVessel.SetValue("");
            AddTracked(rebuild, "Self Vessel ID", SelfVessel, "The vessel holding Armada source. Select none to disable rebuild.");
            AddNumber(rebuild, "Slot Retention", SlotRetention, "Number of published build slots to keep on disk for rollback.", v => ServerSettingsRules.AtLeast(Context.Loc, v, 1, null));
            AddButtons(rebuild);

            // Agent Settings.
            Form.AddSection("Agent Settings");
            ServerSettingsGroup agent = Group("agent", "Save Agent Settings", SaveAgentSettings, null);
            AddNumber(agent, "Heartbeat Interval (seconds)", HeartbeatInterval, "Health check interval, minimum 5 seconds", v => ServerSettingsRules.Between(Context.Loc, v, 5, 10080));
            AddNumber(agent, "Stall Threshold (minutes)", StallThreshold, "Minutes before a captain is considered stalled", v => ServerSettingsRules.AtLeast(Context.Loc, v, 1, null));
            // Empty when the server does not report it (an older Admiral): left out of the save rather than refused.
            AddNumber(agent, "Stage Check Timeout (minutes)", StageCheckTimeout, "Minutes each stage-check command may run", v => String.IsNullOrWhiteSpace(v) ? null : ServerSettingsRules.Between(Context.Loc, v, 1, 240));
            DefaultLandingMode.ModalHost = Context.Modals;
            DefaultLandingMode.PickerTitle = "Default Landing Mode";
            DefaultLandingMode.Options = LandingModeInfo.All.Where(m => m.Value.Length > 0).Select(m => new SelectOption<string>(m.Value, Context.Loc.T(m.Label))).ToList();
            DefaultLandingMode.SetValue(nameof(LandingModeEnum.MergeAndPush));
            AddTracked(agent, "Default Landing Mode", DefaultLandingMode, "How finished missions land when neither the vessel nor the voyage sets a landing mode (default Merge and Push).");
            RequireHarborForLaunch.Caption = "Require Harbor for Launch";
            RequireHarborForLaunch.Visible = false;
            AddTracked(agent, "Harbor", RequireHarborForLaunch, "When on, a mission waits for a Harbor (for example a disconnected laptop) instead of running on the Admiral host. Turn on when the Admiral (for example in Docker) has no claude, codex, or mux installed.");
            BlockDependentsOfFailedStages.Caption = "Block Stages After a Failure";
            BlockDependentsOfFailedStages.Visible = false;
            AddTracked(agent, "Failure blocking", BlockDependentsOfFailedStages, "When on, the stages after a failed stage show Blocked and the voyage stays open until you restart the failed stage. Off (the default): they are cancelled and the voyage ends Failed; restarting the failed stage still restores them.");
            OutputRepairNormalizer.Visible = false;
            AddTracked(agent, "Format Repair Captain", OutputRepairNormalizer, "Captain ID that restates a stage's report in its contract's format when the work is done but the format is wrong. Blank uses the stage's own captain.");
            AddButtons(agent);

            // Conversation Settings.
            Form.AddSection("Conversation Settings");
            ServerSettingsGroup conversations = Group("conversations", "Save Conversation Settings", SaveConversationSettings, null);
            AddNumber(conversations, "Reading Dock Idle (minutes)", ReadingDockIdle, "Minutes a conversation on a vessel may sit idle before its reading dock is reclaimed (5 to 10080)", v => ServerSettingsRules.Between(Context.Loc, v, 5, 10080));
            AddButtons(conversations);

            BuildRepositoryHealth();
            BuildImportAndFleet();
            BuildCliPermissions();
            BuildUsage();
            BuildSelection();
            BuildRuntimeLogins();
            BuildRetention();
            BuildBlackBoxRetention();
            BuildAsk();
            BuildVerification();
            BuildWeathertop();
            BuildRemoteControl();
            BuildMcp();

            Form.AddSection("System Paths");
            AddValue("Data Directory", "Path to the Armada data directory.");
            AddValue("Database Path", "Path to the Armada SQLite database file.");
            AddValue("Log Directory", "Path where Armada writes server and captain logs.");
            AddValue("Docks Directory", "Path where Armada stores captain worktrees and docks.");
            AddValue("Repos Directory", "Path where Armada stores cloned repositories.");

            if (IsAdmin)
            {
                Form.AddSection("Database Backup");
                BackupButtons = new ButtonRow();
                _BackupButton = BackupButtons.Add(new Button("Backup Now", Backup));
                _RestoreButton = BackupButtons.Add(new Button("Restore from Backup", Restore));
                Form.AddField("", BackupButtons, "Backup download remains available through the proxy relay, but restore is blocked remotely by proxy policy.");

                Form.AddSection("Server Actions");
                _ProxyNote.Text = "";
                AddNoteBlock(_ProxyNote);
                ButtonRow first = new ButtonRow();
                _SetupButton = first.Add(new Button("Setup Wizard", OpenSetupWizard));
                first.Add(new Button("Health Check", HealthCheck));
                _RestartButton = first.Add(new Button("Restart Server", RestartServer));
                Form.AddField("", first);
                ActionRows.Add(first);
                BranchPicker.ModalHost = Context.Modals;
                BranchPicker.PickerTitle = "Branch";
                BranchPicker.Options = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("current HEAD")) };
                BranchPicker.SetValue("");
                BranchPicker.ValueChanged += (s, e) => { if (e.NewValue != null) BuildRef.Value = e.NewValue; };
                Form.AddField("Branch", BranchPicker, "Branch to build. Choose a branch or type a tag/commit in the box.");
                BuildRef.Placeholder = "ref (blank = HEAD)";
                Form.AddField("Ref", BuildRef, "Branch, tag, or commit to build. Leave blank to build the current HEAD.");
                ButtonRow rebuildRow = new ButtonRow();
                _RebuildButton = rebuildRow.Add(new Button("Rebuild Armada", RebuildServer));
                _BuildLogButton = rebuildRow.Add(new Button("Build Log", OpenBuildLog));
                _RollbackButton = rebuildRow.Add(new Button("Roll Back", Rollback));
                Form.AddField("", rebuildRow);
                ActionRows.Add(rebuildRow);
                ButtonRow danger = new ButtonRow();
                _StopButton = danger.Add(new Button("Stop Server", StopServer));
                _ResetButton = danger.Add(new Button("Factory Reset", FactoryReset));
                Form.AddField("", danger);
                ActionRows.Add(danger);
            }
        }

        private void BuildRepositoryHealth()
        {
            Form.AddSection("Repository Health");
            AddNote("Controls scheduled vessel health evaluation, dependency freshness, and the thresholds behind Warn and Fail. Changes apply immediately.");
            if (!IsAdmin) AddNote("Only administrators can change these settings.");
            ServerSettingsGroup g = Group("repositoryHealth", "Save Repository Health Settings", SaveRepositoryHealth, null);
            AddHealthNumber(g, "intervalMinutes", "Evaluation interval (minutes)", "Minutes between scheduled evaluations; 0 turns the schedule off.", 0, 10080);
            AddHealthNumber(g, "maxConcurrency", "Max concurrency", "Vessels evaluated at the same time within one job.", 1, 32);
            AddHealthNumber(g, "dependencyMaxAgeHours", "Dependency result max age (hours)", "Refresh dependency results after this long even when manifests are unchanged.", 1, 720);
            AddHealthNumber(g, "dependencyCommandTimeoutSeconds", "Dependency command timeout (seconds)", "Timeout for each dotnet or npm call; a timeout grades Unknown.", 10, 900);
            AddHealthNumber(g, "staleBranchDays", "Stale branch age (days)", "A branch whose last commit is older than this counts as stale.", 1, 3650);
            AddHealthNumber(g, "missionWindowDays", "Mission failure window (days)", "Window for counting failed and landing-failed missions.", 1, 90);
            FetchBeforeEvaluate.Caption = "Fetch before evaluating";
            AddTracked(g, "Fetch", FetchBeforeEvaluate, "Run git fetch before measuring divergence. If the fetch fails, divergence is Unknown.");
            _HealthEditable.Add(FetchBeforeEvaluate);
            Form.AddSection("Scored criteria");
            AddNote("The overall status is the worst status among these criteria.");
            foreach (VesselHealthCriterionEnum c in _AllCriteria)
            {
                ToggleField toggle = new ToggleField(false, CriterionLabel(c));
                Criteria[c] = toggle;
                AddTracked(g, "", toggle, null);
                _HealthEditable.Add(toggle);
            }

            AddNoteBlock(_HealthNoCriteria);
            Form.AddSection("Thresholds");
            AddHealthNumber(g, "thresholds.behindWarn", "Behind: warn at", "Commits behind the default branch that warn.", 1, 100000);
            AddHealthNumber(g, "thresholds.behindFail", "Behind: fail at", "Commits behind the default branch that fail.", 1, 100000);
            AddHealthNumber(g, "thresholds.staleBranchWarn", "Stale branches: warn at", "Stale branches that warn.", 1, 10000);
            AddHealthNumber(g, "thresholds.staleBranchFail", "Stale branches: fail at", "Stale branches that fail.", 1, 10000);
            AddHealthNumber(g, "thresholds.missionFailureWarn", "Failed missions: warn at", "Recent failed missions that warn.", 1, 1000);
            AddHealthNumber(g, "thresholds.missionFailureFail", "Failed missions: fail at", "Recent failed missions that fail.", 1, 1000);
            g.CrossErrors = HealthCrossErrors;
            Form.AddField("", _HealthCross);
            _HealthCrossRow = Form.Rows[Form.Rows.Count - 1];
            AddButtons(g);
        }

        private void BuildImportAndFleet()
        {
            Form.AddSection("Vessel Import");
            AddNote("Controls where the import wizard may browse and discover repositories on the Admiral host. Changes apply immediately.");
            ServerSettingsGroup import = Group("import", "Save Import Settings", SaveImport, () => DiscardGroup("import"));
            import.RequireDirty = true;
            AllowedRoots.Placeholder = "/Users/alex/Code";
            AllowedRoots.ExternalEditor = text => Context.External.EditTextAsync(text, ".txt");
            AllowedRoots.Dispatcher = Context.Dispatcher;
            AddTracked(import, "Allowed roots", AllowedRoots, "Absolute folders that browse and discover are limited to. Empty means the user profile folder of the account running the Admiral.", 4);
            ExcludedNames.Placeholder = "node_modules";
            ExcludedNames.ExternalEditor = text => Context.External.EditTextAsync(text, ".txt");
            ExcludedNames.Dispatcher = Context.Dispatcher;
            AddTracked(import, "Excluded folder names", ExcludedNames, "Folder names discovery never descends into. Names starting with a dot are always skipped.", 5);
            AddNumber(import, "Max depth", ImportMaxDepth, "Folder levels searched below each scan root (1-16, default 6).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 16));
            AddNumber(import, "Inline batch limit", ImportInlineLimit, "Largest selection imported inside the request; larger imports run as a background job (1-500, default 25).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 500));
            AddNumber(import, "Fleet categorization time limit (minutes)", ImportCategorization, "Longest a captain may spend recommending fleets for an import before it is stopped (1-240, default 20).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 240));
            AddButtons(import);

            Form.AddSection("Fleet Actions");
            AddNote("Limits for commands and missions run across many vessels. Changes apply immediately.");
            ServerSettingsGroup fleet = Group("fleetActions", "Save Fleet Action Settings", SaveFleetActions, () => DiscardGroup("fleetActions"));
            fleet.RequireDirty = true;
            AddNumber(fleet, "Max concurrency", FleetMaxConcurrency, "Command targets executing at once across every run on the Admiral (1-32, default 8).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 32));
            AddNumber(fleet, "Default timeout (seconds)", FleetDefaultTimeout, "Timeout for new Command actions that do not set one (5-7200, default 300).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 7200));
            AddNumber(fleet, "Max output bytes", FleetMaxOutput, "Bytes kept per output stream per target; the end of the stream is kept (1024-1048576, default 65536).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1024, 1048576));
            AddNumber(fleet, "Run retention (days)", FleetRetention, "Finished runs older than this are pruned (1-3650, default 30).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 3650));
            AddButtons(fleet);
        }

        private void BuildCliPermissions()
        {
            Form.AddSection("CLI Tool Permissions");
            AddNote("How CLI captains handle shell commands, file edits, and fetches that need permission when no conversation, employee or captain sets a policy. Refuse lets the CLI refuse them; Approve in Armada asks an approver here (Claude Code, Mux 1.5 or later, pi, and API endpoints; other runtimes fall back to Refuse); Bypass runs them without asking.");
            if (!IsAdmin) AddNote("Only administrators can change these settings.");
            ServerSettingsGroup g = Group("permissions", "Save CLI Tool Permissions", SavePermissions, () => DiscardGroup("permissions"));
            g.RequireDirty = true;
            foreach (SelectField<string> field in new[] { PermissionsTurnDefault, PermissionsMissionDefault })
            {
                field.ModalHost = Context.Modals;
                // Bypass is always listed so a stored Bypass shows; only admins may choose it.
                field.Options = CliPermissionPolicyChoice.Options(Context.Loc, false, null, IsAdmin, CliPermissionPolicyEnum.Bypass);
                CliPermissionPolicyChoice.GuardBypass(Context, field, () => IsAdmin);
            }

            PermissionsTurnDefault.PickerTitle = "Turn default";
            PermissionsMissionDefault.PickerTitle = "Mission default";
            PermissionsTurnDefault.SetValue(CliPermissionPolicyChoice.ValueOf(new CliPermissionSettings().TurnDefaultPolicy));
            PermissionsMissionDefault.SetValue(CliPermissionPolicyChoice.ValueOf(new CliPermissionSettings().MissionDefaultPolicy));
            AddTracked(g, "Turn default", PermissionsTurnDefault, "Used by the turns of an executive, such as its answers in a conversation, when nothing nearer sets a policy (default Approve in Armada). Narrations and summaries never ask; they refuse instead.");
            AddTracked(g, "Mission default", PermissionsMissionDefault, "Used by missions when neither the employee nor its captain sets a policy (default Bypass). A rule that denies every command turns Bypass into Refuse.");
            AddNumber(g, "Stop the run after (seconds)", PermissionsParkSeconds, "How long a run waits for an answer before it is stopped with its work kept (10-3600, default 600). The request stays open, and the answer starts the run again.", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 10, 3600));
            PermissionsOwnerApproval.Caption = "Let owners approve their own requests";
            AddTracked(g, "Owner approval", PermissionsOwnerApproval, "When on, the owner of a conversation or mission may allow or deny its requests. Admins and tenant admins can always decide; only they can create rules.");
            foreach (IWidget w in new IWidget[] { PermissionsTurnDefault, PermissionsMissionDefault, PermissionsParkSeconds, PermissionsOwnerApproval }) _AdminOnlyEditable.Add(w);
            AddButtons(g);
        }

        private void BuildUsage()
        {
            Form.AddSection("Usage capture");
            if (!IsAdmin) AddNote("Only administrators can change these settings.");
            foreach (IWidget widget in new IWidget[] { _UsageEnabled, _UsagePty, _UsageInterval, _UsageTimeout, _UsageConcurrency, _UsageHostConcurrency, _UsageBackoff }) _AdminOnlyEditable.Add(widget);
            ServerSettingsGroup group = Group("usageCapture", "Save Usage Settings", SaveUsage, () => DiscardGroup("usageCapture"));
            foreach (SelectField<string> field in new[] { _UsageEnabled, _UsagePty })
            {
                field.ModalHost = Context.Modals;
                field.Options = new List<SelectOption<string>> { new SelectOption<string>("inherit", Context.Loc.T("Inherit (enabled)")), new SelectOption<string>("true", Context.Loc.T("Enabled")), new SelectOption<string>("false", Context.Loc.T("Disabled")) };
                field.SetValue("inherit");
            }
            AddTracked(group, "Capture account usage", _UsageEnabled, null);
            AddTracked(group, "Allow PTY fallback", _UsagePty, null);
            AddNumber(group, "Minimum interval", _UsageInterval, "60..86400", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 60, 86400));
            AddNumber(group, "Probe timeout", _UsageTimeout, "1..300", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 300));
            AddNumber(group, "Maximum concurrent probes", _UsageConcurrency, "1..64", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 64));
            AddNumber(group, "Maximum probes per host", _UsageHostConcurrency, "1..64", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 64));
            AddNumber(group, "Maximum backoff", _UsageBackoff, "60..86400", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 60, 86400));
            AddButtons(group);
        }
        private void SaveUsage()
        {
            if (!IsAdmin) return;
            SaveWith(_Groups["usageCapture"], () =>
            {
                UsageCaptureSettings usage = Settings?.UsageCapture ?? new UsageCaptureSettings();
                usage.Enabled = _UsageEnabled.Value == "inherit" ? null : _UsageEnabled.Value == "true";
                usage.AllowPtyFallback = _UsagePty.Value == "inherit" ? null : _UsagePty.Value == "true";
                usage.MinimumIntervalSeconds = IntOf(_UsageInterval);
                usage.ProbeTimeoutSeconds = IntOf(_UsageTimeout);
                usage.MaximumConcurrentProbes = IntOf(_UsageConcurrency);
                usage.MaximumConcurrentProbesPerHost = IntOf(_UsageHostConcurrency);
                usage.MaximumBackoffSeconds = IntOf(_UsageBackoff);
                return new SettingsData { UsageCapture = usage };
            }, "Usage settings saved and applied.");
        }

        private void BuildSelection()
        {
            Form.AddSection("usageSelection.title");
            AddNoteBlock(_SelectionNote);
            if (!IsAdmin) AddNote("usageSelection.adminOnly");
            InputField[] numbers = new[] { _SelectionReserve, _SelectionComfortable, _SelectionPerAttempt, _SelectionFreshness, _SelectionUnknownRetry, _SelectionCooldown,
                _SelectionSettlementLag, _SelectionMaxUnsettled, _SelectionRetention, _SelectionMaxCandidates };
            foreach (IWidget widget in new IWidget[] { _SelectionMode, _SelectionStrategy, _SelectionUnknown }.Concat(numbers)) _AdminOnlyEditable.Add(widget);
            ServerSettingsGroup group = Group("usageSelection", "usageSelection.save", SaveSelection, () => DiscardGroup("usageSelection"));
            group.RequireDirty = true;
            foreach (SelectField<string> field in new[] { _SelectionMode, _SelectionStrategy, _SelectionUnknown }) field.ModalHost = Context.Modals;
            _SelectionMode.Options = SelectionModeOptions(true);
            _SelectionStrategy.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.FirstAvailable), Context.Loc.T("usageSelection.firstAvailable")),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.MostRemainingAllowance), Context.Loc.T("usageSelection.mostRemaining")),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.MostUsedAllowance), Context.Loc.T("usageSelection.mostUsed")),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.Fastest), Context.Loc.T("usageSelection.fastest"))
            };
            _SelectionUnknown.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>(nameof(UsageUnknownBehaviorEnum.AllowDeprioritized), Context.Loc.T("usageSelection.allowUnknown")),
                new SelectOption<string>(nameof(UsageUnknownBehaviorEnum.Wait), Context.Loc.T("usageSelection.waitUnknown"))
            };
            _SelectionMode.ValueChanged += (s, e) => UpdateSelectionNote();
            AddTracked(group, "usageSelection.mode", _SelectionMode, null);
            AddTracked(group, "usageSelection.strategy", _SelectionStrategy, "usageSelection.strategyHint");
            AddTracked(group, "usageSelection.unknown", _SelectionUnknown, null);
            AddNote("usageSelection.advanced");
            AddNumber(group, "usageSelection.reservePercent", _SelectionReserve, "0..95", v => ServerSettingsRules.DecimalRange(Context.Loc, v, 0, 95));
            AddNumber(group, "usageSelection.comfortableHeadroomPercent", _SelectionComfortable, "1..100", v => ServerSettingsRules.DecimalRange(Context.Loc, v, 1, 100));
            AddNumber(group, "usageSelection.perAttemptReservationPercent", _SelectionPerAttempt, "0.1..25", v => ServerSettingsRules.DecimalRange(Context.Loc, v, 0.1, 25));
            AddNumber(group, "usageSelection.maximumFreshnessSeconds", _SelectionFreshness, "120..86400", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 120, 86400));
            AddNumber(group, "usageSelection.unknownRetrySeconds", _SelectionUnknownRetry, "5..3600", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 3600));
            AddNumber(group, "usageSelection.providerCooldownSeconds", _SelectionCooldown, "5..3600", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 3600));
            AddNumber(group, "usageSelection.settlementLagSeconds", _SelectionSettlementLag, "0..3600", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 0, 3600));
            AddNumber(group, "usageSelection.maximumUnsettledSeconds", _SelectionMaxUnsettled, "60..86400", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 60, 86400));
            AddNumber(group, "usageSelection.decisionRetentionDays", _SelectionRetention, "7..1825", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 7, 1825));
            AddNumber(group, "usageSelection.maximumCandidates", _SelectionMaxCandidates, "1..10000", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 10000));
            _AdminOnlyEditable.Add(_SelectionApiKeyWindow);
            AddNumber(group, "API key spend window (hours)", _SelectionApiKeyWindow, RangeHint("Hours of token use counted when ranking API key logins by spend.", 1, 168), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 168));
            group.CrossErrors = SelectionCrossErrors;
            Form.AddField("", _SelectionCross);
            AddButtons(group);
            UpdateSelectionNote();
        }

        private List<SelectOption<string>> SelectionModeOptions(bool enforcementAvailable)
        {
            List<SelectOption<string>> options = new List<SelectOption<string>>
            {
                new SelectOption<string>(nameof(UsageSelectionModeEnum.Disabled), Context.Loc.T("usageSelection.disabled")),
                new SelectOption<string>(nameof(UsageSelectionModeEnum.Observe), Context.Loc.T("usageSelection.observe"))
            };
            if (enforcementAvailable) options.Add(new SelectOption<string>(nameof(UsageSelectionModeEnum.Enforce), Context.Loc.T("usageSelection.enforce")));
            return options;
        }

        /// <summary>
        /// Captain selection protected reserve field (percentage points).
        /// </summary>
        public InputField SelectionReserve => _SelectionReserve;

        /// <summary>
        /// Captain selection comfortable headroom field (percentage points).
        /// </summary>
        public InputField SelectionComfortable => _SelectionComfortable;

        /// <summary>
        /// Captain selection mode, policy and override explanation shown above the group.
        /// </summary>
        public TextBlock SelectionNote => _SelectionNote;

        /// <summary>
        /// Captain selection cross-field errors (comfortable headroom must exceed the reserve).
        /// </summary>
        public TextBlock SelectionCross => _SelectionCross;

        /// <summary>
        /// Captain selection API key spend window field (hours, 1 to 168).
        /// </summary>
        public InputField SelectionApiKeyWindow => _SelectionApiKeyWindow;

        /// <summary>
        /// Runtime logins: whether the Admiral verifies logins on its own schedule ("true" or "false").
        /// </summary>
        public SelectField<string> LoginVerification => _LoginVerification;

        /// <summary>
        /// Runtime logins: minutes between scheduled verifications (5 to 1440).
        /// </summary>
        public InputField LoginVerifyInterval => _LoginVerifyInterval;

        /// <summary>
        /// Runtime logins: whether idle sign-ins are renewed ("true" or "false").
        /// </summary>
        public SelectField<string> LoginRenewal => _LoginRenewal;

        /// <summary>
        /// Runtime logins: whether the Admiral may open a sign-in terminal on its own desktop ("true" or "false").
        /// </summary>
        public SelectField<string> LoginAdmiralTerminal => _LoginAdmiralTerminal;

        /// <summary>
        /// Runtime logins: the per-harness API key variables, one <c>Harness=VARIABLE</c> per line.
        /// </summary>
        public MultilineField LoginKeyVariables => _LoginKeyVariables;

        /// <summary>
        /// Runtime logins: cross-field errors (API key variables and verified agy versions).
        /// </summary>
        public TextBlock LoginCross => _LoginCross;

        private bool SelectionReadOnly
        {
            get
            {
                UsageSelectionCapabilities? capability = Settings?.UsageSelectionCapabilities;
                return capability != null && (capability.EnvironmentOverride || !capability.AppliedLive);
            }
        }

        private void UpdateSelectionNote()
        {
            string key = _SelectionMode.Value == nameof(UsageSelectionModeEnum.Enforce) ? "usageSelection.enforceDescription"
                : _SelectionMode.Value == nameof(UsageSelectionModeEnum.Disabled) ? "usageSelection.disabledDescription" : "usageSelection.description";
            string text = Context.Loc.T(key);
            UsageSelectionCapabilities? capability = Settings?.UsageSelectionCapabilities;
            if (SelectionReadOnly) text += "\n" + Context.Loc.T("usageSelection.environment");
            if (capability != null && !capability.EnforcementAvailable) text += "\n" + Context.Loc.T("usageSelection.enforcementUnavailable");
            _SelectionNote.Text = text;
        }

        private List<string> SelectionCrossErrors()
        {
            double? reserve = ServerSettingsRules.ParseDouble(_SelectionReserve.Value);
            double? comfortable = ServerSettingsRules.ParseDouble(_SelectionComfortable.Value);
            List<string> errors = new List<string>();
            if (reserve.HasValue && comfortable.HasValue && comfortable.Value <= reserve.Value) errors.Add(Context.Loc.T("usageSelection.invalid"));
            return errors;
        }

        private void SaveSelection()
        {
            if (!IsAdmin || SelectionReadOnly) return;
            SaveWith(_Groups["usageSelection"], () =>
            {
                double reserve = ServerSettingsRules.ParseDouble(_SelectionReserve.Value) ?? throw new ArgumentException(Context.Loc.T("usageSelection.invalid"));
                double comfortable = ServerSettingsRules.ParseDouble(_SelectionComfortable.Value) ?? throw new ArgumentException(Context.Loc.T("usageSelection.invalid"));
                double perAttempt = ServerSettingsRules.ParseDouble(_SelectionPerAttempt.Value) ?? throw new ArgumentException(Context.Loc.T("usageSelection.invalid"));
                UsageSelectionSettings selection = Settings?.UsageSelection?.Copy() ?? new UsageSelectionSettings();
                selection.Mode = Enum.Parse<UsageSelectionModeEnum>(_SelectionMode.Value ?? nameof(UsageSelectionModeEnum.Observe));
                selection.Strategy = Enum.Parse<CaptainSelectionStrategyEnum>(_SelectionStrategy.Value ?? nameof(CaptainSelectionStrategyEnum.FirstAvailable));
                selection.UnknownUsageBehavior = Enum.Parse<UsageUnknownBehaviorEnum>(_SelectionUnknown.Value ?? nameof(UsageUnknownBehaviorEnum.AllowDeprioritized));
                selection.ReservePercent = reserve;
                selection.ComfortableHeadroomPercent = comfortable;
                selection.PerAttemptReservationPercent = perAttempt;
                selection.MaximumFreshnessSeconds = IntOf(_SelectionFreshness);
                selection.UnknownRetrySeconds = IntOf(_SelectionUnknownRetry);
                selection.ProviderCooldownSeconds = IntOf(_SelectionCooldown);
                selection.SettlementLagSeconds = IntOf(_SelectionSettlementLag);
                selection.MaximumUnsettledSeconds = IntOf(_SelectionMaxUnsettled);
                selection.DecisionRetentionDays = IntOf(_SelectionRetention);
                selection.MaximumCandidates = IntOf(_SelectionMaxCandidates);
                selection.ApiKeyWindowHours = IntOf(_SelectionApiKeyWindow);
                return new SettingsData { UsageSelection = selection, ExpectedUsageSelectionRevision = Settings?.UsageSelectionRevision };
            }, "usageSelection.saved");
        }

        private void BuildRuntimeLogins()
        {
            Form.AddSection("Runtime Logins");
            AddNote("How Armada checks, renews and shows the vendor accounts captains run as. Changes apply immediately; no restart is needed.");
            if (!IsAdmin) AddNote("Only administrators can change these settings.");
            foreach (IWidget widget in new IWidget[] { _LoginVerification, _LoginVerifyInterval, _LoginProbeTimeout, _LoginExpiryWarning, _LoginUsageRefresh, _LoginRenewal, _LoginRenewalLead,
                _LoginIdentity, _LoginAdmiralTerminal, _LoginManagedRoot, _LoginKeyFile, _LoginKeyBytes, _LoginGeminiFile, _LoginKeyVariables, _LoginInherited, _LoginAgyMinimum, _LoginAgyTimeout, _LoginAgyKnown })
                _AdminOnlyEditable.Add(widget);
            ServerSettingsGroup group = Group("runtimeLogins", "Save Runtime Login Settings", SaveRuntimeLogins, () => DiscardGroup("runtimeLogins"));
            group.RequireDirty = true;
            foreach (SelectField<string> field in new[] { _LoginVerification, _LoginRenewal, _LoginAdmiralTerminal, _LoginGeminiFile })
            {
                field.ModalHost = Context.Modals;
                field.Options = new List<SelectOption<string>> { new SelectOption<string>("true", Context.Loc.T("Enabled")), new SelectOption<string>("false", Context.Loc.T("Disabled")) };
                field.SetValue("true");
            }

            _LoginAdmiralTerminal.SetValue("false");
            _LoginIdentity.ModalHost = Context.Modals;
            _LoginIdentity.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>(nameof(RuntimeLoginIdentityDisplayEnum.Full), Context.Loc.T("Full (personal@example.com)")),
                new SelectOption<string>(nameof(RuntimeLoginIdentityDisplayEnum.Masked), Context.Loc.T("Masked (p***@example.com)"))
            };
            _LoginIdentity.SetValue(nameof(RuntimeLoginIdentityDisplayEnum.Full));

            Form.AddSection("Verification and usage");
            AddTracked(group, "Verify logins automatically", _LoginVerification, "Off stops only the scheduled check; Verify still works on demand and launches are unchanged.");
            AddNumber(group, "Verify every (minutes)", _LoginVerifyInterval, RangeHint("How often each active login is checked on its host.", 5, 1440), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 1440));
            AddNumber(group, "Check timeout (seconds)", _LoginProbeTimeout, RangeHint("How long one sign-in check may run on the host before it counts as failed.", 5, 120), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 120));
            AddNumber(group, "Warn before expiry (days)", _LoginExpiryWarning, RangeHint("Home and the Logins tab warn when a sign-in expires within this many days.", 1, 90), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 90));
            AddNumber(group, "Refresh usage every (minutes)", _LoginUsageRefresh, RangeHint("How often each subscription login's usage is read, even with no missions.", 5, 120), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 120));
            AddTracked(group, "Renew idle sign-ins", _LoginRenewal, "Off leaves each sign-in as the CLI wrote it; the CLI still renews it when a captain runs.");
            AddNumber(group, "Renew before expiry (minutes)", _LoginRenewalLead, RangeHint("Renewal never runs while a mission uses the login.", 5, 240), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 240));
            AddTracked(group, "Account email display", _LoginIdentity, "Masked shows only the first character and the domain, for shared screens and recordings.");
            AddTracked(group, "Admiral opens sign-in terminals", _LoginAdmiralTerminal, "Turn on only when the Admiral runs in a desktop session you sit at. Harbor logins follow their Harbor.");
            _LoginManagedRoot.Placeholder = "~/.armada/logins";
            _LoginManagedRoot.Validator = v => String.IsNullOrWhiteSpace(v) ? Context.Loc.T("Enter a directory, for example ~/.armada/logins.") : null;
            _LoginManagedRoot.ValueChanged += (s, e) => _LoginManagedRoot.ValidateField();
            AddTracked(group, "Managed login directory", _LoginManagedRoot, "Where Armada creates a directory for each new signed-in login, on the login's host. Existing logins keep their directory.");

            Form.AddSection("API keys at launch");
            _LoginKeyFile.Placeholder = "armada-api-key";
            _LoginKeyFile.Validator = v => PlainFileName(v) ? null : Context.Loc.T("Enter a plain file name with no folder separators.");
            _LoginKeyFile.ValueChanged += (s, e) => _LoginKeyFile.ValidateField();
            AddTracked(group, "API key file name", _LoginKeyFile, "The file inside an API key login's directory that holds its key, with owner-only access.");
            AddNumber(group, "Largest API key file (bytes)", _LoginKeyBytes, RangeHint("A key file larger than this is refused at launch.", 64, 1048576), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 64, 1048576));
            AddTracked(group, "Keep Gemini sign-ins in the login directory", _LoginGeminiFile, null);
            _LoginKeyVariables.Placeholder = "ClaudeCode=ANTHROPIC_API_KEY";
            _LoginKeyVariables.Dispatcher = Context.Dispatcher;
            AddTracked(group, "API key variables", _LoginKeyVariables, "One harness per line as Harness=VARIABLE, for example ClaudeCode=ANTHROPIC_API_KEY.", 4);
            _LoginInherited.Placeholder = "AWS_PROFILE";
            _LoginInherited.Dispatcher = Context.Dispatcher;
            AddTracked(group, "Credential variables removed at launch", _LoginInherited, "One per line. Removed from a captain's inherited environment before its login is applied.", 4);

            Form.AddSection("Antigravity");
            _LoginAgyMinimum.Placeholder = "1.5.7";
            _LoginAgyMinimum.Validator = v => NumericVersion(v) ? null : Context.Loc.T("Enter a numeric version such as 1.5.7.");
            _LoginAgyMinimum.ValueChanged += (s, e) => _LoginAgyMinimum.ValidateField();
            AddTracked(group, "Minimum agy version", _LoginAgyMinimum, "Antigravity captains on an older agy are refused at launch with a message naming the version.");
            AddNumber(group, "agy version check timeout (seconds)", _LoginAgyTimeout, RangeHint("How long the agy capability check may run before launch.", 1, 120), v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 120));
            _LoginAgyKnown.Placeholder = "1.5.18";
            _LoginAgyKnown.Dispatcher = Context.Dispatcher;
            AddTracked(group, "Verified agy versions", _LoginAgyKnown, "agy versions verified with Armada. A newer version that is not listed still runs, with a warning.", 3);
            group.CrossErrors = RuntimeLoginCrossErrors;
            Form.AddField("", _LoginCross);
            AddButtons(group);
        }

        private string RangeHint(string help, int min, int max)
        {
            return Context.Loc.T(help) + " " + Context.Loc.T("Range {{min}} to {{max}}.", LocalizationArgs.Of("min", Context.Loc.FormatNumber(min), "max", Context.Loc.FormatNumber(max)));
        }

        private static string Flag(bool value)
        {
            return value ? "true" : "false";
        }

        private static bool PlainFileName(string? value)
        {
            string trimmed = (value ?? "").Trim();
            return trimmed.Length > 0 && trimmed.IndexOf('/') < 0 && trimmed.IndexOf('\\') < 0 && trimmed != "." && trimmed != "..";
        }

        private static bool NumericVersion(string? value)
        {
            string[] parts = (value ?? "").Trim().Split('.');
            if (parts.Length < 2 || parts.Length > 4) return false;
            return parts.All(p => p.Length > 0 && p.All(Char.IsAsciiDigit));
        }

        private static bool VariableName(string value)
        {
            if (value.Length == 0 || !(Char.IsAsciiLetter(value[0]) || value[0] == '_')) return false;
            return value.All(c => Char.IsAsciiLetterOrDigit(c) || c == '_');
        }

        private Dictionary<AgentRuntimeEnum, string>? ParseKeyVariables(List<string> errors)
        {
            Dictionary<AgentRuntimeEnum, string> map = new Dictionary<AgentRuntimeEnum, string>();
            int before = errors.Count;
            foreach (string line in LinesOf(_LoginKeyVariables))
            {
                int eq = line.IndexOf('=');
                string name = eq > 0 ? line.Substring(0, eq).Trim() : "";
                string variable = eq > 0 ? line.Substring(eq + 1).Trim() : "";
                if (name.Length == 0 || Char.IsDigit(name[0]) || !Enum.TryParse<AgentRuntimeEnum>(name, true, out AgentRuntimeEnum runtime) || !Enum.IsDefined(typeof(AgentRuntimeEnum), runtime))
                {
                    errors.Add(Context.Loc.T("API key variables: \"{{line}}\" must start with a harness name such as ClaudeCode.", LocalizationArgs.Of("line", line)));
                    continue;
                }

                if (!VariableName(variable))
                {
                    errors.Add(Context.Loc.T("Enter an environment variable name such as ANTHROPIC_API_KEY."));
                    continue;
                }

                map[runtime] = variable;
            }

            return errors.Count == before ? map : null;
        }

        private List<string> RuntimeLoginCrossErrors()
        {
            List<string> errors = new List<string>();
            ParseKeyVariables(errors);
            List<string> versions = LinesOf(_LoginAgyKnown);
            if (versions.Any(v => !NumericVersion(v))) errors.Add(Context.Loc.T("Every version must be numeric, such as 1.5.18."));
            else if (versions.Count > 64) errors.Add(Context.Loc.T("List at most 64 versions."));
            return errors;
        }

        private void SaveRuntimeLogins()
        {
            if (!IsAdmin) return;
            SaveWith(_Groups["runtimeLogins"], () =>
            {
                List<string> errors = new List<string>();
                Dictionary<AgentRuntimeEnum, string> variables = ParseKeyVariables(errors) ?? throw new ArgumentException(String.Join(" ", errors));
                RuntimeLoginSettings logins = new RuntimeLoginSettings();
                logins.ManagedRoot = _LoginManagedRoot.Value;
                logins.VerificationEnabled = _LoginVerification.Value == "true";
                logins.VerifyIntervalMinutes = IntOf(_LoginVerifyInterval);
                logins.ProbeTimeoutSeconds = IntOf(_LoginProbeTimeout);
                logins.ExpiryWarningDays = IntOf(_LoginExpiryWarning);
                logins.UsageRefreshMinutes = IntOf(_LoginUsageRefresh);
                logins.RenewalEnabled = _LoginRenewal.Value == "true";
                logins.RenewalLeadMinutes = IntOf(_LoginRenewalLead);
                logins.IdentityDisplay = Enum.TryParse<RuntimeLoginIdentityDisplayEnum>(_LoginIdentity.Value, out RuntimeLoginIdentityDisplayEnum display) ? display : RuntimeLoginIdentityDisplayEnum.Full;
                logins.AdmiralOpensSignInTerminal = _LoginAdmiralTerminal.Value == "true";
                logins.AntigravityMinimumVersion = _LoginAgyMinimum.Value;
                logins.AntigravityKnownGoodVersions = LinesOf(_LoginAgyKnown);
                logins.AntigravityProbeTimeoutSeconds = IntOf(_LoginAgyTimeout);
                RuntimeLoginLaunchSettings launch = new RuntimeLoginLaunchSettings();
                launch.ApiKeyFileName = _LoginKeyFile.Value;
                launch.MaxApiKeyFileBytes = IntOf(_LoginKeyBytes);
                launch.GeminiForceFileStorage = _LoginGeminiFile.Value == "true";
                launch.ApiKeyVariables = variables;
                launch.InheritedCredentialVariables = LinesOf(_LoginInherited);
                logins.Launch = launch;
                return new SettingsData { RuntimeLogins = logins };
            }, "Runtime login settings saved and applied.");
        }

        private static string Dec(double value)
        {
            return value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        }

        private void BuildRetention()
        {
            Form.AddSection("Data Retention");
            AddNote("How long Armada keeps conversations, finished background jobs, and import history. 0 means never. Changes apply immediately; pruning runs in the background about once an hour.");
            ServerSettingsGroup g = Group("retention", "Save Retention Settings", SaveRetention, () => DiscardGroup("retention"));
            g.RequireDirty = true;
            Func<string, string?> range = v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 0, 3650);
            AddNumber(g, "Archive conversations after (days)", RetentionAskArchive, "Conversations with no activity for this long are archived; pinned conversations never are (0-3650, default 90).", range);
            AddNumber(g, "Delete conversations after (days)", RetentionAskDelete, "Conversations with no activity for this long are deleted with their messages; pinned conversations never are (0-3650, default 0).", range);
            AddNumber(g, "Job retention (days)", RetentionJobs, "Finished background jobs older than this are deleted; the latest of each kind is kept (0-3650, default 30).", range);
            AddNumber(g, "Import history retention (days)", RetentionImports, "Finished vessel import batches older than this are deleted; imported vessels are not affected (0-3650, default 90).", range);
            AddNumber(g, "CLI permission request retention (days)", RetentionCliPermissions, "Decided, expired, and cancelled CLI tool permission requests older than this are deleted; pending ones are kept (0-3650, default 90).", range);
            AddNumber(g, "Wake retention (days)", RetentionWakes, "Wakes of standing orders older than this are deleted (0-3650, default 90).", range);
            AddNumber(g, "Trigger log retention (days)", RetentionFires, "What arrived at a trigger longer ago than this is deleted (0-3650, default 90).", range);
            AddNumber(g, "Incoming item retention (days)", RetentionInbox, "Handled items that came in for an employee are deleted after this (0-3650, default 90).", range);
            AddNumber(g, "Notification log retention (days)", RetentionDeliveries, "What was sent to a notification address longer ago than this is deleted (0-3650, default 90).", range);
            AddNumber(g, "Archive reports after (days)", RetentionReportArchive, "Reports and briefs older than this leave the lists (0-3650, default 90).", range);
            AddNumber(g, "Delete reports after (days)", RetentionReportDelete, "Reports and briefs older than this are deleted (0-3650, default 0).", range);
            AddButtons(g);
        }

        private void BuildBlackBoxRetention()
        {
            Form.AddSection("Black Box Retention");
            AddNote("How long the black box keeps failure records and when garbage collection removes them. Pinned entries never expire. Storage status and a GC dry run are under Settings > Diagnostics > Storage. Changes apply immediately.");
            ServerSettingsGroup g = Group("blackBox", "Save Black Box Retention", SaveBlackBoxRetention, () => DiscardGroup("blackBox"));
            g.RequireDirty = true;
            AddNumber(g, "Retention (days)", BlackBoxRetentionDays, "Age at which an unpinned entry expires; 0 keeps entries forever (0-3650, default 180).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 0, 3650));
            AddNumber(g, "Resolved retention (days)", BlackBoxResolvedRetentionDays, "Days after resolution at which a resolved entry expires, when sooner; 0 means resolution does not shorten retention (0-3650, default 30).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 0, 3650));
            AddNumber(g, "Max entries per vessel", BlackBoxMaxEntriesPerVessel, "Above it the oldest unpinned, non-current entries are evicted (10-100000, default 1000).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 10, 100000));
            AddNumber(g, "Max total size (MB)", BlackBoxMaxTotalMegabytes, "Global cap on stored bytes; above it the oldest unpinned resolved entries go first (16-1048576, default 1024).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 16, 1048576));
            AddNumber(g, "GC interval (minutes)", BlackBoxGcInterval, "Minutes between garbage collection runs (5-1440, default 60).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 1440));
            BlackBoxKeepLatest.Caption = "Keep the latest entry of each mission";
            AddTracked(g, "Keep the latest entry of each mission", BlackBoxKeepLatest, "The current entry of a mission or voyage that still exists is kept past expiry.");
            BlackBoxDeleteWithMission.Caption = "Delete with the mission";
            AddTracked(g, "Delete with the mission", BlackBoxDeleteWithMission, "When a mission is purged, delete its entries too.");
            BlackBoxDeleteWithVessel.Caption = "Delete with the vessel";
            AddTracked(g, "Delete with the vessel", BlackBoxDeleteWithVessel, "When a vessel is deleted, delete its entries.");
            AddButtons(g);
        }

        private void BuildAsk()
        {
            Form.AddSection("Executives");
            AddNote("How conversations with your executives follow and report on the work they start. Changes apply immediately.");
            ServerSettingsGroup g = Group("ask", "Save Executive Settings", SaveAsk, () => DiscardGroup("ask"));
            g.RequireDirty = true;
            ExecutiveSettings defaults = new ExecutiveSettings();
            AskReportResults.Caption = "Report results when work finishes";
            AskReportResults.SetValue(defaults.ReportResultsOnCompletion, false);
            AddTracked(g, "Report results when work finishes", AskReportResults, "When work started from a conversation finishes, its captain posts a short report of the outcome. The final progress update always includes the outcome.");
            AskNarrateMilestones.Caption = "Narrate milestones";
            AskNarrateMilestones.SetValue(defaults.NarrateMilestones, false);
            AddTracked(g, "Narrate milestones", AskNarrateMilestones, "The captain writes progress updates in its own words when it is idle; otherwise a plain sentence is posted.");
            AddNumber(g, "Conversation history (messages)", AskHistoryTurns, "Recent messages replayed to the captain each turn; older history is represented by the conversation summary (2-200, default 20).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 2, 200));
            AddNumber(g, "Work tracking interval (seconds)", AskTrackerInterval, "Seconds between checks of tracked work; changes are also picked up immediately (2-300, default 5).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 2, 300));
            AddNumber(g, "Narration timeout (seconds)", AskNarrationTimeout, "Longest a milestone narration may take before the plain sentence is used instead (10-600, default 60).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 10, 600));
            AddNumber(g, "Turn timeout (minutes)", AskTurnTimeout, "Longest a captain turn may run before it is stopped and marked failed (1-120, default 15).", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 120));
            EmployeePriorityEditor.Attach(Context, ExecutiveCaptainRouter.ServerSettingName, AskCaptains, _AskCaptainNames);
            AskCaptains.EmptyText = "None (any captain that can answer)";
            AddTracked(g, ExecutiveCaptainRouter.ServerSettingName, AskCaptains, "Used when neither the conversation nor the employee names one. Does not affect missions.", 5);
            AddNote("a adds a priority; Enter edits; Del removes; Alt+Up/Down reorders.");
            AddNoteBlock(AskCaptainsWarning);
            AskCaptainsExhaustion.ModalHost = Context.Modals;
            AskCaptainsExhaustion.Options = Enum.GetValues<EmployeePriorityExhaustionEnum>()
                .Select(v => new SelectOption<string>(v.ToString(), Context.Loc.T(v == EmployeePriorityExhaustionEnum.Wait ? "Wait" : "Use any eligible captain"))).ToList();
            AskCaptainsExhaustion.PickerTitle = "When all priorities are unavailable";
            AskCaptainsExhaustion.SetValue(defaults.PriorityExhaustion.ToString());
            AddTracked(g, "When all priorities are unavailable", AskCaptainsExhaustion, "Wait keeps the turn waiting and never uses another captain. Use any eligible captain tries the others after the listed ones.");
            AddButtons(g);
        }

        private void BuildVerification()
        {
            Form.AddSection("Minimum for Reviewers");
            AddNote("The share of planted defects a reviewer must have found before it may review work of a tier. Armada sets none: while a box is empty, nobody is refused for it.");
            AddNote("A reviewer that was measured below the minimum does not get the review. The work waits for another one, or goes on with a note, as the Judge strength rule of the pipeline says; with the rule off, this does nothing. A reviewer that was never measured is not refused. A few reviews can be far off the truth, so measure with several runs first.");
            if (!IsAdmin) AddNote("Only administrators can change these settings.");
            ServerSettingsGroup g = Group("verification", "Save Minimums", SaveVerification, () => DiscardGroup("verification"));
            g.RequireDirty = true;
            AddMinimum(g, "Economy", MinimumEconomy);
            AddMinimum(g, "Standard", MinimumStandard);
            AddMinimum(g, "Premium", MinimumPremium);
            AddButtons(g);
        }

        private void AddMinimum(ServerSettingsGroup group, string tier, InputField field)
        {
            _AdminOnlyEditable.Add(field);
            field.Placeholder = "Not set";
            AddNumber(group, Context.Loc.T("{{tier}} work (%)", LocalizationArgs.Of("tier", Context.Loc.T(tier))), field, "0 to 100 percent, or empty for none.", v => String.IsNullOrWhiteSpace(v) || ServerSettingsRules.ParseDouble(v) is >= 0 and <= 100 ? null : Context.Loc.T("Must be from 0 to 100, or empty."));
        }

        private void SaveVerification()
        {
            SaveWith(_Groups["verification"], () => new SettingsData
            {
                Verification = new VerificationSettings { MinDetectionRate = new TierRateSettings { Economy = Share(MinimumEconomy), Standard = Share(MinimumStandard), Premium = Share(MinimumPremium) } }
            }, "The minimums for reviewers are saved and apply from the next review.");
        }

        private static double? Share(InputField field)
        {
            return ServerSettingsRules.ParseDouble(field.Value) / 100;
        }

        private static string PercentOf(double? share)
        {
            return share.HasValue ? Math.Round(share.Value * 100, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
        }

        private void BuildWeathertop()
        {
            Form.AddSection("Usage Cost (Weathertop)");
            AddNote("Weathertop publishes AI provider rate cards. When this is on, the Usage tab shows what token usage would cost at the provider's published API rates. Captains on a subscription login do not pay per token, so the figure is a comparison, not a bill.");
            if (!IsAdmin) AddNote("Only administrators can change these settings.");
            foreach (IWidget widget in new IWidget[] { WeathertopEnabled, WeathertopBaseUrl, WeathertopRefreshMinutes, WeathertopTimeoutSeconds }) _AdminOnlyEditable.Add(widget);
            ServerSettingsGroup g = Group("weathertop", "Save Weathertop Settings", SaveWeathertop, () => DiscardGroup("weathertop"));
            g.RequireDirty = true;
            WeathertopSettings defaults = new WeathertopSettings();
            WeathertopEnabled.Caption = "Show usage cost";
            WeathertopEnabled.SetValue(defaults.Enabled, false);
            AddTracked(g, "Show usage cost", WeathertopEnabled, "Show the API-equivalent cost of token usage on the Usage tab, priced from Weathertop rate cards. Armada downloads the rate cards and computes cost itself; usage is never sent to Weathertop.");
            WeathertopBaseUrl.Placeholder = WeathertopSettings.DefaultBaseUrl;
            WeathertopBaseUrl.Validator = v => UsageCostFormat.IsValidBaseUrl(v) ? null : Context.Loc.T("Must be an absolute http or https URL without a query.");
            WeathertopBaseUrl.ValueChanged += (s, e) => WeathertopBaseUrl.ValidateField();
            AddTracked(g, "Weathertop URL", WeathertopBaseUrl, "Absolute http or https URL of the Weathertop instance. The default is the public instance; a local container is usually http://weathertop:8000.");
            int refreshMin = WeathertopSettings.MinimumRefreshIntervalMinutes;
            int refreshMax = WeathertopSettings.MaximumRefreshIntervalMinutes;
            int timeoutMin = WeathertopSettings.MinimumRequestTimeoutSeconds;
            int timeoutMax = WeathertopSettings.MaximumRequestTimeoutSeconds;
            string refreshHint = Context.Loc.T("Minutes between rate card refreshes ({{min}}-{{max}}, default {{def}}).", LocalizationArgs.Of("min", refreshMin, "max", refreshMax, "def", defaults.RefreshIntervalMinutes));
            string timeoutHint = Context.Loc.T("Seconds to wait for one Weathertop request ({{min}}-{{max}}, default {{def}}).", LocalizationArgs.Of("min", timeoutMin, "max", timeoutMax, "def", defaults.RequestTimeoutSeconds));
            AddNumber(g, "Refresh interval (minutes)", WeathertopRefreshMinutes, refreshHint, v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, refreshMin, refreshMax));
            AddNumber(g, "Request timeout (seconds)", WeathertopTimeoutSeconds, timeoutHint, v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, timeoutMin, timeoutMax));
            _WeathertopStatusText.Translate = false;
            Form.AddField("Weathertop status", _WeathertopStatusText);
            _Notes.Add(new KeyValuePair<FormRow, TextBlock>(Form.Rows[Form.Rows.Count - 1], _WeathertopStatusText));
            WeathertopTestButton.Hint = Context.Loc.T("Fetch the Weathertop rate cards now with the saved settings and show the result. Save first; only GET requests are sent.");
            g.Buttons.Add(WeathertopTestButton);
            AddButtons(g);
            UpdateWeathertopStatus();
        }

        private void LoadWeathertopStatus()
        {
            ScreenOps.Quiet(Context, async () =>
            {
                try { return await Context.Client.Usage.GetPricingStatusAsync().ConfigureAwait(false); }
                catch (Exception) { return null; }
            }, status =>
            {
                WeathertopStatus = status;
                UpdateWeathertopStatus();
            });
        }

        private void UpdateWeathertopStatus()
        {
            _WeathertopStatusText.Text = WeathertopStatusText.Build(WeathertopStatus, Context.Loc);
        }

        private void TestWeathertop()
        {
            if (_WeathertopTesting || !WeathertopTestButton.Enabled) return;
            _WeathertopTesting = true;
            WeathertopTestButton.Label = "Testing...";
            ScreenOps.Run(Context, () => Context.Client.Usage.RefreshPricingAsync(), status =>
            {
                _WeathertopTesting = false;
                WeathertopTestButton.Label = "Test connection";
                if (status == null) return;
                WeathertopStatus = status;
                UpdateWeathertopStatus();
                if (status.State == "Ready")
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Connected to Weathertop: {{count}} priced models.", LocalizationArgs.Of("count", status.ModelCount));
                else
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Weathertop could not be reached: {{message}}", LocalizationArgs.Of("message", status.LastError ?? Context.Loc.T(status.State)));
            }, "Test connection", ex =>
            {
                _WeathertopTesting = false;
                WeathertopTestButton.Label = "Test connection";
            });
        }

        private void BuildRemoteControl()
        {
            Form.AddSection("Remote Control");
            AddNote("Outbound tunnel settings for connecting this Armada server to Armada.Proxy.");
            ServerSettingsGroup g = Group("remoteControl", "Save Remote Control Settings", SaveRemoteControl, null);
            RemoteEnabled.Caption = "Enable Remote Tunnel";
            RemoteEnabled.ValueChanged += (s, e) => OnRemoteEnabledChanged(e.NewValue);
            AddTracked(g, "Tunnel", RemoteEnabled, "Open an outbound remote-management tunnel from this Armada instance to Armada.Proxy.");
            AddTracked(g, "Tunnel URL", TunnelUrl, "Armada.Proxy base URL or explicit /tunnel endpoint used for remote management.");
            InstanceId.Placeholder = "Leave blank for auto-generated";
            AddTracked(g, "Instance ID Override", InstanceId, "Optional stable deployment identifier advertised to Armada.Proxy. Leave blank to let Armada derive one automatically.");
            EnrollmentToken.Masked = true;
            EnrollmentToken.Placeholder = "Optional bootstrap token";
            AddTracked(g, "Instance Enrollment Token", EnrollmentToken, "Optional extra admission token used only when Armada.Proxy requires instance enrollment tokens.");
            ProxyPassword.Masked = true;
            ProxyPassword.Placeholder = "Required: the password of your proxy";
            AddTracked(g, "Proxy Shared Password", ProxyPassword, "Shared secret used to authenticate this Armada instance to Armada.Proxy and to unlock Armada.Proxy browser access.");
            AddNumber(g, "Connect Timeout (seconds)", ConnectTimeout, "How long Armada waits for the proxy tunnel connection to open before treating the attempt as failed.", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 300));
            AddNumber(g, "Heartbeat Interval (seconds)", TunnelHeartbeat, "How often Armada sends tunnel heartbeats to keep the connection alive and measure latency.", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 5, 300));
            AddNumber(g, "Reconnect Base Delay (seconds)", ReconnectBase, "Initial reconnect backoff after a tunnel failure. Later retries grow from this base delay.", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 300));
            AddNumber(g, "Reconnect Max Delay (seconds)", ReconnectMax, "Maximum reconnect backoff between tunnel retry attempts.", v => ServerSettingsRules.WholeNumberRange(Context.Loc, v, 1, 3600));
            AllowInvalidCertificates.Caption = "Allow Invalid Certificates";
            AddTracked(g, "Certificates", AllowInvalidCertificates, "Allow self-signed or otherwise invalid TLS certificates for https/wss tunnel endpoints. Use only in trusted environments.");
            AddValue("Tunnel Status", null);
            AddValue("Tunnel Error", null);
            Values["Tunnel Error"].Style = t => t.Error;
            AddButtons(g);
        }

        private void BuildMcp()
        {
            Form.AddSection("MCP Configuration");
            AddNote("Client-specific MCP references for Claude, Codex, Gemini, and Cursor.");
            AddNote("MCP bootstrap commands are only valid when connected directly to an Armada server origin. Armada.Proxy does not relay the MCP endpoint.");
            foreach (string client in ServerMcpSnippets.Clients)
            {
                string title = ServerMcpSnippets.Title(client);
                TextBlock location = new TextBlock(ServerMcpSnippets.Location(client), t => t.Muted);
                location.Translate = false;
                Form.AddField(title, location);
                ServerTextField http = new ServerTextField(ServerMcpSnippets.Http(client, 7891));
                http.CopyRequested += (s, text) => Context.Clipboard.Copy(text, "Copied to clipboard");
                Values["mcp." + client + ".http"] = http;
                Form.AddField("HTTP", http, null, http.Lines().Count);
                ServerTextField stdio = new ServerTextField(ServerMcpSnippets.Stdio(client));
                stdio.CopyRequested += (s, text) => Context.Clipboard.Copy(text, "Copied to clipboard");
                Values["mcp." + client + ".stdio"] = stdio;
                Form.AddField("STDIO", stdio, null, stdio.Lines().Count);
            }
        }

        private ServerSettingsGroup Group(string key, string saveLabel, Action onSave, Action? onDiscard)
        {
            ServerSettingsGroup group = new ServerSettingsGroup(key, saveLabel, onSave, onDiscard);
            _Groups[key] = group;
            return group;
        }

        private void AddButtons(ServerSettingsGroup group)
        {
            Form.AddField("", group.Buttons);
            _MemberGroups[group.Buttons] = group;
            if (group.DiscardButton != null)
            {
                TextBlock marker = new TextBlock("", t => t.Warning);
                _DirtyMarkers[group.Key] = marker;
                Form.AddField("", marker);
            }

            group.MarkClean();
        }

        private T AddTracked<T>(ServerSettingsGroup group, string label, T field, string? hint, int height = 1) where T : IWidget
        {
            group.Track(field);
            Form.AddField(label, field, hint, height);
            _MemberGroups[field] = group;
            _LockableFields.Add(field);
            return field;
        }

        private void AddNumber(ServerSettingsGroup group, string label, InputField field, string hint, Func<string, string?> validator)
        {
            field.Validator = validator;
            field.ValueChanged += (s, e) => field.ValidateField();
            AddTracked(group, label, field, hint);
        }

        private void AddHealthNumber(ServerSettingsGroup group, string key, string label, string help, int min, int max)
        {
            InputField field = new InputField();
            HealthFields[key] = field;
            string hint = Context.Loc.T(help) + " " + Context.Loc.T("Range {{min}} to {{max}}.", LocalizationArgs.Of("min", Context.Loc.FormatNumber(min), "max", Context.Loc.FormatNumber(max)));
            AddNumber(group, label, field, hint, v => ServerSettingsRules.Between(Context.Loc, v, min, max));
            _HealthEditable.Add(field);
        }

        private void AddNote(string text)
        {
            AddNoteBlock(new TextBlock(text, t => t.Muted));
        }

        private void AddNoteBlock(TextBlock block)
        {
            Form.AddField("", block);
            _Notes.Add(new KeyValuePair<FormRow, TextBlock>(Form.Rows[Form.Rows.Count - 1], block));
        }

        private void AddValue(string label, string? help)
        {
            ServerTextField field = new ServerTextField("-");
            field.CopyRequested += (s, text) => Context.Clipboard.Copy(text, label);
            Values[label] = field;
            Form.AddField(label, field, help);
        }

        private static string CriterionLabel(VesselHealthCriterionEnum c)
        {
            switch (c)
            {
                case VesselHealthCriterionEnum.GitDivergence: return "Git divergence";
                case VesselHealthCriterionEnum.WorkingTree: return "Working tree";
                case VesselHealthCriterionEnum.Branches: return "Branches";
                case VesselHealthCriterionEnum.CommitRecency: return "Commit recency";
                case VesselHealthCriterionEnum.Dependencies: return "Dependencies";
                case VesselHealthCriterionEnum.Vulnerabilities: return "Vulnerabilities";
                case VesselHealthCriterionEnum.TestInfrastructure: return "Test infrastructure";
                case VesselHealthCriterionEnum.ContinuousIntegration: return "Continuous integration";
                case VesselHealthCriterionEnum.ArmadaReadiness: return "Armada readiness";
                case VesselHealthCriterionEnum.MissionOutcomes: return "Mission outcomes";
                default: return c.ToString();
            }
        }

        private List<string> HealthCrossErrors()
        {
            List<string> errors = new List<string>();
            Cross(errors, "behind", "Behind: fail at must be at least the warn value.");
            Cross(errors, "staleBranch", "Stale branches: fail at must be at least the warn value.");
            Cross(errors, "missionFailure", "Failed missions: fail at must be at least the warn value.");
            return errors;
        }

        private void Cross(List<string> errors, string stem, string message)
        {
            if (!HealthFields.TryGetValue("thresholds." + stem + "Warn", out InputField? warnField) || !HealthFields.TryGetValue("thresholds." + stem + "Fail", out InputField? failField)) return;
            int? warn = ServerSettingsRules.ParseInt(warnField.Value);
            int? fail = ServerSettingsRules.ParseInt(failField.Value);
            if (warnField.FieldError != null || failField.FieldError != null || !warn.HasValue || !fail.HasValue) return;
            if (fail.Value < warn.Value) errors.Add(Context.Loc.T(message));
        }

        private void ApplyLocks()
        {
            bool locked = ProxyMode;
            foreach (IWidget w in _LockableFields)
            {
                if (w is ArmadaWidget aw) aw.CanFocus = !locked;
            }

            foreach (IWidget w in _HealthEditable.Concat(_AdminOnlyEditable))
            {
                if (w is ArmadaWidget aw) aw.CanFocus = !locked && IsAdmin;
            }

            foreach (ServerSettingsGroup g in _Groups.Values) g.Editable = !locked && Settings != null;
            _Groups["repositoryHealth"].Editable = !locked && IsAdmin && Settings != null;
            // CLI tool permissions are global-admin settings; everyone else sees them read-only.
            _Groups["usageCapture"].Editable = !locked && IsAdmin && Settings != null;
            _Groups["runtimeLogins"].Editable = !locked && IsAdmin && Settings != null;
            // Captain selection is a global-admin policy; an environment override makes it read-only for everyone.
            _Groups["usageSelection"].Editable = !locked && IsAdmin && Settings != null && !SelectionReadOnly;
            _Groups["permissions"].Editable = !locked && IsAdmin && Settings != null;
            _Groups["verification"].Editable = !locked && IsAdmin && Settings != null && Settings.Verification != null;
            _Groups["weathertop"].Editable = !locked && IsAdmin && Settings != null && Settings.Weathertop != null;
            if (Form.Scope.Focused is ArmadaWidget focused && !focused.CanFocus) Form.Scope.FocusFirst();
        }

        private void ApplySettings(SettingsData s, ServerSettingsGroup? force)
        {
            Apply("server", force, () =>
            {
                AdmiralPort.Value = Num(s.AdmiralPort);
                McpPort.Value = Num(s.McpPort);
                MaxCaptains.Value = Num(s.MaxCaptains);
            });
            Apply("rebuild", force, () =>
            {
                string self = s.SelfVesselId ?? "";
                if (self.Length > 0 && !SelfVessel.Options.Any(o => o.Value == self))
                {
                    List<SelectOption<string>> options = new List<SelectOption<string>>(SelfVessel.Options);
                    options.Add(new SelectOption<string>(self, self));
                    SelfVessel.Options = options;
                }

                SelfVessel.SetValue(self);
                SlotRetention.Value = Num(s.RebuildSlotRetentionCount ?? 3);
            });
            Apply("agent", force, () =>
            {
                HeartbeatInterval.Value = Num(s.HeartbeatIntervalSeconds);
                StallThreshold.Value = Num(s.StallThresholdMinutes);
                StageCheckTimeout.Value = Num(s.StageCheckTimeoutMinutes);
                DefaultLandingMode.SetValue((s.LandingMode ?? LandingModeEnum.MergeAndPush).ToString());
                RequireHarborForLaunch.Visible = s.RequireHarborForLaunch.HasValue;
                RequireHarborForLaunch.SetValue(s.RequireHarborForLaunch ?? false, false);
                BlockDependentsOfFailedStages.Visible = s.BlockDependentsOfFailedStages.HasValue;
                BlockDependentsOfFailedStages.SetValue(s.BlockDependentsOfFailedStages ?? false, false);
                OutputRepairNormalizer.Visible = s.OutputRepairNormalizerCaptainId != null;
                OutputRepairNormalizer.Value = s.OutputRepairNormalizerCaptainId ?? "";
            });
            Apply("conversations", force, () =>
            {
                ReadingDockIdle.Value = Num(s.Conversations?.ReadingDockIdleMinutes ?? 120);
            });
            Apply("repositoryHealth", force, () =>
            {
                RepositoryHealthSettings rh = s.RepositoryHealth ?? new RepositoryHealthSettings();
                RepositoryHealthThresholds th = rh.Thresholds ?? new RepositoryHealthThresholds();
                HealthFields["intervalMinutes"].Value = Num(rh.IntervalMinutes);
                HealthFields["maxConcurrency"].Value = Num(rh.MaxConcurrency);
                HealthFields["dependencyMaxAgeHours"].Value = Num(rh.DependencyMaxAgeHours);
                HealthFields["dependencyCommandTimeoutSeconds"].Value = Num(rh.DependencyCommandTimeoutSeconds);
                HealthFields["staleBranchDays"].Value = Num(rh.StaleBranchDays);
                HealthFields["missionWindowDays"].Value = Num(rh.MissionWindowDays);
                HealthFields["thresholds.behindWarn"].Value = Num(th.BehindWarn);
                HealthFields["thresholds.behindFail"].Value = Num(th.BehindFail);
                HealthFields["thresholds.staleBranchWarn"].Value = Num(th.StaleBranchWarn);
                HealthFields["thresholds.staleBranchFail"].Value = Num(th.StaleBranchFail);
                HealthFields["thresholds.missionFailureWarn"].Value = Num(th.MissionFailureWarn);
                HealthFields["thresholds.missionFailureFail"].Value = Num(th.MissionFailureFail);
                FetchBeforeEvaluate.SetValue(rh.FetchBeforeEvaluate, false);
                foreach (KeyValuePair<VesselHealthCriterionEnum, ToggleField> c in Criteria) c.Value.SetValue(rh.ScoredCriteria.Contains(c.Key), false);
            });
            Apply("import", force, () =>
            {
                VesselImportSettings imp = s.Import ?? new VesselImportSettings();
                AllowedRoots.Value = String.Join("\n", imp.AllowedRoots ?? new List<string>());
                ExcludedNames.Value = String.Join("\n", imp.ExcludedDirectoryNames ?? new List<string>());
                ImportMaxDepth.Value = Num(imp.MaxDepth);
                ImportInlineLimit.Value = Num(imp.InlineBatchLimit);
                ImportCategorization.Value = Num(imp.CategorizationTimeoutMinutes);
            });
            Apply("fleetActions", force, () =>
            {
                FleetActionSettings fa = s.FleetActions ?? new FleetActionSettings();
                FleetMaxConcurrency.Value = Num(fa.MaxConcurrency);
                FleetDefaultTimeout.Value = Num(fa.DefaultTimeoutSeconds);
                FleetMaxOutput.Value = Num(fa.MaxOutputBytes);
                FleetRetention.Value = Num(fa.RunRetentionDays);
            });
            Apply("usageCapture", force, () =>
            {
                UsageCaptureSettings usage = s.UsageCapture ?? new UsageCaptureSettings();
                _UsageEnabled.SetValue(usage.Enabled?.ToString().ToLowerInvariant() ?? "inherit");
                _UsagePty.SetValue(usage.AllowPtyFallback?.ToString().ToLowerInvariant() ?? "inherit");
                _UsageInterval.Value = Num(usage.MinimumIntervalSeconds);
                _UsageTimeout.Value = Num(usage.ProbeTimeoutSeconds);
                _UsageConcurrency.Value = Num(usage.MaximumConcurrentProbes);
                _UsageHostConcurrency.Value = Num(usage.MaximumConcurrentProbesPerHost);
                _UsageBackoff.Value = Num(usage.MaximumBackoffSeconds);
            });
            Apply("usageSelection", force, () =>
            {
                UsageSelectionSettings selection = s.UsageSelection ?? new UsageSelectionSettings();
                _SelectionMode.Options = SelectionModeOptions(s.UsageSelectionCapabilities?.EnforcementAvailable != false || selection.Mode == UsageSelectionModeEnum.Enforce);
                _SelectionMode.SetValue(selection.Mode.ToString());
                _SelectionStrategy.SetValue(selection.Strategy.ToString());
                _SelectionUnknown.SetValue(selection.UnknownUsageBehavior.ToString());
                _SelectionReserve.Value = Dec(selection.ReservePercent);
                _SelectionComfortable.Value = Dec(selection.ComfortableHeadroomPercent);
                _SelectionPerAttempt.Value = Dec(selection.PerAttemptReservationPercent);
                _SelectionFreshness.Value = Num(selection.MaximumFreshnessSeconds);
                _SelectionUnknownRetry.Value = Num(selection.UnknownRetrySeconds);
                _SelectionCooldown.Value = Num(selection.ProviderCooldownSeconds);
                _SelectionSettlementLag.Value = Num(selection.SettlementLagSeconds);
                _SelectionMaxUnsettled.Value = Num(selection.MaximumUnsettledSeconds);
                _SelectionRetention.Value = Num(selection.DecisionRetentionDays);
                _SelectionMaxCandidates.Value = Num(selection.MaximumCandidates);
                _SelectionApiKeyWindow.Value = Num(selection.ApiKeyWindowHours);
                UpdateSelectionNote();
            });
            Apply("runtimeLogins", force, () =>
            {
                RuntimeLoginSettings logins = s.RuntimeLogins ?? new RuntimeLoginSettings();
                RuntimeLoginLaunchSettings launch = logins.Launch ?? new RuntimeLoginLaunchSettings();
                _LoginVerification.SetValue(Flag(logins.VerificationEnabled));
                _LoginVerifyInterval.Value = Num(logins.VerifyIntervalMinutes);
                _LoginProbeTimeout.Value = Num(logins.ProbeTimeoutSeconds);
                _LoginExpiryWarning.Value = Num(logins.ExpiryWarningDays);
                _LoginUsageRefresh.Value = Num(logins.UsageRefreshMinutes);
                _LoginRenewal.SetValue(Flag(logins.RenewalEnabled));
                _LoginRenewalLead.Value = Num(logins.RenewalLeadMinutes);
                _LoginIdentity.SetValue(logins.IdentityDisplay.ToString());
                _LoginAdmiralTerminal.SetValue(Flag(logins.AdmiralOpensSignInTerminal));
                _LoginManagedRoot.Value = logins.ManagedRoot;
                _LoginKeyFile.Value = launch.ApiKeyFileName;
                _LoginKeyBytes.Value = Num(launch.MaxApiKeyFileBytes);
                _LoginGeminiFile.SetValue(Flag(launch.GeminiForceFileStorage));
                _LoginKeyVariables.Value = String.Join("\n", (launch.ApiKeyVariables ?? new Dictionary<AgentRuntimeEnum, string>())
                    .OrderBy(kvp => kvp.Key.ToString(), StringComparer.Ordinal).Select(kvp => kvp.Key + "=" + kvp.Value));
                _LoginInherited.Value = String.Join("\n", launch.InheritedCredentialVariables ?? new List<string>());
                _LoginAgyMinimum.Value = logins.AntigravityMinimumVersion;
                _LoginAgyTimeout.Value = Num(logins.AntigravityProbeTimeoutSeconds);
                _LoginAgyKnown.Value = String.Join("\n", logins.AntigravityKnownGoodVersions ?? new List<string>());
            });
            Apply("retention", force, () =>
            {
                RetentionSettings r = s.Retention ?? new RetentionSettings();
                RetentionAskArchive.Value = Num(r.ConversationArchiveAfterDays);
                RetentionAskDelete.Value = Num(r.ConversationDeleteAfterDays);
                RetentionJobs.Value = Num(r.JobRetentionDays);
                RetentionImports.Value = Num(r.ImportBatchRetentionDays);
                RetentionCliPermissions.Value = Num(r.CliPermissionRequestRetentionDays);
                RetentionWakes.Value = Num(r.WakeRetentionDays);
                RetentionFires.Value = Num(r.TriggerFireRetentionDays);
                RetentionInbox.Value = Num(r.InboxItemRetentionDays);
                RetentionDeliveries.Value = Num(r.NotificationDeliveryRetentionDays);
                RetentionReportArchive.Value = Num(r.ReportArchiveAfterDays);
                RetentionReportDelete.Value = Num(r.ReportDeleteAfterDays);
            });
            Apply("blackBox", force, () =>
            {
                BlackBoxRetentionSettings r = s.BlackBox?.Retention ?? new BlackBoxRetentionSettings();
                BlackBoxRetentionDays.Value = Num(r.RetentionDays);
                BlackBoxResolvedRetentionDays.Value = Num(r.ResolvedRetentionDays);
                BlackBoxMaxEntriesPerVessel.Value = Num(r.MaxEntriesPerVessel);
                BlackBoxMaxTotalMegabytes.Value = Num((int)Math.Min(Int32.MaxValue, r.MaxTotalBytes / (1024L * 1024L)));
                BlackBoxGcInterval.Value = Num(r.GcIntervalMinutes);
                BlackBoxKeepLatest.SetValue(r.KeepLatestPerMission, false);
                BlackBoxDeleteWithMission.SetValue(r.DeleteWithMission, false);
                BlackBoxDeleteWithVessel.SetValue(r.DeleteWithVessel, false);
            });
            Apply("ask", force, () =>
            {
                ExecutiveSettings a = s.Executives ?? new ExecutiveSettings();
                AskReportResults.SetValue(a.ReportResultsOnCompletion, false);
                AskNarrateMilestones.SetValue(a.NarrateMilestones, false);
                AskHistoryTurns.Value = Num(a.HistoryTurns);
                AskTrackerInterval.Value = Num(a.TrackerIntervalSeconds);
                AskNarrationTimeout.Value = Num(a.NarrationTimeoutSeconds);
                AskTurnTimeout.Value = Num(a.TurnTimeoutMinutes);
                AskCaptains.SetItems(a.CaptainPriorities.Where(p => p != null).Select(EmployeePriorityEditor.Copy).ToList());
                AskCaptainsExhaustion.SetValue(a.PriorityExhaustion.ToString());
                AskCaptainsWarning.Text = s.ExecutiveCaptainsWarning == null ? "" : Context.Loc.T("No active captain matches this list, so conversations and disputes wait. Add a captain that matches, or change the list.");
                EmployeePriorityEditor.LoadNames(Context, AskCaptains.Items, _AskCaptainNames);
            });
            Apply("verification", force, () =>
            {
                TierRateSettings minimum = (s.Verification ?? new VerificationSettings()).MinDetectionRate;
                MinimumEconomy.Value = PercentOf(minimum.Economy);
                MinimumStandard.Value = PercentOf(minimum.Standard);
                MinimumPremium.Value = PercentOf(minimum.Premium);
            });
            Apply("weathertop", force, () =>
            {
                WeathertopSettings w = s.Weathertop ?? new WeathertopSettings();
                WeathertopEnabled.SetValue(w.Enabled, false);
                WeathertopBaseUrl.Value = w.BaseUrl;
                WeathertopRefreshMinutes.Value = Num(w.RefreshIntervalMinutes);
                WeathertopTimeoutSeconds.Value = Num(w.RequestTimeoutSeconds);
            });
            Apply("permissions", force, () =>
            {
                CliPermissionSettings p = s.Permissions ?? new CliPermissionSettings();
                PermissionsTurnDefault.SetValue(CliPermissionPolicyChoice.ValueOf(p.TurnDefaultPolicy));
                PermissionsMissionDefault.SetValue(CliPermissionPolicyChoice.ValueOf(p.MissionDefaultPolicy));
                PermissionsParkSeconds.Value = Num(p.PromptParkSeconds);
                PermissionsOwnerApproval.SetValue(p.AllowOwnerApproval, false);
            });
            Apply("remoteControl", force, () =>
            {
                RemoteControlSettings rc = s.RemoteControl ?? new RemoteControlSettings();
                _SuppressRemoteConfirm = true;
                RemoteEnabled.SetValue(rc.Enabled, false);
                _SuppressRemoteConfirm = false;
                TunnelUrl.Value = rc.TunnelUrl ?? "";
                InstanceId.Value = rc.InstanceId ?? "";
                EnrollmentToken.Value = rc.EnrollmentToken ?? "";
                ProxyPassword.Value = rc.Password ?? "";
                ConnectTimeout.Value = Num(rc.ConnectTimeoutSeconds);
                TunnelHeartbeat.Value = Num(rc.HeartbeatIntervalSeconds);
                ReconnectBase.Value = Num(rc.ReconnectBaseDelaySeconds);
                ReconnectMax.Value = Num(rc.ReconnectMaxDelaySeconds);
                AllowInvalidCertificates.SetValue(rc.AllowInvalidCertificates, false);
            });
            UpdateValues();
        }

        private void Apply(string key, ServerSettingsGroup? force, Action apply)
        {
            ServerSettingsGroup group = _Groups[key];
            if (!ReferenceEquals(group, force) && group.IsDirty && _Loaded) return;
            apply();
            group.MarkClean();
        }

        private static string Num(int? value)
        {
            return value.HasValue ? value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
        }

        private void UpdateCards()
        {
            HealthResult? h = Health;
            bool tunnelEnabled = Settings?.RemoteControl?.Enabled ?? h?.RemoteTunnel?.Enabled ?? false;
            string tunnelState = Context.Loc.T(ServerSettingsRules.TunnelLabel(tunnelEnabled, h?.RemoteTunnel?.State.ToString()));
            List<KpiCard> cards = new List<KpiCard>();
            cards.Add(new KpiCard("Health", h != null ? Context.Loc.T(ServerSettingsRules.HealthLabel(h.Status)) : Context.Loc.T("Loading..."),
                h != null && String.Equals(h.Status, "healthy", StringComparison.OrdinalIgnoreCase) ? (Func<Armada.Tui.Theming.ArmadaTheme, TUIKit.CellStyle>)(t => t.Success) : t => t.Warning,
                h != null ? Context.Loc.T("Checked: {{timestamp}}", LocalizationArgs.Of("timestamp", ScreenOps.DateTimeText(Context, h.Timestamp))) : ""));
            cards.Add(new KpiCard("Uptime", h?.Uptime ?? "-", null,
                h?.StartUtc != null ? Context.Loc.T("Started: {{timestamp}}", LocalizationArgs.Of("timestamp", ScreenOps.DateTimeText(Context, h.StartUtc))) : ""));
            bool live = Context.Events.IsLive;
            cards.Add(new KpiCard("Connection", (live ? "* " : "o ") + Context.Loc.T(live ? "Live (WebSocket)" : "Online (HTTP)"), live ? (Func<Armada.Tui.Theming.ArmadaTheme, TUIKit.CellStyle>)(t => t.Success) : t => t.Muted));
            cards.Add(new KpiCard("Remote Tunnel", tunnelState, null,
                !String.IsNullOrEmpty(h?.RemoteTunnel?.TunnelUrl) ? h!.RemoteTunnel!.TunnelUrl! : Context.Loc.T("No tunnel URL configured")));
            StatusCards.SetCards(cards);
        }

        private void UpdateValues()
        {
            HealthResult? h = Health;
            SettingsData? s = Settings;
            bool tunnelEnabled = s?.RemoteControl?.Enabled ?? h?.RemoteTunnel?.Enabled ?? false;
            SetValue("Version", h?.Version);
            SetValue("API URL", Context.Client.BaseUrl);
            SetValue("Admiral Port", h?.Ports != null && h.Ports.Admiral > 0 ? h.Ports.Admiral.ToString(System.Globalization.CultureInfo.InvariantCulture) : PortOf(Context.Client.BaseUrl));
            SetValue("MCP Port", h?.Ports != null && h.Ports.Mcp > 0 ? h.Ports.Mcp.ToString(System.Globalization.CultureInfo.InvariantCulture) : null);
            SetValue("WebSocket Port", null);
            SetValue("Tunnel State", Context.Loc.T(ServerSettingsRules.TunnelLabel(tunnelEnabled, h?.RemoteTunnel?.State.ToString())));
            SetValue("Tunnel Instance", h?.RemoteTunnel?.InstanceId);
            SetValue("Tunnel Latency", h?.RemoteTunnel?.LatencyMs != null ? Context.Loc.FormatNumber(h.RemoteTunnel.LatencyMs.Value) + " ms" : null);
            SetValue("Tunnel Last Heartbeat", h?.RemoteTunnel?.LastHeartbeatUtc != null ? ScreenOps.DateTimeText(Context, h.RemoteTunnel.LastHeartbeatUtc) : null);
            SetValue("Tunnel Status", RemoteEnabled.Value ? Context.Loc.T(ServerSettingsRules.TunnelLabel(true, h?.RemoteTunnel?.State.ToString())) : Context.Loc.T("Disabled"));
            Values["Tunnel Error"].Text = h?.RemoteTunnel?.LastError ?? "";
            SetValue("Data Directory", s?.DataDirectory);
            SetValue("Database Path", s?.DatabasePath);
            SetValue("Log Directory", s?.LogDirectory);
            SetValue("Docks Directory", s?.DocksDirectory);
            SetValue("Repos Directory", s?.ReposDirectory);
            int mcpPort = h?.Ports?.Mcp ?? 0;
            if (mcpPort <= 0) mcpPort = s?.McpPort ?? 7891;
            foreach (string client in ServerMcpSnippets.Clients) Values["mcp." + client + ".http"].Text = ServerMcpSnippets.Http(client, mcpPort);
        }

        private void SetValue(string label, string? value)
        {
            if (Values.TryGetValue(label, out ServerTextField? field)) field.Text = String.IsNullOrEmpty(value) ? "-" : value!;
        }

        private static string? PortOf(string url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ? uri.Port.ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
        }

        private void UpdateActionButtons()
        {
            bool proxy = ProxyMode;
            _ProxyNote.Text = proxy ? "Setup, shutdown, and factory reset are local-only server actions and are disabled when this dashboard is opened through Armada.Proxy." : "";
            if (_BackupButton != null)
            {
                _BackupButton.Enabled = !_BackupLoading;
                _BackupButton.Label = _BackupLoading ? "Backing up..." : "Backup Now";
            }

            if (_RestoreButton != null) _RestoreButton.Enabled = !proxy;
            if (_SetupButton != null) _SetupButton.Enabled = !proxy;
            if (_RestartButton != null) _RestartButton.Enabled = !proxy;
            if (_RebuildButton != null) _RebuildButton.Enabled = !proxy;
            if (_StopButton != null) _StopButton.Enabled = !proxy;
            if (_ResetButton != null) _ResetButton.Enabled = !proxy;
            if (_BuildLogButton != null) _BuildLogButton.Visible = Rebuild != null && Rebuild.Status != null;
            if (_RollbackButton != null)
            {
                _RollbackButton.Visible = Rebuild != null && Rebuild.Status == ServerRebuildStatusEnum.Succeeded && !String.IsNullOrEmpty(Rebuild.PreviousSlot);
                _RollbackButton.Enabled = !proxy;
            }

            BranchPicker.CanFocus = !proxy;
            BuildRef.CanFocus = !proxy;
        }

        private void LoadBranches()
        {
            string self = Settings?.SelfVesselId ?? "";
            if (!IsAdmin || String.Equals(self, _BranchesFor ?? "", StringComparison.Ordinal)) return;
            _BranchesFor = self;
            List<SelectOption<string>> head = new List<SelectOption<string>> { new SelectOption<string>("", Context.Loc.T("current HEAD")) };
            if (self.Length == 0)
            {
                BranchPicker.Options = head;
                BranchPicker.SetValue("");
                return;
            }

            ScreenOps.Quiet(Context, () => Context.Client.Vessels.GetBranchesAsync(self), r =>
            {
                List<SelectOption<string>> options = new List<SelectOption<string>>(head);
                foreach (BranchInfo b in r?.Branches ?? new List<BranchInfo>())
                {
                    options.Add(new SelectOption<string>(b.Name, b.Name + (b.IsDefault ? Context.Loc.T(" (default)") : "")));
                }

                BranchPicker.Options = options;
                string? preferred = r?.DefaultBranch;
                if (String.IsNullOrEmpty(preferred)) preferred = r?.Branches?.FirstOrDefault(b => b.IsDefault)?.Name;
                if (!String.IsNullOrEmpty(preferred) && BuildRef.Value.Length == 0)
                {
                    BuildRef.Value = preferred!;
                    BranchPicker.SetValue(preferred);
                }
            });
        }

        private void SaveWith(ServerSettingsGroup group, Func<SettingsData> build, string successMessage, Action? after = null)
        {
            if (!group.Editable || group.Saving) return;
            if (group.RequireDirty && !group.IsDirty) return;
            if (!group.Validate()) return;
            SettingsData body;
            try
            {
                body = build();
            }
            catch (ArgumentException ex)
            {
                ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Failed: {{message}}", LocalizationArgs.Of("message", ex.Message));
                return;
            }

            group.Saving = true;
            group.SaveButton.Label = "Saving...";
            string originalLabel = group.SaveLabel;
            Task.Run(async () =>
            {
                SettingsData? updated = null;
                string? error = null;
                try
                {
                    updated = await Context.Client.Server.UpdateSettingsAsync(body).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    error = ex.Message;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    group.Saving = false;
                    group.SaveButton.Label = originalLabel;
                    if (error != null)
                    {
                        ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Failed: {{message}}", LocalizationArgs.Of("message", error));
                        return;
                    }

                    if (updated != null)
                    {
                        Settings = updated;
                        ApplySettings(updated, group);
                    }
                    else
                    {
                        group.MarkClean();
                    }

                    ApplyLocks();
                    LoadBranches();
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Success, successMessage);
                    after?.Invoke();
                });
            });
        }

        private int IntOf(InputField field)
        {
            return ServerSettingsRules.ParseInt(field.Value) ?? 0;
        }

        private static List<string> LinesOf(MultilineField field)
        {
            return field.Value.Replace("\r\n", "\n").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        }

        private void SaveServerConfig()
        {
            SaveWith(_Groups["server"], () =>
            {
                SettingsData d = new SettingsData();
                d.AdmiralPort = IntOf(AdmiralPort);
                d.McpPort = IntOf(McpPort);
                d.MaxCaptains = IntOf(MaxCaptains);
                return d;
            }, "Server configuration saved");
        }

        private void SaveRebuildSettings()
        {
            SaveWith(_Groups["rebuild"], () =>
            {
                SettingsData d = new SettingsData();
                d.SelfVesselId = SelfVessel.Value ?? "";
                d.RebuildSlotRetentionCount = IntOf(SlotRetention);
                return d;
            }, "Rebuild settings saved");
        }

        private void SaveAgentSettings()
        {
            SaveWith(_Groups["agent"], () =>
            {
                SettingsData d = new SettingsData();
                d.HeartbeatIntervalSeconds = IntOf(HeartbeatInterval);
                d.StallThresholdMinutes = IntOf(StallThreshold);
                d.StageCheckTimeoutMinutes = IntOf(StageCheckTimeout);
                d.LandingMode = Enum.TryParse<LandingModeEnum>(DefaultLandingMode.Value ?? "", out LandingModeEnum landingMode) ? landingMode : (LandingModeEnum?)null;
                d.RequireHarborForLaunch = RequireHarborForLaunch.Visible ? RequireHarborForLaunch.Value : (bool?)null;
                d.BlockDependentsOfFailedStages = BlockDependentsOfFailedStages.Visible ? BlockDependentsOfFailedStages.Value : (bool?)null;
                d.OutputRepairNormalizerCaptainId = OutputRepairNormalizer.Visible ? (OutputRepairNormalizer.Value ?? "").Trim() : null;
                return d;
            }, "Agent settings saved");
        }

        private void SaveConversationSettings()
        {
            SaveWith(_Groups["conversations"], () =>
            {
                SettingsData d = new SettingsData();
                d.Conversations = new Armada.Core.Settings.ConversationSettings { ReadingDockIdleMinutes = IntOf(ReadingDockIdle) };
                return d;
            }, "Conversation settings saved");
        }

        private void SaveRepositoryHealth()
        {
            SaveWith(_Groups["repositoryHealth"], () =>
            {
                RepositoryHealthSettings rh = new RepositoryHealthSettings();
                rh.IntervalMinutes = IntOf(HealthFields["intervalMinutes"]);
                rh.MaxConcurrency = IntOf(HealthFields["maxConcurrency"]);
                rh.DependencyMaxAgeHours = IntOf(HealthFields["dependencyMaxAgeHours"]);
                rh.DependencyCommandTimeoutSeconds = IntOf(HealthFields["dependencyCommandTimeoutSeconds"]);
                rh.StaleBranchDays = IntOf(HealthFields["staleBranchDays"]);
                rh.MissionWindowDays = IntOf(HealthFields["missionWindowDays"]);
                rh.FetchBeforeEvaluate = FetchBeforeEvaluate.Value;
                rh.ScoredCriteria = _AllCriteria.Where(c => Criteria[c].Value).ToList();
                RepositoryHealthThresholds th = new RepositoryHealthThresholds();
                th.BehindWarn = IntOf(HealthFields["thresholds.behindWarn"]);
                th.BehindFail = IntOf(HealthFields["thresholds.behindFail"]);
                th.StaleBranchWarn = IntOf(HealthFields["thresholds.staleBranchWarn"]);
                th.StaleBranchFail = IntOf(HealthFields["thresholds.staleBranchFail"]);
                th.MissionFailureWarn = IntOf(HealthFields["thresholds.missionFailureWarn"]);
                th.MissionFailureFail = IntOf(HealthFields["thresholds.missionFailureFail"]);
                rh.Thresholds = th;
                SettingsData d = new SettingsData();
                d.RepositoryHealth = rh;
                return d;
            }, "Repository health settings saved. They apply immediately.");
        }

        private void SaveImport()
        {
            SaveWith(_Groups["import"], () =>
            {
                VesselImportSettings imp = new VesselImportSettings();
                imp.AllowedRoots = LinesOf(AllowedRoots);
                imp.ExcludedDirectoryNames = LinesOf(ExcludedNames);
                imp.MaxDepth = IntOf(ImportMaxDepth);
                imp.InlineBatchLimit = IntOf(ImportInlineLimit);
                imp.CategorizationTimeoutMinutes = IntOf(ImportCategorization);
                SettingsData d = new SettingsData();
                d.Import = imp;
                return d;
            }, "Import settings saved and applied.");
        }

        private void SaveFleetActions()
        {
            SaveWith(_Groups["fleetActions"], () =>
            {
                FleetActionSettings fa = new FleetActionSettings();
                fa.MaxConcurrency = IntOf(FleetMaxConcurrency);
                fa.DefaultTimeoutSeconds = IntOf(FleetDefaultTimeout);
                fa.MaxOutputBytes = IntOf(FleetMaxOutput);
                fa.RunRetentionDays = IntOf(FleetRetention);
                SettingsData d = new SettingsData();
                d.FleetActions = fa;
                return d;
            }, "Fleet action settings saved and applied.");
        }

        private void SaveRetention()
        {
            SaveWith(_Groups["retention"], () =>
            {
                RetentionSettings r = new RetentionSettings();
                r.ConversationArchiveAfterDays = IntOf(RetentionAskArchive);
                r.ConversationDeleteAfterDays = IntOf(RetentionAskDelete);
                r.JobRetentionDays = IntOf(RetentionJobs);
                r.ImportBatchRetentionDays = IntOf(RetentionImports);
                r.CliPermissionRequestRetentionDays = IntOf(RetentionCliPermissions);
                r.WakeRetentionDays = IntOf(RetentionWakes);
                r.TriggerFireRetentionDays = IntOf(RetentionFires);
                r.InboxItemRetentionDays = IntOf(RetentionInbox);
                r.NotificationDeliveryRetentionDays = IntOf(RetentionDeliveries);
                r.ReportArchiveAfterDays = IntOf(RetentionReportArchive);
                r.ReportDeleteAfterDays = IntOf(RetentionReportDelete);
                r.AgentAuditRetentionDays = Settings?.Retention?.AgentAuditRetentionDays ?? r.AgentAuditRetentionDays;
                SettingsData d = new SettingsData();
                d.Retention = r;
                return d;
            }, "Retention settings saved and applied.");
        }

        private void SaveBlackBoxRetention()
        {
            SaveWith(_Groups["blackBox"], () =>
            {
                // The black box object is saved whole: start from the loaded settings (storage secrets come back masked and
                // the server keeps the stored ones) and change only the retention fields edited here.
                BlackBoxSettings? loaded = Settings?.BlackBox;
                if (loaded == null) throw new ArgumentException(Context.Loc.T("The server did not report black box settings."));
                BlackBoxSettings b = new BlackBoxSettings();
                b.CopyFrom(loaded);
                BlackBoxRetentionSettings r = loaded.Retention.Clone();
                r.RetentionDays = IntOf(BlackBoxRetentionDays);
                r.ResolvedRetentionDays = IntOf(BlackBoxResolvedRetentionDays);
                r.MaxEntriesPerVessel = IntOf(BlackBoxMaxEntriesPerVessel);
                r.MaxTotalBytes = (long)IntOf(BlackBoxMaxTotalMegabytes) * 1024L * 1024L;
                r.GcIntervalMinutes = IntOf(BlackBoxGcInterval);
                r.KeepLatestPerMission = BlackBoxKeepLatest.Value;
                r.DeleteWithMission = BlackBoxDeleteWithMission.Value;
                r.DeleteWithVessel = BlackBoxDeleteWithVessel.Value;
                b.Retention = r;
                SettingsData d = new SettingsData();
                d.BlackBox = b;
                return d;
            }, "Black box retention saved and applied.");
        }

        private void SaveAsk()
        {
            SaveWith(_Groups["ask"], () =>
            {
                ExecutiveSettings a = new ExecutiveSettings();
                a.ReportResultsOnCompletion = AskReportResults.Value;
                a.NarrateMilestones = AskNarrateMilestones.Value;
                a.HistoryTurns = IntOf(AskHistoryTurns);
                a.TrackerIntervalSeconds = IntOf(AskTrackerInterval);
                a.NarrationTimeoutSeconds = IntOf(AskNarrationTimeout);
                a.TurnTimeoutMinutes = IntOf(AskTurnTimeout);
                a.ResumeSessions = Settings?.Executives?.ResumeSessions ?? a.ResumeSessions;
                a.CaptainPriorities = AskCaptains.Items.Select(EmployeePriorityEditor.Copy).ToList();
                a.PriorityExhaustion = Enum.TryParse(AskCaptainsExhaustion.Value, out EmployeePriorityExhaustionEnum exhaustion) ? exhaustion : a.PriorityExhaustion;
                SettingsData d = new SettingsData();
                d.Executives = a;
                return d;
            }, "Executive settings saved and applied.");
        }

        private void SaveWeathertop()
        {
            SaveWith(_Groups["weathertop"], () =>
            {
                WeathertopSettings w = new WeathertopSettings();
                w.Enabled = WeathertopEnabled.Value;
                w.BaseUrl = WeathertopBaseUrl.Value;
                w.RefreshIntervalMinutes = IntOf(WeathertopRefreshMinutes);
                w.RequestTimeoutSeconds = IntOf(WeathertopTimeoutSeconds);
                SettingsData d = new SettingsData();
                d.Weathertop = w;
                return d;
            }, "Weathertop settings saved and applied.", LoadWeathertopStatus);
        }

        private void SavePermissions()
        {
            SaveWith(_Groups["permissions"], () =>
            {
                CliPermissionSettings p = new CliPermissionSettings();
                p.TurnDefaultPolicy = CliPermissionPolicyChoice.Parse(PermissionsTurnDefault.Value) ?? p.TurnDefaultPolicy;
                p.MissionDefaultPolicy = CliPermissionPolicyChoice.Parse(PermissionsMissionDefault.Value) ?? p.MissionDefaultPolicy;
                p.AllowOwnerApproval = PermissionsOwnerApproval.Value;
                p.PromptParkSeconds = IntOf(PermissionsParkSeconds);
                SettingsData d = new SettingsData();
                d.Permissions = p;
                return d;
            }, "CLI tool permission settings saved.");
        }

        private void SaveRemoteControl()
        {
            SaveWith(_Groups["remoteControl"], () =>
            {
                RemoteControlSettings rc = new RemoteControlSettings();
                rc.Enabled = RemoteEnabled.Value;
                rc.TunnelUrl = TunnelUrl.Value.Trim().Length > 0 ? TunnelUrl.Value.Trim() : null;
                rc.InstanceId = InstanceId.Value.Trim().Length > 0 ? InstanceId.Value.Trim() : null;
                rc.EnrollmentToken = EnrollmentToken.Value.Length > 0 ? EnrollmentToken.Value : null;
                rc.Password = ProxyPassword.Value.Length > 0 ? ProxyPassword.Value : null;
                rc.ConnectTimeoutSeconds = IntOf(ConnectTimeout);
                rc.HeartbeatIntervalSeconds = IntOf(TunnelHeartbeat);
                rc.ReconnectBaseDelaySeconds = IntOf(ReconnectBase);
                rc.ReconnectMaxDelaySeconds = IntOf(ReconnectMax);
                rc.AllowInvalidCertificates = AllowInvalidCertificates.Value;
                SettingsData d = new SettingsData();
                d.RemoteControl = rc;
                return d;
            }, "Remote control settings saved", () =>
            {
                ScreenOps.Quiet(Context, () => Context.Client.Status.GetHealthAsync(), h =>
                {
                    if (h != null) Health = h;
                    UpdateValues();
                });
            });
        }

        private void DiscardGroup(string key)
        {
            ServerSettingsGroup group = _Groups[key];
            if (Settings == null) return;
            ApplySettings(Settings, group);
        }

        private void OnRemoteEnabledChanged(bool enabled)
        {
            if (_SuppressRemoteConfirm || !enabled) return;
            _SuppressRemoteConfirm = true;
            RemoteEnabled.SetValue(false, false);
            _SuppressRemoteConfirm = false;
            Context.Confirm("Enable Remote Tunnel", Context.Loc.T("Enabling remote tunnel will enable remote connectivity to this Armada instance. Are you sure?"), () =>
            {
                _SuppressRemoteConfirm = true;
                RemoteEnabled.SetValue(true, false);
                _SuppressRemoteConfirm = false;
                UpdateValues();
            });
        }

        private void HealthCheck()
        {
            ScreenOps.Run(Context, () => Context.Client.Status.GetHealthAsync(), h =>
            {
                if (h == null) return;
                Health = h;
                UpdateValues();
                ScreenOps.Toast(Context, NotificationSeverityEnum.Info, "Health: {{status}} | Uptime: {{uptime}}",
                    LocalizationArgs.Of("status", Context.Loc.T(ServerSettingsRules.HealthLabel(h.Status)), "uptime", h.Uptime ?? "-"));
            }, "Health check failed");
        }

        private void OpenSetupWizard()
        {
            if (ProxyMode) return;
            Context.Navigate("/setup");
        }

        private void Backup()
        {
            if (!IsAdmin || _BackupLoading) return;
            _BackupLoading = true;
            Task.Run(async () =>
            {
                BackupFile? file = null;
                string? error = null;
                try
                {
                    file = await Context.Client.Server.DownloadBackupAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    _BackupLoading = false;
                    if (file == null)
                    {
                        ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Backup failed: {{message}}", LocalizationArgs.Of("message", error ?? Context.Loc.T("Unknown error")));
                        return;
                    }

                    BackupFile downloaded = file;
                    PathPrompt.AskSave(Context, "Backup Now", downloaded.FileName, path =>
                    {
                        try
                        {
                            string saved = Context.External.SaveFile(path, downloaded.Content);
                            ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Backup saved to {{path}}", LocalizationArgs.Of("path", saved));
                        }
                        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                        {
                            ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Backup failed: {{message}}", LocalizationArgs.Of("message", ex.Message));
                        }
                    });
                });
            });
        }

        private void Restore()
        {
            if (!IsAdmin || ProxyMode) return;
            PathPrompt.AskOpen(Context, "Restore from Backup", "Restore the database from a backup ZIP file", path =>
            {
                string name = Path.GetFileName(path);
                Context.Confirm("Restore from Backup", Context.Loc.T("Restore the database from {{file}}? The current database is replaced. Server restart recommended afterward.", LocalizationArgs.Of("file", name)), () =>
                {
                    byte[] content;
                    try
                    {
                        content = Context.External.LoadFile(path);
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                    {
                        ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Restore failed: {{message}}", LocalizationArgs.Of("message", ex.Message));
                        return;
                    }

                    Task.Run(async () =>
                    {
                        string? error = null;
                        try
                        {
                            await Context.Client.Server.RestoreBackupAsync(content, name).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            error = ex.Message;
                        }

                        Context.Dispatcher.Post(() =>
                        {
                            if (error != null)
                            {
                                ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Restore failed: {{message}}", LocalizationArgs.Of("message", error));
                                return;
                            }

                            ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Restore completed successfully. Server restart recommended.");
                            LoadData();
                        });
                    });
                }, "Restore");
            });
        }

        private void StopServer()
        {
            if (!IsAdmin || ProxyMode) return;
            Context.Confirm("Stop Server", Context.Loc.T("Stop the Admiral server? This will shut down everything."), () =>
            {
                ScreenOps.RunVoid(Context, () => Context.Client.Server.StopAsync(), () =>
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, "Server shutting down..."), "Failed");
            }, "Stop Server");
        }

        private void RestartServer()
        {
            if (!IsAdmin || ProxyMode) return;
            Context.Confirm("Restart Server", Context.Loc.T("Restart the Admiral server? A replacement process starts and this instance shuts down; the dashboard will be briefly unavailable while it comes back up."), () =>
            {
                ScreenOps.RunVoid(Context, () => Context.Client.Server.RestartAsync(), () =>
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, "Server restarting... the dashboard will reconnect shortly."), "Failed");
            }, "Restart Server");
        }

        private void FactoryReset()
        {
            if (!IsAdmin || ProxyMode) return;
            ConfirmDialog dialog = Context.Confirm("Factory Reset", Context.Loc.T("WARNING: Factory reset will delete ALL data including the database, logs, docks, and repos. Settings will be preserved. This cannot be undone. Continue?"), () =>
            {
                ScreenOps.RunVoid(Context, () => Context.Client.Server.ResetAsync(), () =>
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Factory reset complete"), "Factory reset failed");
            }, "Factory Reset");
            dialog.Destructive = true;
        }

        private void RebuildServer()
        {
            if (!IsAdmin || ProxyMode) return;
            string trimmed = BuildRef.Value.Trim();
            string refLabel = trimmed.Length > 0 ? trimmed : Context.Loc.T("current HEAD");
            Context.Confirm("Rebuild Armada", Context.Loc.T("Rebuild the Admiral from source at {{ref}}? The new build is published into a fresh slot while this instance keeps running; on success the database is backed up and the server cuts over to the new build. A failed build will not disturb the running server.", LocalizationArgs.Of("ref", refLabel)), () =>
            {
                RebuildRequest request = new RebuildRequest();
                if (trimmed.Length > 0) request.Ref = trimmed;
                Task.Run(async () =>
                {
                    RebuildStatus? started = null;
                    string? error = null;
                    try
                    {
                        started = await Context.Client.Server.RebuildAsync(request).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        error = ex.Message;
                    }

                    Context.Dispatcher.Post(() =>
                    {
                        if (started == null)
                        {
                            ScreenOps.Toast(Context, NotificationSeverityEnum.Error, "Rebuild failed to start: {{message}}", LocalizationArgs.Of("message", error ?? Context.Loc.T("Unknown error")));
                            return;
                        }

                        Rebuild = started;
                        OpenBuildLog();
                        ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, "Rebuild started; building slot {{slot}}...",
                            LocalizationArgs.Of("slot", String.IsNullOrEmpty(started.Slot) ? Context.Loc.T("(pending)") : started.Slot));
                        StartPolling();
                    });
                });
            }, "Rebuild Armada");
        }

        private void OpenBuildLog()
        {
            if (_RebuildLog == null)
            {
                _RebuildLog = new LogViewer();
                _RebuildLog.Follow = true;
            }

            UpdateLog();
            if (_RebuildModal != null && !_RebuildModal.IsClosed) return;
            LogViewer log = _RebuildLog;
            ViewerModal modal = new ViewerModal(RebuildTitle(), log, Context.Loc, Context.Theme.Current);
            modal.CopyRequested += (s, e) => Context.Clipboard.Copy(log.PlainText, "Build log");
            Context.Modals.Show(modal);
            _RebuildModal = modal;
            if (!RebuildPolling && Rebuild != null && !ServerSettingsRules.RebuildDone(Rebuild.Status)) StartPolling();
            else if (!RebuildPolling) RefreshRebuildOnce();
        }

        private string RebuildTitle()
        {
            string slot = Rebuild != null && !String.IsNullOrEmpty(Rebuild.Slot) ? " - " + Rebuild.Slot : "";
            return Context.Loc.T("Rebuild Armada{{slot}}", LocalizationArgs.Of("slot", slot));
        }

        private void UpdateLog()
        {
            if (_RebuildLog == null) return;
            string text = Rebuild?.Log ?? "";
            if (Rebuild != null && ServerSettingsRules.RebuildDone(Rebuild.Status)) text += (text.Length > 0 && !text.EndsWith("\n") ? "\n" : "") + "[" + Context.Loc.T(Rebuild.Status.ToString() ?? "") + "]" + (String.IsNullOrEmpty(Rebuild.Error) ? "" : " " + Rebuild.Error);
            _RebuildLog.SetText(text);
        }

        private void RefreshRebuildOnce()
        {
            ScreenOps.Quiet(Context, () => Context.Client.Server.GetRebuildStatusAsync(), s =>
            {
                if (s == null) return;
                Rebuild = s;
                UpdateLog();
            });
        }

        private void StartPolling()
        {
            StopPolling();
            CancellationTokenSource cts = new CancellationTokenSource();
            _PollCts = cts;
            RebuildPolling = true;
            int interval = _RebuildPollIntervalMs;
            Task.Run(async () =>
            {
                while (!cts.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(interval, cts.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    RebuildStatus? status = null;
                    try
                    {
                        status = await Context.Client.Server.GetRebuildStatusAsync(cts.Token).ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                        // The server may be down mid-cutover; keep the last log and stop.
                        status = null;
                    }

                    bool stop = status == null || ServerSettingsRules.RebuildDone(status.Status);
                    Context.Dispatcher.Post(() =>
                    {
                        if (cts.IsCancellationRequested) return;
                        if (status != null) Rebuild = status;
                        UpdateLog();
                        if (stop)
                        {
                            RebuildPolling = false;
                            if (ReferenceEquals(_PollCts, cts)) _PollCts = null;
                        }
                    });
                    if (stop) break;
                }
            });
        }

        private void StopPolling()
        {
            CancellationTokenSource? cts = _PollCts;
            _PollCts = null;
            RebuildPolling = false;
            if (cts != null)
            {
                try { cts.Cancel(); } catch (ObjectDisposedException) { }
            }
        }

        private void Rollback()
        {
            if (!IsAdmin || ProxyMode || Rebuild == null) return;
            string slot = !String.IsNullOrEmpty(Rebuild.PreviousSlot) ? Rebuild.PreviousSlot! : Context.Loc.T("previous slot");
            Context.Confirm("Roll Back Rebuild", Context.Loc.T("Roll back to the previous build ({{slot}})? If the last rebuild changed the database schema, the pre-rebuild backup is restored and any data written since the cutover is permanently lost. The server then restarts on the previous build.", LocalizationArgs.Of("slot", slot)), () =>
            {
                ScreenOps.Run(Context, () => Context.Client.Server.RollbackAsync(), s =>
                {
                    if (s != null) Rebuild = s;
                    string target = s != null && !String.IsNullOrEmpty(s.PreviousSlot) ? s.PreviousSlot! : Context.Loc.T("previous slot");
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, "Rolling back to {{slot}}; the dashboard will reconnect shortly.", LocalizationArgs.Of("slot", target));
                }, "Rollback failed");
            }, "Roll Back");
        }

        #endregion
    }
}
