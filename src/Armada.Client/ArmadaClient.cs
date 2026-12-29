namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Typed client for the Armada REST API. Calls are grouped into one sub-client per area (for example
    /// <c>client.Missions.GetAsync(id)</c>, <c>client.Fleets.ListAsync()</c>); each sub-client method mirrors one
    /// server-calling function in the web dashboard's <c>api/client.ts</c> and names it with
    /// <see cref="DashboardExportAttribute"/>. Requests are sent with the server's PascalCase JSON; non-success
    /// responses raise <see cref="ArmadaApiException"/>; a 401 also raises <see cref="Unauthorized"/> first.
    /// Thread-safe for concurrent requests. <see cref="SetToken"/> may be called at any time; requests already in
    /// flight keep the credential they started with.
    /// </summary>
    public sealed class ArmadaClient : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Connection options. Never null.
        /// </summary>
        public ArmadaClientOptions Options { get; }

        /// <summary>
        /// Base URL of the Admiral (no trailing slash).
        /// </summary>
        public string BaseUrl
        {
            get { return Options.BaseUrl; }
        }

        /// <summary>
        /// Raised before an <see cref="ArmadaApiException"/> is thrown for a 401 response (the dashboard's
        /// <c>setOnUnauthorized</c> hook). Raised on the thread that completed the request.
        /// </summary>
        public event EventHandler<ArmadaApiException>? Unauthorized;

        /// <summary>
        /// Raised after every completed request with the method, path, status code, and duration. Used for
        /// diagnostics; handlers must be cheap and must not throw.
        /// </summary>
        public event EventHandler<ArmadaRequestCompletedEventArgs>? RequestCompleted;

        /// <summary>
        /// Conversations with executives.
        /// </summary>
        public ConversationsClient Conversations { get; }

        /// <summary>
        /// The caller's folders for conversations.
        /// </summary>
        public ConversationFoldersClient ConversationFolders { get; }

        /// <summary>
        /// Auth API calls.
        /// </summary>
        public AuthClient Auth { get; }

        /// <summary>
        /// Fixture battery calls: list the packs, run packs against a captain and read a run (<c>/api/v1/battery</c>).
        /// </summary>
        public BatteryClient Battery { get; }

        /// <summary>
        /// Mission and voyage black box calls (<c>/api/v1/blackbox</c>, <c>/api/v1/missions/{id}/blackbox</c>, <c>/api/v1/voyages/{id}/blackbox</c>). Errors carry the black box code in <see cref="ArmadaApiException"/>: 404 BlackBoxNotFound, 409 BlackBoxDeleting, BlackBoxObjectCorrupt or BlackBoxConfirmationRequired, 410 BlackBoxObjectMissing, 503 BlackBoxStoreUnavailable or BlackBoxActionsUnavailable, 400 InvalidArgument or CollectionLimitExceeded.
        /// </summary>
        public BlackBoxClient BlackBox { get; }

        /// <summary>
        /// Black box prevention, forensics and operations API calls: overlap preview, vessel reservations, brief lint, configuration doctor, attempt diff, nearby successes, combined timeline, voyage cascade graph and recovery statistics.
        /// </summary>
        public BlackBoxInsightsClient BlackBoxInsights { get; }

        /// <summary>
        /// CaptainSelection API calls.
        /// </summary>
        public CaptainSelectionClient CaptainSelection { get; }

        /// <summary>
        /// Captains API calls.
        /// </summary>
        public CaptainsClient Captains { get; }

        /// <summary>
        /// CheckRuns API calls.
        /// </summary>
        public CheckRunsClient CheckRuns { get; }

        /// <summary>
        /// CLI tool permission calls: requests (<c>/api/v1/cli-permissions/requests</c>), rules (<c>/api/v1/cli-permissions/rules</c>), and the captain policy override.
        /// </summary>
        public CliPermissionsClient CliPermissions { get; }

        /// <summary>
        /// Mission tree, wait and concurrency report calls.
        /// </summary>
        public ConcurrencyClient Concurrency { get; }

        /// <summary>
        /// Credentials API calls.
        /// </summary>
        public CredentialsClient Credentials { get; }

        /// <summary>
        /// Deployments API calls.
        /// </summary>
        public DeploymentsClient Deployments { get; }

        /// <summary>
        /// Docks API calls.
        /// </summary>
        public DocksClient Docks { get; }

        /// <summary>
        /// Entities API calls.
        /// </summary>
        public EntitiesClient Entities { get; }

        /// <summary>
        /// Environments API calls.
        /// </summary>
        public EnvironmentsClient Environments { get; }

        /// <summary>
        /// Events API calls.
        /// </summary>
        public EventsClient Events { get; }

        /// <summary>
        /// FleetActions API calls.
        /// </summary>
        public FleetActionsClient FleetActions { get; }

        /// <summary>
        /// Fleets API calls.
        /// </summary>
        public FleetsClient Fleets { get; }

        /// <summary>
        /// Handoff artifact calls (<c>/api/v1/missions/{id}/handoff-artifacts</c>, <c>/api/v1/handoff-artifacts/{id}</c>).
        /// </summary>
        public HandoffArtifactsClient HandoffArtifacts { get; }

        /// <summary>
        /// Harbors API calls.
        /// </summary>
        public HarborsClient Harbors { get; }

        /// <summary>
        /// History API calls.
        /// </summary>
        public HistoryClient History { get; }

        /// <summary>
        /// Inbox API calls.
        /// </summary>
        public InboxClient Inbox { get; }

        /// <summary>
        /// Incidents API calls.
        /// </summary>
        public IncidentsClient Incidents { get; }

        /// <summary>
        /// Jobs API calls.
        /// </summary>
        public JobsClient Jobs { get; }

        /// <summary>
        /// Memories API calls.
        /// </summary>
        public MemoriesClient Memories { get; }

        /// <summary>
        /// MergeQueue API calls.
        /// </summary>
        public MergeQueueClient MergeQueue { get; }

        /// <summary>
        /// Missions API calls.
        /// </summary>
        public MissionsClient Missions { get; }

        /// <summary>
        /// Model alert calls (<c>/api/v1/model-alerts</c>): list and read scorecard alerts, evaluate now, read and replace the thresholds, apply a suggested action and ignore an alert. Alerts are advisory; nothing changes until an action is applied.
        /// </summary>
        public ModelAlertsClient ModelAlerts { get; }

        /// <summary>
        /// ModelEndpoints API calls.
        /// </summary>
        public ModelEndpointsClient ModelEndpoints { get; }

        /// <summary>
        /// Evaluate calls: start a probe-only Quick Evaluate of a captain or a model endpoint and read the runs it records (<c>/api/v1/model-probe-runs</c>).
        /// </summary>
        public ModelProbesClient ModelProbes { get; }

        /// <summary>
        /// Model profile calls (<c>/api/v1/model-profiles</c>): list and read the profiles of the models captains run, update their mutable parts, and mark revisions compatible. Profiles are advisory and change no routing.
        /// </summary>
        public ModelProfilesClient ModelProfiles { get; }

        /// <summary>
        /// Mux runtime endpoint API calls.
        /// </summary>
        public MuxEndpointsClient MuxEndpoints { get; }

        /// <summary>
        /// Runtime inventory calls (the runtimes installed on the Admiral host).
        /// </summary>
        public RuntimesClient Runtimes { get; }

        /// <summary>
        /// Objectives API calls.
        /// </summary>
        public ObjectivesClient Objectives { get; }

        /// <summary>
        /// Executives and the members of their offices.
        /// </summary>
        public ExecutivesClient Executives { get; }

        /// <summary>
        /// Employees: their definitions, duties, revisions and captain priorities.
        /// </summary>
        public EmployeesClient Employees { get; }

        /// <summary>
        /// Lineages: what one piece of work caused.
        /// </summary>
        public LineagesClient Lineages { get; }

        /// <summary>
        /// Insights: how an organization does, with the interval and the definition of every number.
        /// </summary>
        public InsightsClient Insights { get; }

        /// <summary>
        /// Guards: limits, which apply, and trips.
        /// </summary>
        public GuardsClient Guards { get; }

        /// <summary>
        /// Agent tasks: the work managers assigned to their direct reports.
        /// </summary>
        public AgentTasksClient AgentTasks { get; }

        /// <summary>
        /// Consults: questions employees asked each other.
        /// </summary>
        public ConsultsClient Consults { get; }

        /// <summary>
        /// Messages to employees and their threads.
        /// </summary>
        public MessagesClient Messages { get; }

        /// <summary>
        /// Escalations: questions employees cannot settle.
        /// </summary>
        public EscalationsClient Escalations { get; }

        /// <summary>
        /// Disputes over findings.
        /// </summary>
        public DisputesClient Disputes { get; }

        /// <summary>
        /// Findings.
        /// </summary>
        public FindingsClient Findings { get; }

        /// <summary>
        /// A2A management: peers, remote employees and employees offered as MCP tools.
        /// </summary>
        public A2AManagementClient A2AManagement { get; }

        /// <summary>
        /// Employee inboxes and desks.
        /// </summary>
        public EmployeeInboxClient EmployeeInbox { get; }

        /// <summary>
        /// Reports and briefs.
        /// </summary>
        public ReportsClient Reports { get; }

        /// <summary>
        /// Notification endpoints and their delivery log.
        /// </summary>
        public NotificationEndpointsClient NotificationEndpoints { get; }

        /// <summary>
        /// Standing orders: what an employee looks after and when it wakes.
        /// </summary>
        public StandingOrdersClient StandingOrders { get; }

        /// <summary>
        /// Wakes: one row per standing order and due instant, with its outcome.
        /// </summary>
        public WakesClient Wakes { get; }

        /// <summary>
        /// Freezes: placed, previewed and released.
        /// </summary>
        public FreezesClient Freezes { get; }

        /// <summary>
        /// Budgets: limits that people set on what work uses.
        /// </summary>
        public BudgetsClient Budgets { get; }

        /// <summary>
        /// Hiring: hires, previews and hire requests.
        /// </summary>
        public HiringClient Hiring { get; }

        /// <summary>
        /// Employee templates and the template library.
        /// </summary>
        public EmployeeTemplatesClient EmployeeTemplates { get; }

        /// <summary>
        /// The agent audit: what employees and peers did, for whom and with what result.
        /// </summary>
        public AgentAuditClient AgentAudit { get; }

        /// <summary>
        /// Authority of employees: what each may do without asking.
        /// </summary>
        public AuthorityClient Authority { get; }

        /// <summary>
        /// Retunes, locks, trials, shadow runs and evaluation sets.
        /// </summary>
        public RetuneClient Retune { get; }

        /// <summary>
        /// Employee envelopes and the fit check of plans.
        /// </summary>
        public EnvelopesClient Envelopes { get; }

        /// <summary>
        /// The organization tree and the connections between teams.
        /// </summary>
        public OrganizationClient Organization { get; }

        /// <summary>
        /// The directory: employees found by duty, skill, tag or words.
        /// </summary>
        public DirectoryClient Directory { get; }

        /// <summary>
        /// The vault: secrets without their values, the reveal, reveal scopes of tokens, and allowed outbound networks.
        /// </summary>
        public SecretsClient Secrets { get; }

        /// <summary>
        /// Grants of secrets to employees, tool servers and workflow profiles, and the record of their use.
        /// </summary>
        public SecretGrantsClient SecretGrants { get; }

        /// <summary>
        /// Artifacts: files that are not commits (AG-6.9).
        /// </summary>
        public ArtifactsClient Artifacts { get; }

        /// <summary>
        /// Scratch workspaces of missions without a repository (AG-6.8).
        /// </summary>
        public ScratchWorkspacesClient ScratchWorkspaces { get; }

        /// <summary>
        /// Package registries and publish intents.
        /// </summary>
        public RegistriesClient Registries { get; }

        /// <summary>
        /// Release approvals.
        /// </summary>
        public ReleaseApprovalsClient ReleaseApprovals { get; }

        /// <summary>
        /// Tool servers and their grants.
        /// </summary>
        public ToolServersClient ToolServers { get; }

        /// <summary>
        /// Slack and Microsoft Teams: connections, linked channels, linked accounts and posts.
        /// </summary>
        public ChatClient Chat { get; }

        /// <summary>
        /// Triggers: what starts work on a webhook, an Armada event or a GitHub delivery, their tests and their fires.
        /// </summary>
        public TriggersClient Triggers { get; }

        /// <summary>
        /// Agent Cards of employees.
        /// </summary>
        public AgentCardsClient AgentCards { get; }

        /// <summary>
        /// Organization manifests: export, preview, apply and revert.
        /// </summary>
        public ManifestClient Manifest { get; }

        /// <summary>
        /// Pipelines API calls.
        /// </summary>
        public PipelinesClient Pipelines { get; }

        /// <summary>
        /// Playbooks API calls.
        /// </summary>
        public PlaybooksClient Playbooks { get; }

        /// <summary>
        /// ProjectProfiles API calls.
        /// </summary>
        public ProjectProfilesClient ProjectProfiles { get; }

        /// <summary>
        /// PromptTemplates API calls.
        /// </summary>
        public PromptTemplatesClient PromptTemplates { get; }

        /// <summary>
        /// Push notification device API calls (mobile apps).
        /// </summary>
        public PushClient Push { get; }

        /// <summary>
        /// Releases API calls.
        /// </summary>
        public ReleasesClient Releases { get; }

        /// <summary>
        /// Pipeline reliability calls: a mission's attempt history, the reliability summary per model and employee, and the acceptance gate reports (<c>/api/v1/missions/{id}/attempts</c>, <c>/api/v1/reliability</c>).
        /// </summary>
        public ReliabilityClient Reliability { get; }

        /// <summary>
        /// RequestHistory API calls.
        /// </summary>
        public RequestHistoryClient RequestHistory { get; }

        /// <summary>
        /// Runbooks API calls.
        /// </summary>
        public RunbooksClient Runbooks { get; }

        /// <summary>
        /// Runtime login calls (<c>/api/v1/runtime-logins</c>): the vendor accounts captains run as, with verify, sign-in,
        /// discovery, adoption, import, the write-only API key and drain.
        /// </summary>
        public RuntimeLoginsClient RuntimeLogins { get; }

        /// <summary>
        /// Server API calls.
        /// </summary>
        public ServerClient Server { get; }

        /// <summary>
        /// Skills API calls.
        /// </summary>
        public SkillsClient Skills { get; }

        /// <summary>
        /// Stage outcome and failure-cause rule calls: outcomes (<c>/api/v1/stage-outcomes</c>) and rules (<c>/api/v1/failure-cause-rules</c>).
        /// </summary>
        public StageOutcomesClient StageOutcomes { get; }

        /// <summary>
        /// Stage submission calls (<c>/api/v1/missions/{id}/submissions</c>).
        /// </summary>
        public StageSubmissionsClient StageSubmissions { get; }

        /// <summary>
        /// Status API calls.
        /// </summary>
        public StatusClient Status { get; }

        /// <summary>
        /// Calls the TUI needs beyond the dashboard's <c>api/client.ts</c> (the shared i18n catalog and the OpenAPI document), plus private helpers shared by the area files.
        /// </summary>
        public SupportClient Support { get; }

        /// <summary>
        /// Tenants API calls.
        /// </summary>
        public TenantsClient Tenants { get; }

        /// <summary>
        /// Token usage API calls.
        /// </summary>
        public TokenUsageClient TokenUsage { get; }

        /// <summary>
        /// Usage API calls.
        /// </summary>
        public UsageClient Usage { get; }

        /// <summary>
        /// Users API calls.
        /// </summary>
        public UsersClient Users { get; }

        /// <summary>
        /// VesselHealth API calls.
        /// </summary>
        public VesselHealthClient VesselHealth { get; }

        /// <summary>
        /// VesselImport API calls.
        /// </summary>
        public VesselImportClient VesselImport { get; }

        /// <summary>
        /// Vessels API calls.
        /// </summary>
        public VesselsClient Vessels { get; }

        /// <summary>
        /// Voyages API calls.
        /// </summary>
        public VoyagesClient Voyages { get; }

        /// <summary>
        /// WorkflowProfiles API calls.
        /// </summary>
        public WorkflowProfilesClient WorkflowProfiles { get; }

        /// <summary>
        /// Workspace API calls.
        /// </summary>
        public WorkspaceClient Workspace { get; }

        /// <summary>
        /// Time source. Request durations are measured on its monotonic clock, never its wall clock, so a wall-clock
        /// jump (the host sleeping and waking, an NTP step) cannot inflate or negate them. Defaults to
        /// <see cref="TimeProvider.System"/>; tests substitute a provider whose wall clock jumps.
        /// </summary>
        internal TimeProvider Time
        {
            get => _Transport.Time;
            set => _Transport.Time = value;
        }

        #endregion

        #region Private-Members

        private readonly ArmadaTransport _Transport;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate for a base URL with no credentials.
        /// </summary>
        /// <param name="baseUrl">Absolute http(s) base URL of the Admiral.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="baseUrl"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="baseUrl"/> is not an absolute http(s) URL.</exception>
        public ArmadaClient(string baseUrl) : this(new ArmadaClientOptions(baseUrl), null)
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="options">Connection options.</param>
        /// <param name="handler">Optional HTTP handler (tests pass a stub); null uses the default handler.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
        public ArmadaClient(ArmadaClientOptions options, HttpMessageHandler? handler = null)
        {
            Options = options ?? throw new ArgumentNullException(nameof(options));
            _Transport = new ArmadaTransport(this, options, handler);
            Conversations = new ConversationsClient(_Transport);
            ConversationFolders = new ConversationFoldersClient(_Transport);
            Executives = new ExecutivesClient(_Transport);
            Auth = new AuthClient(_Transport);
            Battery = new BatteryClient(_Transport);
            BlackBox = new BlackBoxClient(_Transport);
            BlackBoxInsights = new BlackBoxInsightsClient(_Transport);
            CaptainSelection = new CaptainSelectionClient(_Transport);
            Captains = new CaptainsClient(_Transport);
            CheckRuns = new CheckRunsClient(_Transport);
            CliPermissions = new CliPermissionsClient(_Transport);
            Concurrency = new ConcurrencyClient(_Transport);
            Credentials = new CredentialsClient(_Transport);
            Deployments = new DeploymentsClient(_Transport);
            Docks = new DocksClient(_Transport);
            Entities = new EntitiesClient(_Transport);
            Environments = new EnvironmentsClient(_Transport);
            Events = new EventsClient(_Transport);
            FleetActions = new FleetActionsClient(_Transport);
            Fleets = new FleetsClient(_Transport);
            HandoffArtifacts = new HandoffArtifactsClient(_Transport);
            Harbors = new HarborsClient(_Transport);
            History = new HistoryClient(_Transport);
            Inbox = new InboxClient(_Transport);
            Incidents = new IncidentsClient(_Transport);
            Jobs = new JobsClient(_Transport);
            Memories = new MemoriesClient(_Transport);
            MergeQueue = new MergeQueueClient(_Transport);
            Missions = new MissionsClient(_Transport);
            ModelAlerts = new ModelAlertsClient(_Transport);
            ModelEndpoints = new ModelEndpointsClient(_Transport);
            ModelProbes = new ModelProbesClient(_Transport);
            ModelProfiles = new ModelProfilesClient(_Transport);
            MuxEndpoints = new MuxEndpointsClient(_Transport);
            Runtimes = new RuntimesClient(_Transport);
            Objectives = new ObjectivesClient(_Transport);
            Employees = new EmployeesClient(_Transport);
            AgentAudit = new AgentAuditClient(_Transport);
            Authority = new AuthorityClient(_Transport);
            Retune = new RetuneClient(_Transport);
            Envelopes = new EnvelopesClient(_Transport);
            Organization = new OrganizationClient(_Transport);
            Directory = new DirectoryClient(_Transport);
            Secrets = new SecretsClient(_Transport);
            SecretGrants = new SecretGrantsClient(_Transport);
            Artifacts = new ArtifactsClient(_Transport);
            ScratchWorkspaces = new ScratchWorkspacesClient(_Transport);
            Registries = new RegistriesClient(_Transport);
            ReleaseApprovals = new ReleaseApprovalsClient(_Transport);
            ToolServers = new ToolServersClient(_Transport);
            Chat = new ChatClient(_Transport);
            Triggers = new TriggersClient(_Transport);
            AgentCards = new AgentCardsClient(_Transport);
            Manifest = new ManifestClient(_Transport);
            Lineages = new LineagesClient(_Transport);
            Insights = new InsightsClient(_Transport);
            Guards = new GuardsClient(_Transport);
            AgentTasks = new AgentTasksClient(_Transport);
            Consults = new ConsultsClient(_Transport);
            Messages = new MessagesClient(_Transport);
            Escalations = new EscalationsClient(_Transport);
            Disputes = new DisputesClient(_Transport);
            Findings = new FindingsClient(_Transport);
            A2AManagement = new A2AManagementClient(_Transport);
            EmployeeInbox = new EmployeeInboxClient(_Transport);
            Reports = new ReportsClient(_Transport);
            NotificationEndpoints = new NotificationEndpointsClient(_Transport);
            StandingOrders = new StandingOrdersClient(_Transport);
            Wakes = new WakesClient(_Transport);
            Freezes = new FreezesClient(_Transport);
            Budgets = new BudgetsClient(_Transport);
            Hiring = new HiringClient(_Transport);
            EmployeeTemplates = new EmployeeTemplatesClient(_Transport);
            Pipelines = new PipelinesClient(_Transport);
            Playbooks = new PlaybooksClient(_Transport);
            ProjectProfiles = new ProjectProfilesClient(_Transport);
            PromptTemplates = new PromptTemplatesClient(_Transport);
            Push = new PushClient(_Transport);
            Releases = new ReleasesClient(_Transport);
            Reliability = new ReliabilityClient(_Transport);
            RequestHistory = new RequestHistoryClient(_Transport);
            Runbooks = new RunbooksClient(_Transport);
            RuntimeLogins = new RuntimeLoginsClient(_Transport);
            Server = new ServerClient(_Transport);
            Skills = new SkillsClient(_Transport);
            StageOutcomes = new StageOutcomesClient(_Transport);
            StageSubmissions = new StageSubmissionsClient(_Transport);
            Status = new StatusClient(_Transport);
            Support = new SupportClient(_Transport);
            Tenants = new TenantsClient(_Transport);
            TokenUsage = new TokenUsageClient(_Transport);
            Usage = new UsageClient(_Transport);
            Users = new UsersClient(_Transport);
            VesselHealth = new VesselHealthClient(_Transport);
            VesselImport = new VesselImportClient(_Transport);
            Vessels = new VesselsClient(_Transport);
            Voyages = new VoyagesClient(_Transport);
            WorkflowProfiles = new WorkflowProfilesClient(_Transport);
            Workspace = new WorkspaceClient(_Transport);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the Admiral's contract version and compare its major with this client's. The client does this by itself
        /// before its first request; call it to learn of a mismatch before there is one to send.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaContractMismatchException">Thrown when the majors differ; its message says which side to
        /// update.</exception>
        public Task EnsureContractAsync(CancellationToken token = default)
        {
            return _Transport.EnsureContractAsync(token);
        }

        /// <summary>
        /// Replace the session token sent as <c>X-Token</c> (the dashboard's <c>setAuthToken</c>). Null clears it.
        /// </summary>
        /// <param name="token">Session, or null.</param>
        public void SetToken(string? token)
        {
            Options.Token = String.IsNullOrWhiteSpace(token) ? null : token.Trim();
        }

        /// <summary>
        /// Send an arbitrary request with the client's credentials and return the raw response (used by the API
        /// Explorer and for binary payloads). The caller owns and must dispose the response. Does not throw for
        /// non-success statuses.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="pathAndQuery">Path relative to the base URL, starting with <c>/</c>, or an absolute URL.</param>
        /// <param name="content">Optional request content.</param>
        /// <param name="extraHeaders">Optional extra headers.</param>
        /// <param name="timeoutMs">Optional timeout override in milliseconds.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="method"/> or <paramref name="pathAndQuery"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown on timeout or transport failure.</exception>
        public Task<HttpResponseMessage> SendRawAsync(
            HttpMethod method,
            string pathAndQuery,
            HttpContent? content = null,
            IDictionary<string, string>? extraHeaders = null,
            int? timeoutMs = null,
            CancellationToken token = default)
        {
            return _Transport.SendRawAsync(method, pathAndQuery, content, extraHeaders, timeoutMs, token);
        }

        /// <summary>
        /// Dispose the HTTP client.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Transport.Dispose();
            _Disposed = true;
        }

        #endregion

        #region Internal-Methods

        internal void OnUnauthorized(ArmadaApiException ex)
        {
            EventHandler<ArmadaApiException>? handler = Unauthorized;
            if (handler == null) return;
            try
            {
                handler(this, ex);
            }
            catch (Exception)
            {
                // A faulty observer must not mask the API error.
            }
        }

        internal void OnRequestCompleted(string method, string path, int status, TimeSpan duration)
        {
            EventHandler<ArmadaRequestCompletedEventArgs>? handler = RequestCompleted;
            if (handler == null) return;
            try
            {
                handler(this, new ArmadaRequestCompletedEventArgs(method, path, status, duration));
            }
            catch (Exception)
            {
                // Diagnostics observers must not break requests.
            }
        }

        #endregion
    }
}
