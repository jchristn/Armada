namespace Armada.Server.Routes
{
    using System.Diagnostics;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using Armada.Server.Responses;
    using ArmadaConstants = Armada.Core.Constants;
    using SyslogLogging;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST API routes for status management.
    /// </summary>
    public class StatusRoutes
    {
        /// <summary>
        /// Optional runtime login access; when set, the health check reports runtime login warnings (ML-6.7).
        /// </summary>
        public RuntimeLoginAccessService? RuntimeLogins { get; set; }

        private readonly DatabaseDriver _database;
        private readonly ArmadaSettings _settings;
        private readonly IAdmiralService _admiral;
        private readonly Action _stopCallback;
        private readonly DateTime _startUtc;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly LoggingModule _logging;
        private readonly IRebuildSlotManager _slots;
        private readonly ServerRebuildService _rebuild;
        private readonly Func<RemoteTunnelStatus>? _getRemoteTunnelStatus;
        private readonly Func<Task>? _onRemoteControlSettingsChanged;
        private readonly Func<Task<bool>?>? _restartOverride;
        private const string _HeaderRestart = "[ArmadaServer] restart: ";
        private const int DoctorDatabaseTimeoutSeconds = 5;

        /// <summary>
        /// The black box runtime (the doctor's storage check and black box settings changes), or null.
        /// </summary>
        public Armada.Core.BlackBox.BlackBoxRuntime? BlackBox { get; set; } = null;

        /// <summary>
        /// Checks the address Agent Cards name for the doctor, or null to leave the check out.
        /// </summary>
        internal A2AAddressDoctor? A2AAddress { get; set; } = null;

        /// <summary>
        /// Works out the containment level for the doctor, or null to leave those checks out.
        /// </summary>
        public Armada.Core.Services.Containment.ContainmentService? Containment { get; set; } = null;

        /// <summary>
        /// Whether a Harbor has a live link now, for the doctor rows about the agent CLIs.
        /// </summary>
        public Func<string, bool> HarborConnected { get; set; } = _ => false;

        /// <summary>
        /// Probes the granted tool servers for the doctor, or null to leave that check out.
        /// </summary>
        public Armada.Core.Services.ToolServerService? ToolServers { get; set; } = null;

        /// <summary>
        /// Knows the tools of each host, for the doctor; null leaves the row out.
        /// </summary>
        public Armada.Core.Services.Publishing.ToolchainService? Toolchains { get; set; } = null;

        /// <summary>
        /// Chat, for the doctor's lines on connections, secrets and channels (AG-16.19), or null.
        /// </summary>
        internal ChatDoctorCheck? Chat { get; set; } = null;

        /// <summary>
        /// Triggers, for the doctor's line on those that need a person (AG-5.7), or null.
        /// </summary>
        public Armada.Core.Services.Triggers.TriggerService? Triggers { get; set; } = null;

        /// <summary>
        /// Lists the budgets in force for the doctor, or null to leave that row out.
        /// </summary>
        public BudgetService? Budgets { get; set; } = null;

        /// <summary>
        /// Called after a settings update replaced <c>RuntimeLogins</c>, so the host can rebuild its login planner and
        /// Antigravity probe. Null does nothing.
        /// </summary>
        public Action<Armada.Core.Settings.RuntimeLoginSettings>? RuntimeLoginsChanged { get; set; } = null;

        /// <summary>Cancel capture work and rebuild schedules after persisted usage settings change.</summary>
        public Func<Task>? OnUsageCaptureSettingsChanged { get; set; }

        /// <summary>
        /// Called after a settings update changed <c>Weathertop</c> (applied in place), so the pricing service starts,
        /// stops or refetches. Null does nothing.
        /// </summary>
        public Action? OnWeathertopSettingsChanged { get; set; } = null;

        /// <summary>Shared live policy/settings coordinator, also used by MCP updates.</summary>
        public UsageSelectionConfigurationService? UsageSelectionConfiguration { get; set; }

        /// <summary>
        /// Keeps the secrets of the settings in the vault (AG-8.3). Null leaves them in the settings file.
        /// </summary>
        public Armada.Core.Services.Secrets.SettingsSecretService? SettingsSecrets { get; set; } = null;


        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="admiral">Admiral coordination service.</param>
        /// <param name="stopCallback">Server shutdown callback.</param>
        /// <param name="startUtc">Server start timestamp.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="slots">Slot manager for the self-rebuild slot layout and pointer.</param>
        /// <param name="rebuild">Server self-rebuild service.</param>
        /// <param name="getRemoteTunnelStatus">Optional callback that returns the current remote tunnel status.</param>
        /// <param name="onRemoteControlSettingsChanged">Optional callback invoked after remote-control settings are updated.</param>
        /// <param name="restartOverride">Optional: asked on each authorized restart request; when it returns a task, that
        /// task restarts the Admiral instead of launching a replacement process (true when the restart started). Tests use
        /// it so nothing restarts. Returning null keeps the real restart.</param>
        public StatusRoutes(
            DatabaseDriver database,
            ArmadaSettings settings,
            IAdmiralService admiral,
            Action stopCallback,
            DateTime startUtc,
            JsonSerializerOptions jsonOptions,
            LoggingModule logging,
            IRebuildSlotManager slots,
            ServerRebuildService rebuild,
            Func<RemoteTunnelStatus>? getRemoteTunnelStatus = null,
            Func<Task>? onRemoteControlSettingsChanged = null,
            Func<Task<bool>?>? restartOverride = null)
        {
            _database = database;
            _settings = settings;
            _admiral = admiral;
            _stopCallback = stopCallback;
            _startUtc = startUtc;
            _jsonOptions = jsonOptions;
            _logging = logging;
            _slots = slots;
            _rebuild = rebuild;
            _getRemoteTunnelStatus = getRemoteTunnelStatus;
            _onRemoteControlSettingsChanged = onRemoteControlSettingsChanged;
            _restartOverride = restartOverride;
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication middleware.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(
            Webserver app,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            string _Header = "[ArmadaServer] ";

            // Status
            app.Get("/api/v1/status", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                ArmadaStatus status = await _admiral.GetStatusAsync(ctx).ConfigureAwait(false);
                status.HostedMode = _settings.HostedMode;
                return status;
            },
            api => api
                .WithTag("Status")
                .WithSummary("Get Armada status")
                .WithDescription("Returns aggregate status including captain counts, mission breakdown, active voyages, and recent events. A global administrator sees every tenant; any other caller sees only its own tenant.")
                .WithResponse(200, OpenApiJson.For<ArmadaStatus>("Armada status dashboard")));

            app.Get("/api/v1/status/health", async (ApiRequest req) =>
            {
                TimeSpan uptime = DateTime.UtcNow - _startUtc;
                RuntimeLoginHealth? loginHealth = null;
                if (RuntimeLogins != null)
                {
                    // Login trouble is a warning in the details, never a failure: the server stays healthy.
                    try { loginHealth = await RuntimeLogins.HealthAsync(req.Http.Token).ConfigureAwait(false); }
                    catch (Exception ex) when (ex is System.Data.Common.DbException || ex is InvalidOperationException) { loginHealth = null; }
                }
                return (object)new ServerHealth
                {
                    Status = "healthy",
                    Timestamp = DateTime.UtcNow,
                    StartUtc = _startUtc,
                    Uptime = uptime.ToString(@"d\.hh\:mm\:ss"),
                    Version = ArmadaConstants.ProductVersion,
                    ContractVersion = ArmadaConstants.ContractVersion,
                    BuildVersion = BuildIdentity.InformationalVersion,
                    CommitHash = BuildIdentity.CommitHash,
                    Ports = new HealthPorts
                    {
                        Admiral = _settings.AdmiralPort,
                        Mcp = _settings.McpPort
                    },
                    RemoteTunnel = BuildRemoteTunnelStatus(),
                    RuntimeLogins = loginHealth,
                    HostedMode = _settings.HostedMode,
                    PortalUrl = _settings.PortalUrl
                };
            },
            api => api
                .WithTag("Status")
                .WithSummary("Health check")
                .WithDescription("Returns health status. Does not require authentication.")
                .WithResponse(200, OpenApiJson.For<ServerHealth>("The server answers")));

            app.Get("/api/v1/doctor", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                List<DoctorCheckResult> results = new List<DoctorCheckResult>();

                // 1. Settings File
                try
                {
                    string settingsPath = _settings.EffectiveSettingsFilePath;
                    if (File.Exists(settingsPath))
                        results.Add(new DoctorCheckResult { Name = "Settings", Status = DoctorCheckStatusEnum.Pass, Message = "Settings loaded from " + settingsPath });
                    else
                        results.Add(new DoctorCheckResult { Name = "Settings", Status = DoctorCheckStatusEnum.Fail, Message = "Settings file not found at " + settingsPath });
                }
                catch (Exception ex)
                {
                    results.Add(new DoctorCheckResult { Name = "Settings", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking settings: " + ex.Message });
                }

                // 2. Git Availability
                try
                {
                    ProcessStartInfo gitPsi = new ProcessStartInfo("git", "--version")
                    {
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    Armada.Core.Services.GitProcessEnvironment.Apply(gitPsi);
                    using (Process? gitProc = Process.Start(gitPsi))
                    {
                        if (gitProc != null)
                        {
                            string gitOutput = gitProc.StandardOutput.ReadToEnd().Trim();
                            gitProc.WaitForExit(5000);
                            results.Add(new DoctorCheckResult { Name = "Git", Status = DoctorCheckStatusEnum.Pass, Message = gitOutput });
                        }
                        else
                        {
                            results.Add(new DoctorCheckResult { Name = "Git", Status = DoctorCheckStatusEnum.Fail, Message = "Could not start git process" });
                        }
                    }
                }
                catch
                {
                    results.Add(new DoctorCheckResult { Name = "Git", Status = DoctorCheckStatusEnum.Fail, Message = "Git not found on PATH" });
                }

                // 3. Database
                try
                {
                    if (_settings.Database.Type != DatabaseTypeEnum.Sqlite)
                    {
                        DatabaseSettings database = _settings.Database;
                        string target = $"{database.Type} database at {database.Hostname}:{database.EffectivePort}/{database.DatabaseName}";
                        // Query through the Admiral's own driver so the check reflects the database it uses.
                        string? failure = await DoctorDatabaseProbe.ProbeAsync(
                            probeToken => _database.GetSchemaVersionAsync(probeToken),
                            TimeSpan.FromSeconds(DoctorDatabaseTimeoutSeconds)).ConfigureAwait(false);
                        if (failure == null)
                            results.Add(new DoctorCheckResult { Name = "Database", Status = DoctorCheckStatusEnum.Pass, Message = target + " answered a query" });
                        else
                            results.Add(new DoctorCheckResult { Name = "Database", Status = DoctorCheckStatusEnum.Fail, Message = target + " did not answer: " + failure });
                    }
                    else
                    {
                        string dbPath = _settings.DatabasePath;
                        if (File.Exists(dbPath))
                        {
                            FileInfo fi = new FileInfo(dbPath);
                            results.Add(new DoctorCheckResult { Name = "Database", Status = DoctorCheckStatusEnum.Pass, Message = $"Database exists ({fi.Length / 1024} KB) at {dbPath}" });
                        }
                        else
                        {
                            results.Add(new DoctorCheckResult { Name = "Database", Status = DoctorCheckStatusEnum.Warn, Message = "Database not found at " + dbPath });
                        }
                    }
                }
                catch (Exception ex)
                {
                    results.Add(new DoctorCheckResult { Name = "Database", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking database: " + ex.Message });
                }

                // 4. Admiral Server (self-check: always passes if we reach here)
                results.Add(new DoctorCheckResult { Name = "Admiral Server", Status = DoctorCheckStatusEnum.Pass, Message = "Server is healthy" });

                // 5. Stalled Captains
                try
                {
                    List<Captain> stalledCaptains = ctx.IsAdmin
                        ? await _database.Captains.EnumerateByStateAsync(CaptainStateEnum.Stalled).ConfigureAwait(false)
                        : await _database.Captains.EnumerateByStateAsync(ctx.TenantId!, CaptainStateEnum.Stalled).ConfigureAwait(false);
                    int stalledCount = stalledCaptains.Count;
                    if (stalledCount == 0)
                        results.Add(new DoctorCheckResult { Name = "Stalled Captains", Status = DoctorCheckStatusEnum.Pass, Message = "No stalled captains" });
                    else
                        results.Add(new DoctorCheckResult { Name = "Stalled Captains", Status = DoctorCheckStatusEnum.Warn, Message = $"{stalledCount} captain(s) are stalled" });
                }
                catch (Exception ex)
                {
                    results.Add(new DoctorCheckResult { Name = "Stalled Captains", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking captains: " + ex.Message });
                }

                // 5b. Captains that Armada paused, with why and until when. Only shown when there is one.
                try
                {
                    List<Captain> pausedCaptains = ctx.IsAdmin
                        ? await _database.Captains.EnumerateByStateAsync(CaptainStateEnum.Quarantined).ConfigureAwait(false)
                        : await _database.Captains.EnumerateByStateAsync(ctx.TenantId!, CaptainStateEnum.Quarantined).ConfigureAwait(false);
                    if (pausedCaptains.Count > 0)
                        results.Add(new DoctorCheckResult { Name = "Paused Captains", Status = DoctorCheckStatusEnum.Warn, Message = pausedCaptains.Count + " captain(s) take no work now: "
                            + String.Join("; ", pausedCaptains.OrderBy(c => c.Name, StringComparer.Ordinal).Take(10).Select(c => c.Name + (c.QuarantineUntilUtc.HasValue ? " until " + c.QuarantineUntilUtc.Value.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC" : "")
                                + (String.IsNullOrWhiteSpace(c.QuarantineReason) ? "" : " (" + c.QuarantineReason + ")"))) + (pausedCaptains.Count > 10 ? "; and " + (pausedCaptains.Count - 10) + " more" : "") });
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = "Paused Captains", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking paused captains: " + ex.Message });
                }

                // 6. Failed Missions
                try
                {
                    List<Mission> failedMissions = ctx.IsAdmin
                        ? await _database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Failed).ConfigureAwait(false)
                        : await _database.Missions.EnumerateByStatusAsync(ctx.TenantId!, MissionStatusEnum.Failed).ConfigureAwait(false);
                    int failedCount = failedMissions.Count;
                    if (failedCount == 0)
                        results.Add(new DoctorCheckResult { Name = "Failed Missions", Status = DoctorCheckStatusEnum.Pass, Message = "No failed missions" });
                    else
                        results.Add(new DoctorCheckResult { Name = "Failed Missions", Status = DoctorCheckStatusEnum.Warn, Message = $"{failedCount} mission(s) have failed" });
                }
                catch (Exception ex)
                {
                    results.Add(new DoctorCheckResult { Name = "Failed Missions", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking missions: " + ex.Message });
                }

                // 6b. Employee routing: a priority no captain can match is skipped silently at dispatch, and a stage whose
                // employee does not exist has no routing of its own.
                try
                {
                    List<Employee> employees = await _database.Employees.EnumerateAsync(new ScopedEnumerationFilter()).ConfigureAwait(false);
                    List<Pipeline> routingPipelines = await _database.Pipelines.EnumerateAsync().ConfigureAwait(false);
                    List<Captain> routingCaptains = await _database.Captains.EnumerateAsync().ConfigureAwait(false);
                    if (!ctx.IsAdmin)
                    {
                        employees = employees.Where(p => String.IsNullOrEmpty(p.TenantId) || p.TenantId == ctx.TenantId).ToList();
                        routingCaptains = routingCaptains.Where(c => c.TenantId == ctx.TenantId).ToList();
                        routingPipelines = routingPipelines.Where(p => String.IsNullOrEmpty(p.TenantId) || p.TenantId == ctx.TenantId).ToList();
                    }
                    List<string> unmatched = EmployeeRoutingAudit.FindUnmatchedPriorities(employees, routingCaptains);
                    if (unmatched.Count == 0)
                        results.Add(new DoctorCheckResult { Name = "Employee Routing", Status = DoctorCheckStatusEnum.Pass, Message = "Every employee captain priority matches at least one captain" });
                    else
                        results.Add(new DoctorCheckResult { Name = "Employee Routing", Status = DoctorCheckStatusEnum.Warn, Message = unmatched.Count + " employee captain priorit" + (unmatched.Count == 1 ? "y matches no captain and is" : "ies match no captain and are") + " skipped at dispatch: " + String.Join("; ", EmployeeRoutingAudit.ExplainUnmatchedPriorities(employees, routingCaptains))
                            + ". An installed CLI is not a captain: add a captain, or change the priority on the employee's page." });
                    List<string> unknownStages = EmployeeRoutingAudit.FindUnknownStages(routingPipelines, employees);
                    if (unknownStages.Count > 0)
                        results.Add(new DoctorCheckResult { Name = "Pipeline Employees", Status = DoctorCheckStatusEnum.Warn, Message = unknownStages.Count + " pipeline stage" + (unknownStages.Count == 1 ? " names an employee that does" : "s name employees that do") + " not exist: " + String.Join("; ", unknownStages.Take(20)) });
                }
                catch (Exception ex)
                {
                    results.Add(new DoctorCheckResult { Name = "Employee Routing", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking employee routing: " + ex.Message });
                }

                // 7. Agent runtimes: where each CLI is, on this host and on the Harbors, and whether the captains that need it can start.
                try
                {
                    string? hostTenant = ctx.IsAdmin && !_settings.HostedMode ? null : ctx.TenantId;
                    List<Harbor> hosts = hostTenant == null ? await _database.Harbors.EnumerateAsync(req.Http.Token).ConfigureAwait(false) : await _database.Harbors.EnumerateAsync(hostTenant, req.Http.Token).ConfigureAwait(false);
                    List<Captain> runtimeCaptains = hostTenant == null ? await _database.Captains.EnumerateAsync(req.Http.Token).ConfigureAwait(false) : await _database.Captains.EnumerateAsync(hostTenant, req.Http.Token).ConfigureAwait(false);
                    // Detection runs CLI lookups (and pi --help), so it runs off the request thread.
                    List<HarborCapability> own = await Task.Run(() => new Armada.Core.Harbor.HarborRuntimeDetector().Detect()).ConfigureAwait(false);
                    results.AddRange(new RuntimeHostCheck(own, hosts, HarborConnected, _settings.RequireHarborForLaunch || _settings.HostedMode)
                        .Inspect(runtimeCaptains, h => ctx.IsAdmin || ctx.IsTenantAdmin || h.UserId == ctx.UserId));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = "Agent Runtimes", Status = DoctorCheckStatusEnum.Fail, Message = "Error checking the agent runtimes: " + ex.Message });
                }

                // 12. Black box storage: the configured target's settings and reachability.
                Armada.Core.BlackBox.Storage.BlackBoxStorageDoctorResult blackBoxStorage = await Armada.Core.BlackBox.Storage.BlackBoxStorageDoctor.CheckAsync(_settings.BlackBox, BlackBox?.Stores).ConfigureAwait(false);
                results.Add(new DoctorCheckResult { Name = Armada.Core.BlackBox.Storage.BlackBoxStorageDoctorResult.CheckName, Status = blackBoxStorage.Status, Message = blackBoxStorage.Message });

                // 13. Migration ledger: declared migrations below the applied maximum with no schema_migrations row.
                MigrationLedgerReport? ledger = _database.MigrationLedger;
                if (ledger == null)
                    results.Add(new DoctorCheckResult { Name = MigrationLedgerReport.CheckName, Status = DoctorCheckStatusEnum.Warn, Message = "The database has not been initialized, so the migration ledger was not read." });
                else
                    results.Add(new DoctorCheckResult { Name = MigrationLedgerReport.CheckName, Status = ledger.DoctorStatus, Message = ledger.Message });

                // 14. Containment: what keeps a captain away from the Admiral's data, and authority that should wait for more.
                if (Containment != null)
                {
                    try
                    {
                        foreach (Armada.Core.Services.Containment.ContainmentFinding finding in await Containment.InspectAsync(ctx.IsAdmin ? null : ctx.TenantId, req.Http.Token).ConfigureAwait(false))
                            results.Add(new DoctorCheckResult { Name = finding.Name, Status = finding.Status, Message = finding.Message });
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        results.Add(new DoctorCheckResult { Name = Armada.Core.Services.Containment.ContainmentFinding.LevelCheck, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking containment: " + ex.Message });
                    }
                }

                // 15. Harness entries: an Armada entry in the profile of a runtime that cannot be isolated.
                try
                {
                    results.Add(await new HarnessEntryCheck(_database, _settings).InspectAsync(ctx.IsAdmin ? null : ctx.TenantId, req.Http.Token).ConfigureAwait(false));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = AntigravityProfileEntries.CheckName, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking harness entries: " + ex.Message });
                }

                // 16. Who can approve with a token, who can read the master key, and executives no captain can run.
                try
                {
                    results.AddRange(await new AccessChecks(_database, _settings, Containment, ToolServers, Toolchains).InspectAsync(ctx, req.Http.Token).ConfigureAwait(false));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = DoctorCheckNames.ApprovalTokens, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking who can approve: " + ex.Message });
                }

                // 17. Scratch workspaces near their limits.
                try
                {
                    results.Add(await new ScratchStorageCheck(_database, _settings).InspectAsync(ctx, req.Http.Token).ConfigureAwait(false));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = DoctorCheckNames.ScratchStorage, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking scratch storage: " + ex.Message });
                }

                // 18. The wake scheduler's lease and the lag of the oldest due wake.
                try
                {
                    results.AddRange(await new WakeDoctorCheck(_database).InspectAsync(DateTime.UtcNow, req.Http.Token).ConfigureAwait(false));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = WakeDoctorCheck.LeaseCheck, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking the wake scheduler: " + ex.Message });
                }

                // 19. Triggers without a signing secret, or whose last deliveries were all refused or could not start. Only shown
                // when one needs a person.
                if (Triggers != null)
                {
                    try
                    {
                        List<string> problems = await Triggers.FindProblemsAsync(ctx.IsAdmin && !_settings.HostedMode ? null : ctx.TenantId, req.Http.Token).ConfigureAwait(false);
                        if (problems.Count > 0) results.Add(new DoctorCheckResult { Name = DoctorCheckNames.Triggers, Status = DoctorCheckStatusEnum.Warn, Message = String.Join(" ", problems) });
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        results.Add(new DoctorCheckResult { Name = DoctorCheckNames.Triggers, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking triggers: " + ex.Message });
                    }
                }

                // 20. The budgets in force. Nobody needs one, so without one there is no row.
                try
                {
                    if (Budgets != null)
                    {
                        EnumerationResult<Budget> budgets = await Budgets.EnumerateAsync(ctx, new BudgetEnumerateRequest { MaxResults = 20 }, req.Http.Token).ConfigureAwait(false);
                        if (budgets.TotalRecords > 0)
                        {
                            results.Add(new DoctorCheckResult
                            {
                                Name = DoctorCheckNames.Budgets,
                                Status = budgets.Objects.Exists(b => b.Status?.Reached == true) ? DoctorCheckStatusEnum.Warn : DoctorCheckStatusEnum.Pass,
                                Message = String.Join("; ", budgets.Objects.ConvertAll(b => BudgetText.Line(b) + (b.Status?.FreezeId != null ? ", frozen by " + b.Status.FreezeId : b.Status?.Reached == true ? ", used up" : "")))
                                    + (budgets.TotalRecords > budgets.Objects.Count ? "; and " + (budgets.TotalRecords - budgets.Objects.Count) + " more" : "") + "."
                            });
                        }
                    }
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    results.Add(new DoctorCheckResult { Name = DoctorCheckNames.Budgets, Status = DoctorCheckStatusEnum.Fail, Message = "Error reading budgets: " + ex.Message });
                }

                // 21. The address Agent Cards name.
                if (ctx.IsAdmin && _settings.A2A.Enabled && A2AAddress != null)
                    results.Add(await A2AAddress.InspectAsync(req.Http.Token).ConfigureAwait(false));

                // 22. Chat connections, their secrets and their channels. Nobody needs one, so without one there is no row.
                if (Chat != null)
                {
                    try
                    {
                        results.AddRange(await Chat.InspectAsync(ctx.IsAdmin && !_settings.HostedMode ? null : ctx.TenantId, DateTime.UtcNow, req.Http.Token).ConfigureAwait(false));
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        results.Add(new DoctorCheckResult { Name = DoctorCheckNames.ChatConnections, Status = DoctorCheckStatusEnum.Fail, Message = "Error checking chat: " + ex.Message });
                    }
                }

                return results;
            },
            api => api
                .WithTag("Status")
                .WithSummary("Run system health diagnostics")
                .WithDescription("Runs up to 31 system health checks (settings, git, database, server, stalled captains, captains paused for a time, failed missions, for each of the eight agent CLIs (Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, Pi and Antigravity) the Harbors and the Admiral host that have it and whether the captains that need it can start, black box storage, the migration ledger, the containment level harness entries in the profile of a captain that cannot be kept away from them, the tokens that may approve for their owner, for admins the readers of the master key and the executives no captain can run, whether an Admiral holds the wake scheduler's lease, how late the oldest due wake is, scratch workspaces near their storage limits, the granted tool servers, triggers that need a person: no signing secret, or their last deliveries all refused or unable to start, and for admins the address Agent Cards name) and returns results as a JSON array. Budgets in force add a row that lists them, and chat connections a row that says whether they work, with more for a client secret that runs out and for a linked channel that is gone. Containment adds a line for authority that should wait for a separate account and one for wide authority on a shared Harbor, when it finds any.")
                .WithResponse(200, OpenApiJson.For<List<DoctorCheckResult>>("The checks")));

            app.Post("/api/v1/server/stop", async (ApiRequest req) =>
            {
                // Always requires a global admin.
                {
                    AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                    if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                    {
                        req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                        return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                    }
                }
                _logging.Info(_Header + "shutdown requested via API");
                _ = Task.Run(async () =>
                {
                    await Task.Delay(500).ConfigureAwait(false);
                    _stopCallback();
                });
                return new OperationStatus { Status = "shutting_down" };
            },
            api => api
                .WithTag("Status")
                .WithSummary("Stop the Admiral server")
                .WithDescription("Initiates a graceful shutdown of the Admiral server.")
                .WithResponse(200, OpenApiJson.For<OperationStatus>("The server is stopping")));

            app.Post("/api/v1/server/restart", async (ApiRequest req) =>
            {
                // Always requires a global admin.
                {
                    AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                    if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                    {
                        req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                        return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                    }
                }

                // Only a global admin reaches this point (AdminOnly in RouteAuthorizationRegistry).
                Task<bool>? overridden = _restartOverride?.Invoke();
                bool restarting = overridden != null
                    ? await overridden.ConfigureAwait(false)
                    : await RestartThisProcessAsync(_Header).ConfigureAwait(false);
                if (!restarting)
                {
                    req.Http.Response.StatusCode = 500;
                    return new ApiErrorResponse { Error = ApiResultEnum.InternalError, Message = "Unable to launch a replacement Admiral process; server was not restarted." };
                }

                return new OperationStatus { Status = "restarting" };
            },
            api => api
                .WithTag("Status")
                .WithSummary("Restart the Admiral server")
                .WithDescription("Launches a replacement Admiral process that waits for this instance to exit, then gracefully stops this instance so the replacement can bind the listening port.")
                .WithResponse(200, OpenApiJson.For<OperationStatus>("The server is restarting")));

            app.Post<ServerRebuildRequest>("/api/v1/server/rebuild", async (ApiRequest req) =>
            {
                // Always requires a global admin.
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                ServerRebuildRequest body = new ServerRebuildRequest();
                if (!String.IsNullOrWhiteSpace(req.Http.Request.DataAsString))
                {
                    body = JsonSerializer.Deserialize<ServerRebuildRequest>(req.Http.Request.DataAsString, _jsonOptions) ?? new ServerRebuildRequest();
                }

                try
                {
                    // A rebuild builds and runs code on the Admiral host as the Admiral: a person's act with an elevation
                    // (PersonOnlyActs RunHostCommand), recorded like every command Armada runs for somebody.
                    await CommandAudit.RecordAsync(_database, new CommandAuditRecord
                    {
                        Source = "ServerRebuild",
                        Command = "rebuild " + (!String.IsNullOrWhiteSpace(body.SourcePath) ? body.SourcePath : "vessel " + (_settings.SelfVesselId ?? "(none)")) + " at " + (String.IsNullOrWhiteSpace(body.Ref) ? "HEAD" : body.Ref),
                        WorkingDirectory = body.SourcePath,
                        TenantId = ctx.TenantId,
                        UserId = ctx.UserId,
                        VesselId = String.IsNullOrWhiteSpace(body.SourcePath) ? _settings.SelfVesselId : null,
                        EntityType = "Server"
                    }, _logging, req.CancellationToken).ConfigureAwait(false);
                    ServerRebuildStatus status = _rebuild.StartRebuild(body);
                    _logging.Info(_Header + "rebuild requested via API; building slot " + (status.Slot ?? "(pending)"));
                    return status;
                }
                catch (InvalidOperationException e)
                {
                    req.Http.Response.StatusCode = 409;
                    return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = e.Message };
                }
            },
            api => api
                .WithResponse(200, OpenApiJson.For<ServerRebuildStatus>("First status of the rebuild"))
                .WithTag("Status")
                .WithSummary("Rebuild the Admiral server")
                .WithDescription("Publishes the Armada source into a new slot from a detached worktree at the chosen ref, backs up the database, flips the slot pointer, and cuts over to the new build. Returns the initial rebuild status; poll GET /api/v1/server/rebuild/status for progress.")
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Conflicts with the current state"))
                .WithRequestBody(OpenApiJson.BodyFor<ServerRebuildRequest>("What to build", false)));

            app.Get("/api/v1/server/rebuild/status", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                ServerRebuildStatus? status = _rebuild.Latest;
                // No rebuild yet: Status is null (earlier servers sent the string "none"; clients accept both).
                if (status == null) return new ServerRebuildNone();
                return status;
            },
            api => api
                .WithTag("Status")
                .WithSummary("Get the latest rebuild status")
                .WithDescription("Returns the most recent Admiral rebuild status and its accumulated build log, or {\"Status\":null} when no rebuild has run (earlier servers returned the string \"none\").")
                .WithResponse(200, OpenApiJson.ForEither<ServerRebuildStatus, ServerRebuildNone>("The latest rebuild, or a null Status when none has run")));

            app.Post("/api/v1/server/rollback", async (ApiRequest req) =>
            {
                // Always requires a global admin.
                {
                    AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                    if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                    {
                        req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                        return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                    }
                }

                try
                {
                    ServerRebuildStatus status = await _rebuild.RollbackAsync().ConfigureAwait(false);
                    _logging.Info(_Header + "rollback requested via API; reverting to slot " + (status.PreviousSlot ?? "(unknown)"));
                    return status;
                }
                catch (RebuildException e)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = e.Message };
                }
            },
            api => api
                .WithResponse(200, OpenApiJson.For<ServerRebuildStatus>("Status of the rollback"))
                .WithTag("Status")
                .WithSummary("Roll back the last rebuild")
                .WithDescription("Reverts to the previous slot after a successful rebuild. When the rebuild migrated the database schema, the pre-rebuild backup is restored first (discarding data written since cutover); otherwise the previous slot is relaunched with no restore. Then this instance stops so the previous slot binds.")
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            // Settings
            app.Get("/api/v1/settings", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                return await BuildSettingsResponseAsync(req.CancellationToken).ConfigureAwait(false);
            },
            api => api
                .WithTag("Settings")
                .WithSummary("Get server settings")
                .WithDescription("Returns current server settings including ports, agent configuration, and system paths.")
                .WithResponse(200, OpenApiJson.For<ServerSettings>("Server settings")));

            app.Put<SettingsUpdateRequest>("/api/v1/settings", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                RemovedRequestNames.EnsureNoPermissionSettings(req.Http.Request.DataAsString);
                using SettingsUpdateLease? settingsLease = UsageSelectionConfiguration == null ? null
                    : await UsageSelectionConfiguration.AcquireUpdateAsync(req.CancellationToken).ConfigureAwait(false);
                SettingsUpdateRequest body;
                try
                {
                    body = JsonSerializer.Deserialize<SettingsUpdateRequest>(req.Http.Request.DataAsString, _jsonOptions)
                        ?? throw new JsonException("Settings object required.");
                }
                catch (JsonException json)
                {
                    JsonValueError described = JsonValueErrorTranslator.Describe(json);
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = described.Message, Data = described };
                }
                catch (ArgumentException invalid) when (invalid.ParamName == nameof(WeathertopSettings.BaseUrl))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(invalid), Data = new { Code = "InvalidWeathertopSettings", Field = "Weathertop.BaseUrl" } };
                }
                catch (ArgumentException invalid)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid usage selection numeric value.", Data = new { Code = "InvalidUsageSelection", Field = invalid.ParamName } };
                }

                // A sent UsageSelection group changes only the members it contains; the rest keep their current values.
                if (body.UsageSelection != null)
                {
                    UsageSelectionPatch? patch = JsonSerializer.Deserialize<UsageSelectionPatchRequest>(req.Http.Request.DataAsString, _jsonOptions)?.UsageSelection;
                    if (patch != null)
                    {
                        try { body.UsageSelection = patch.ApplyTo(_settings.EffectiveUsageSelection); }
                        catch (ArgumentException invalid)
                        {
                            req.Http.Response.StatusCode = 400;
                            return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(invalid), Data = new { Code = "InvalidUsageSelection", Field = "UsageSelection." + invalid.ParamName } };
                        }
                    }
                }

                // A sent Executives group likewise changes only the members it contains.
                if (body.Executives != null)
                {
                    ExecutiveSettingsPatch? executivePatch = JsonSerializer.Deserialize<ExecutiveSettingsPatchRequest>(req.Http.Request.DataAsString, _jsonOptions)?.Executives;
                    if (executivePatch != null)
                    {
                        string? refused = null;
                        try { body.Executives = executivePatch.ApplyTo(_settings.Executives); }
                        catch (ArgumentException invalid) { refused = UserFacingExceptionMessage.For(invalid); }
                        if (refused == null && executivePatch.CaptainPriorities != null)
                            refused = await ExecutiveCaptainSettingsValidator.ValidateAsync(_database, executivePatch.CaptainPriorities, _settings.Executives.CaptainPriorities, _settings.HostedMode, req.CancellationToken).ConfigureAwait(false);
                        if (refused != null)
                        {
                            req.Http.Response.StatusCode = 400;
                            return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = refused, Data = new { Code = "InvalidExecutiveCaptains", Field = "Executives" } };
                        }
                    }
                }

                // A sent RuntimeLogins group likewise changes only the members it contains (Launch included).
                if (body.RuntimeLogins != null)
                {
                    RuntimeLoginSettingsPatch? loginPatch = JsonSerializer.Deserialize<RuntimeLoginSettingsPatchRequest>(req.Http.Request.DataAsString, _jsonOptions)?.RuntimeLogins;
                    if (loginPatch != null)
                    {
                        try { body.RuntimeLogins = loginPatch.ApplyTo(_settings.RuntimeLogins); }
                        catch (ArgumentException invalid)
                        {
                            req.Http.Response.StatusCode = 400;
                            return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(invalid), Data = new { Code = "InvalidRuntimeLogins", Field = "RuntimeLogins." + invalid.ParamName } };
                        }
                    }
                }

                if (body.UsageSelection != null)
                {
                    if (UsageSelectionConfiguration == null)
                    {
                        req.Http.Response.StatusCode = 503;
                        return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Usage selection settings coordinator is unavailable.") { Data = new { Code = "UsageSelectionUnavailable" } };
                    }
                    try { UsageSelectionConfiguration.ValidateUpdate(body.UsageSelection, ctx, body.ExpectedUsageSelectionRevision); }
                    catch (UsageSelectionConfigurationException conflict)
                    {
                        req.Http.Response.StatusCode = 409;
                        return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = conflict.Message, Data = new { conflict.Code, Field = "UsageSelection" } };
                    }
                    catch (ArgumentException invalid)
                    {
                        req.Http.Response.StatusCode = 400;
                        return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = UserFacingExceptionMessage.For(invalid), Data = new { Code = "InvalidUsageSelection", Field = "UsageSelection." + invalid.ParamName } };
                    }
                }

                if (body.Concurrency != null && body.ExpectedConcurrencyRevision.HasValue && body.ExpectedConcurrencyRevision.Value != _settings.ConcurrencyRevision)
                {
                    req.Http.Response.StatusCode = 409;
                    return new ApiErrorResponse
                    {
                        Error = ApiResultEnum.Conflict,
                        Message = "Concurrency settings changed since revision " + body.ExpectedConcurrencyRevision.Value + " (current " + _settings.ConcurrencyRevision + "). Reload settings before retrying.",
                        Data = new { Code = "StaleConcurrencyRevision", Field = "Concurrency", CurrentRevision = _settings.ConcurrencyRevision }
                    };
                }

                // Lists stored in settings are bounded (docs/ENUMERATION.md); checked before anything is applied.
                try
                {
                    CollectionBounds.Validate(body);
                }
                catch (CollectionLimitExceededException limit)
                {
                    return RouteErrorMapper.LimitExceeded(req, limit);
                }

                if (body.DataRetentionDays < 0 || body.RequestHistoryRetentionDays < 0)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Retention days must be non-negative; zero disables expiry." };
                }
                if (body.StageCheckTimeoutMinutes.HasValue && (body.StageCheckTimeoutMinutes.Value < 1 || body.StageCheckTimeoutMinutes.Value > 240))
                {
                    // Checked before anything is applied, so a refused request changes no setting.
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "StageCheckTimeoutMinutes must be between 1 and 240." };
                }
                string? rangeError = null;
                if (body.TimeoutScaleReferenceTokensPerSecond.HasValue && (body.TimeoutScaleReferenceTokensPerSecond.Value < 0 || body.TimeoutScaleReferenceTokensPerSecond.Value > 1000))
                    rangeError = "TimeoutScaleReferenceTokensPerSecond must be between 0 and 1000.";
                else if (body.PromptVariantCompactMaxContextTokens.HasValue && (body.PromptVariantCompactMaxContextTokens.Value < 0 || body.PromptVariantCompactMaxContextTokens.Value > 2097152))
                    rangeError = "PromptVariantCompactMaxContextTokens must be between 0 and 2097152.";
                else if (body.PromptVariantLeanMaxContextTokens.HasValue && (body.PromptVariantLeanMaxContextTokens.Value < 0 || body.PromptVariantLeanMaxContextTokens.Value > 2097152))
                    rangeError = "PromptVariantLeanMaxContextTokens must be between 0 and 2097152.";
                else if (body.MaxModelTimeoutRecoveries.HasValue && (body.MaxModelTimeoutRecoveries.Value < 0 || body.MaxModelTimeoutRecoveries.Value > 10))
                    rangeError = "MaxModelTimeoutRecoveries must be between 0 and 10.";
                else if (body.MaxProcessExitRecoveries.HasValue && (body.MaxProcessExitRecoveries.Value < 0 || body.MaxProcessExitRecoveries.Value > 10))
                    rangeError = "MaxProcessExitRecoveries must be between 0 and 10.";
                else if (body.MaxAdmiralRestartRecoveries.HasValue && (body.MaxAdmiralRestartRecoveries.Value < 1 || body.MaxAdmiralRestartRecoveries.Value > 20))
                    rangeError = "MaxAdmiralRestartRecoveries must be between 1 and 20.";
                else if (body.MaxHostLostRecoveries.HasValue && (body.MaxHostLostRecoveries.Value < 0 || body.MaxHostLostRecoveries.Value > 10))
                    rangeError = "MaxHostLostRecoveries must be between 0 and 10.";
                else if (body.FirstResponseTimeoutMs.HasValue && body.FirstResponseTimeoutMs.Value != 0
                    && (body.FirstResponseTimeoutMs.Value < StageTimeLimits.MinFirstResponseTimeoutMs || body.FirstResponseTimeoutMs.Value > StageTimeLimits.MaxFirstResponseTimeoutMs))
                    rangeError = "FirstResponseTimeoutMs must be 0 (clear) or between 1000 and 1800000.";
                else if (body.StageBudgetMinutes.HasValue && body.StageBudgetMinutes.Value != 0
                    && (body.StageBudgetMinutes.Value < StageTimeLimits.MinStageBudgetMinutes || body.StageBudgetMinutes.Value > StageTimeLimits.MaxStageBudgetMinutes))
                    rangeError = "StageBudgetMinutes must be 0 (clear) or between 1 and 1440.";
                else if (body.FirstResponseTimeoutsPerOverrun.HasValue && (body.FirstResponseTimeoutsPerOverrun.Value < 1 || body.FirstResponseTimeoutsPerOverrun.Value > 10))
                    rangeError = "FirstResponseTimeoutsPerOverrun must be between 1 and 10.";
                else if (body.FirstResponseObservationWindow.HasValue && (body.FirstResponseObservationWindow.Value < 5 || body.FirstResponseObservationWindow.Value > 1000))
                    rangeError = "FirstResponseObservationWindow must be between 5 and 1000.";
                else if (body.StageDurationObservationWindow.HasValue && (body.StageDurationObservationWindow.Value < 5 || body.StageDurationObservationWindow.Value > 1000))
                    rangeError = "StageDurationObservationWindow must be between 5 and 1000.";
                else if (body.ArchitectSliceCapSmall.HasValue && (body.ArchitectSliceCapSmall.Value < 1 || body.ArchitectSliceCapSmall.Value > 50))
                    rangeError = "ArchitectSliceCapSmall must be between 1 and 50.";
                else if (body.ArchitectSliceCapMedium.HasValue && (body.ArchitectSliceCapMedium.Value < 1 || body.ArchitectSliceCapMedium.Value > 50))
                    rangeError = "ArchitectSliceCapMedium must be between 1 and 50.";
                else if (body.ArchitectSliceCapLarge.HasValue && (body.ArchitectSliceCapLarge.Value < 1 || body.ArchitectSliceCapLarge.Value > 50))
                    rangeError = "ArchitectSliceCapLarge must be between 1 and 50.";
                else if (body.MaxParallelSlices.HasValue && (body.MaxParallelSlices.Value < 0 || body.MaxParallelSlices.Value > 20))
                    rangeError = "MaxParallelSlices must be between 0 and 20.";
                if (rangeError != null)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = rangeError };
                }
                if (body.BlackBox != null)
                {
                    // Storage secrets come back from GET masked; a masked value keeps the stored secret. The target's settings
                    // are validated before anything is applied (missing bucket, bad endpoint, unknown target).
                    Armada.Core.BlackBox.BlackBoxSettingsSecrets.KeepMasked(body.BlackBox, _settings.BlackBox, RedactedSecret);
                    List<string> storageErrors = Armada.Core.BlackBox.Storage.BlackBoxStorageSettingsValidator.Validate(body.BlackBox.Storage);
                    if (storageErrors.Count > 0)
                    {
                        req.Http.Response.StatusCode = 400;
                        return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid black box storage settings: " + String.Join(" ", storageErrors) };
                    }
                }
                if (body.DataRetentionDays.HasValue) _settings.DataRetentionDays = body.DataRetentionDays.Value;
                if (body.RequestHistoryRetentionDays.HasValue) _settings.RequestHistoryRetentionDays = body.RequestHistoryRetentionDays.Value;

                if (body.AdmiralPort.HasValue)
                    _settings.AdmiralPort = body.AdmiralPort.Value;

                if (body.McpPort.HasValue)
                    _settings.McpPort = body.McpPort.Value;

                if (body.MaxCaptains.HasValue)
                    _settings.MaxCaptains = body.MaxCaptains.Value;

                if (body.HeartbeatIntervalSeconds.HasValue)
                    _settings.HeartbeatIntervalSeconds = body.HeartbeatIntervalSeconds.Value;

                if (body.StallThresholdMinutes.HasValue)
                    _settings.StallThresholdMinutes = body.StallThresholdMinutes.Value;

                if (body.StageCheckTimeoutMinutes.HasValue)
                    _settings.StageCheckTimeoutMinutes = body.StageCheckTimeoutMinutes.Value;




                if (body.LandingMode.HasValue)
                    _settings.LandingMode = body.LandingMode.Value;

                if (body.SelfVesselId != null)
                    _settings.SelfVesselId = String.IsNullOrWhiteSpace(body.SelfVesselId) ? null : body.SelfVesselId.Trim();

                if (body.RebuildSlotRetentionCount.HasValue)
                    _settings.RebuildSlotRetentionCount = body.RebuildSlotRetentionCount.Value;

                if (body.RequireHarborForLaunch.HasValue)
                    _settings.RequireHarborForLaunch = body.RequireHarborForLaunch.Value;

                if (body.BlockDependentsOfFailedStages.HasValue)
                    _settings.BlockDependentsOfFailedStages = body.BlockDependentsOfFailedStages.Value;

                if (body.OutputRepairNormalizerCaptainId != null)
                    _settings.OutputRepairNormalizerCaptainId = String.IsNullOrWhiteSpace(body.OutputRepairNormalizerCaptainId) ? null : body.OutputRepairNormalizerCaptainId.Trim();

                if (body.TimeoutScaleReferenceTokensPerSecond.HasValue) _settings.TimeoutScaleReferenceTokensPerSecond = body.TimeoutScaleReferenceTokensPerSecond.Value;
                if (body.PromptVariantCompactMaxContextTokens.HasValue) _settings.PromptVariantCompactMaxContextTokens = body.PromptVariantCompactMaxContextTokens.Value;
                if (body.PromptVariantLeanMaxContextTokens.HasValue) _settings.PromptVariantLeanMaxContextTokens = body.PromptVariantLeanMaxContextTokens.Value;
                if (body.MergeQueueRequeueLimit.HasValue) _settings.MergeQueueRequeueLimit = body.MergeQueueRequeueLimit.Value;
                if (body.MergeQueueBatchSize.HasValue) _settings.MergeQueueBatchSize = body.MergeQueueBatchSize.Value;
                if (body.MergeQueueLeaseSeconds.HasValue) _settings.MergeQueueLeaseSeconds = body.MergeQueueLeaseSeconds.Value;
                if (body.UnclassifiedResumeLimit.HasValue) _settings.UnclassifiedResumeLimit = body.UnclassifiedResumeLimit.Value;
                if (body.JudgeReworkRounds.HasValue) _settings.JudgeReworkRounds = body.JudgeReworkRounds.Value;
                if (body.MaxTierUps.HasValue) _settings.MaxTierUps = body.MaxTierUps.Value;
                if (body.MaxModelTimeoutRecoveries.HasValue) _settings.MaxModelTimeoutRecoveries = body.MaxModelTimeoutRecoveries.Value;
                if (body.MaxProcessExitRecoveries.HasValue) _settings.MaxProcessExitRecoveries = body.MaxProcessExitRecoveries.Value;
                if (body.MaxAdmiralRestartRecoveries.HasValue) _settings.MaxAdmiralRestartRecoveries = body.MaxAdmiralRestartRecoveries.Value;
                if (body.MaxHostLostRecoveries.HasValue) _settings.MaxHostLostRecoveries = body.MaxHostLostRecoveries.Value;
                if (body.FirstResponseTimeoutMs.HasValue) _settings.FirstResponseTimeoutMs = body.FirstResponseTimeoutMs.Value == 0 ? null : body.FirstResponseTimeoutMs.Value;
                if (body.StageBudgetMinutes.HasValue) _settings.StageBudgetMinutes = body.StageBudgetMinutes.Value == 0 ? null : body.StageBudgetMinutes.Value;
                if (body.StageOverrunAction.HasValue) _settings.StageOverrunAction = body.StageOverrunAction.Value;
                if (body.DispatchRouting.HasValue) _settings.DispatchRouting = body.DispatchRouting.Value;
                if (body.FirstResponseTimeoutsPerOverrun.HasValue) _settings.FirstResponseTimeoutsPerOverrun = body.FirstResponseTimeoutsPerOverrun.Value;
                if (body.FirstResponseObservationWindow.HasValue) _settings.FirstResponseObservationWindow = body.FirstResponseObservationWindow.Value;
                if (body.StageDurationObservationWindow.HasValue) _settings.StageDurationObservationWindow = body.StageDurationObservationWindow.Value;
                if (body.ArchitectSliceCapSmall.HasValue) _settings.ArchitectSliceCapSmall = body.ArchitectSliceCapSmall.Value;
                if (body.ArchitectSliceCapMedium.HasValue) _settings.ArchitectSliceCapMedium = body.ArchitectSliceCapMedium.Value;
                if (body.ArchitectSliceCapLarge.HasValue) _settings.ArchitectSliceCapLarge = body.ArchitectSliceCapLarge.Value;
                if (body.StageInstructionsByReference.HasValue) _settings.StageInstructionsByReference = body.StageInstructionsByReference.Value;
                if (body.MaxParallelSlices.HasValue) _settings.MaxParallelSlices = body.MaxParallelSlices.Value;
                if (body.TierUpOnOpenEndpointBreaker.HasValue) _settings.TierUpOnOpenEndpointBreaker = body.TierUpOnOpenEndpointBreaker.Value;
                if (body.RoutingData != null) _settings.RoutingData = body.RoutingData;
                if (body.Verification != null) _settings.Verification = body.Verification;
                if (body.RuntimeLogins != null)
                {
                    _settings.RuntimeLogins = body.RuntimeLogins;
                    RuntimeLoginsChanged?.Invoke(_settings.RuntimeLogins);
                }

                if (body.Concurrency != null)
                {
                    // Applied in place: admission, hierarchy validation and retention read this object on every use.
                    IReadOnlyList<string> adjustments = body.Concurrency.ApplyTo(_settings.Concurrency, out bool concurrencyChanged);
                    foreach (string adjustment in adjustments) _logging.Info(_Header + adjustment);
                    if (concurrencyChanged) _settings.ConcurrencyRevision = _settings.ConcurrencyRevision + 1;
                }
                if (body.Import != null)
                    _settings.Import = body.Import;
                if (body.FleetActions != null)
                    _settings.FleetActions = body.FleetActions;
                if (body.RepositoryHealth != null)
                    _settings.RepositoryHealth = body.RepositoryHealth;
                if (body.Storage != null) _settings.Storage = body.Storage;
                Armada.Core.Settings.BlackBoxRetentionSettings? previousBlackBoxRetention = null;
                if (body.BlackBox != null)
                {
                    // Applied in place: the black box runtime holds this settings object, so replacing it would leave the
                    // stores, garbage collector and capture on the old values.
                    previousBlackBoxRetention = _settings.BlackBox.Retention.Clone();
                    _settings.BlackBox.CopyFrom(body.BlackBox);
                }
                if (body.Retention != null)
                {
                    // A client of 1.x does not know the fields 2.0.0 added, and must not reset them by saving the others.
                    JsonNode? sent = JsonNode.Parse(req.Http.Request.DataAsString, new JsonNodeOptions { PropertyNameCaseInsensitive = true })?[nameof(body.Retention)];
                    if (sent?[nameof(RetentionSettings.AgentAuditRetentionDays)] == null) body.Retention.AgentAuditRetentionDays = _settings.Retention.AgentAuditRetentionDays;
                    if (sent?[nameof(RetentionSettings.InboxItemRetentionDays)] == null) body.Retention.InboxItemRetentionDays = _settings.Retention.InboxItemRetentionDays;
                    if (sent?[nameof(RetentionSettings.WakeRetentionDays)] == null) body.Retention.WakeRetentionDays = _settings.Retention.WakeRetentionDays;
                    if (sent?[nameof(RetentionSettings.TriggerFireRetentionDays)] == null) body.Retention.TriggerFireRetentionDays = _settings.Retention.TriggerFireRetentionDays;
                    if (sent?[nameof(RetentionSettings.NotificationDeliveryRetentionDays)] == null) body.Retention.NotificationDeliveryRetentionDays = _settings.Retention.NotificationDeliveryRetentionDays;
                    if (sent?[nameof(RetentionSettings.ReportArchiveAfterDays)] == null) body.Retention.ReportArchiveAfterDays = _settings.Retention.ReportArchiveAfterDays;
                    if (sent?[nameof(RetentionSettings.ReportDeleteAfterDays)] == null) body.Retention.ReportDeleteAfterDays = _settings.Retention.ReportDeleteAfterDays;
                    _settings.Retention = body.Retention;
                }
                if (body.Permissions != null)
                    _settings.Permissions = body.Permissions;
                if (body.Executives != null)
                    _settings.Executives = body.Executives;
                if (body.Conversations != null)
                    _settings.Conversations = body.Conversations;
                if (body.UsageCapture != null)
                {
                    // UsageAccessService and passive header handlers retain this object. Apply in place,
                    // so the global switch and bounds take effect on every existing request path.
                    UsageCaptureSettings incoming = body.UsageCapture;
                    UsageCaptureSettings current = _settings.UsageCapture;
                    current.Enabled = incoming.Enabled;
                    current.MinimumIntervalSeconds = incoming.MinimumIntervalSeconds;
                    current.AllowPtyFallback = incoming.AllowPtyFallback;
                    current.ProbeTimeoutSeconds = incoming.ProbeTimeoutSeconds;
                    current.MaximumConcurrentProbes = incoming.MaximumConcurrentProbes;
                    current.MaximumConcurrentProbesPerHost = incoming.MaximumConcurrentProbesPerHost;
                    current.MaximumBackoffSeconds = incoming.MaximumBackoffSeconds;
                    current.MaximumExcerptBytes = incoming.MaximumExcerptBytes;
                    current.RawSnapshotRetentionDays = incoming.RawSnapshotRetentionDays;
                    current.RollupRetentionDays = incoming.RollupRetentionDays;
                }
                if (body.Weathertop != null)
                {
                    // Applied in place: the pricing service holds this object.
                    _settings.Weathertop.CopyFrom(body.Weathertop);
                }
                if (body.Push != null)
                {
                    // The access token comes back from GET redacted; a redacted value keeps the stored token.
                    PushSettings incomingPush = body.Push;
                    if (incomingPush.ExpoAccessToken == RedactedSecret)
                        incomingPush.ExpoAccessToken = _settings.Push.ExpoAccessToken;
                    else if (String.IsNullOrWhiteSpace(incomingPush.ExpoAccessToken))
                        incomingPush.ExpoAccessToken = null;
                    SettingsSecretSlot.KeepReferences(incomingPush, _settings.Push);
                    _settings.Push = incomingPush;
                }

                bool remoteControlChanged = body.RemoteControl != null;
                if (remoteControlChanged)
                {
                    // Secrets come back from GET redacted; a redacted (or omitted) value keeps the stored secret.
                    RemoteControlSettings incoming = body.RemoteControl!;
                    if (incoming.EnrollmentToken == RedactedSecret)
                        incoming.EnrollmentToken = _settings.RemoteControl.EnrollmentToken;
                    if (incoming.Password == RedactedSecret)
                        incoming.Password = _settings.RemoteControl.Password;
                    SettingsSecretSlot.KeepReferences(incoming, _settings.RemoteControl);
                    _settings.RemoteControl = incoming;
                }

                if (SettingsSecrets != null && (body.BlackBox != null || body.Push != null || body.RemoteControl != null))
                {
                    // The vault has the value before the file is written without it.
                    string? problem = null;
                    try
                    {
                        await SettingsSecrets.StoreChangedAsync(req.CancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception refused) when (refused is ArgumentException || refused is InvalidOperationException)
                    {
                        problem = refused.Message;
                    }
                    catch (Armada.Core.Security.MasterKeyUnavailableException unavailable)
                    {
                        problem = unavailable.Message;
                    }

                    if (problem != null)
                    {
                        // What could not be stored is still written to the file, so nothing is lost.
                        await _settings.SaveAsync().ConfigureAwait(false);
                        req.Http.Response.StatusCode = 400;
                        return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "A secret of the settings was not stored in the vault: " + problem };
                    }
                }

                if (body.UsageSelection != null)
                {
                    try
                    {
                        await UsageSelectionConfiguration!.ApplyUnderLeaseAsync(settingsLease!, body.UsageSelection, ctx,
                            body.ExpectedUsageSelectionRevision, req.CancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception error) when (error is IOException || error is System.Data.Common.DbException)
                    {
                        req.Http.Response.StatusCode = 503;
                        return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Captain selection settings could not be persisted. Reload settings before retrying.");
                    }
                }
                else await _settings.SaveAsync().ConfigureAwait(false);

                if (body.UsageCapture != null && OnUsageCaptureSettingsChanged != null)
                    await OnUsageCaptureSettingsChanged().ConfigureAwait(false);

                if (body.Weathertop != null) OnWeathertopSettingsChanged?.Invoke();

                if (body.BlackBox != null && BlackBox != null)
                    _ = BlackBox.ApplySettingsChanged(previousBlackBoxRetention);

                if (remoteControlChanged && _onRemoteControlSettingsChanged != null)
                    await _onRemoteControlSettingsChanged().ConfigureAwait(false);

                _logging.Info(_Header + "settings updated via API");

                ServerSettings updated = await BuildSettingsResponseAsync(req.CancellationToken).ConfigureAwait(false);
                if (body.Executives != null && updated.ExecutiveCaptainsWarning != null) _logging.Warn(_Header + updated.ExecutiveCaptainsWarning);
                return updated;
            },
            api => api
                .WithTag("Settings")
                .WithSummary("Update server settings")
                .WithRequestBody(OpenApiJson.BodyFor<SettingsUpdateRequest>("The settings to change; members left out keep their values", true))
                .WithResponse(200, OpenApiJson.For<ServerSettings>("Server settings including effective usage-selection policy, revision and capabilities"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Usage selection revision/source/capability conflict"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Usage selection persistence unavailable"))
                .WithDescription("Accepts partial update of editable settings. Validates values and persists to settings file. UsageSelection changes only the members sent (omitted members keep their current values), defaults to Observe/FirstAvailable, supports FirstAvailable/MostRemainingAllowance/MostUsedAllowance, applies live, and optionally checks ExpectedUsageSelectionRevision (409 on stale revision). Concurrency likewise changes only the members sent, clamps each value to its bounds (the captain defaults to MaxCaptainConcurrency), applies live, bumps ConcurrencyRevision when an effective value changes, and optionally checks ExpectedConcurrencyRevision (409 with Data.Code StaleConcurrencyRevision). Environment overrides are read-only; Enforce is refused until capability metadata reports availability. Numeric bounds clamp; invalid enum/non-finite values and cross-field bounds return 400 before mutation. UsageCapture omission/null preserves the group; a supplied object replaces it using defaults for omitted members. Invalid field types return 400 before mutation. UsageCapture numeric bounds clamp: MinimumIntervalSeconds 60..86400, ProbeTimeoutSeconds 1..300, MaximumConcurrentProbes/MaximumConcurrentProbesPerHost 1..64, MaximumBackoffSeconds 60..86400, MaximumExcerptBytes 256..65536, RawSnapshotRetentionDays 1..365, RollupRetentionDays 7..1825. Lists are bounded: Import.AllowedRoots, Import.ExcludedDirectoryNames and FleetActions.OfflineHarborIds hold at most 256 entries each (400 with Data.Code CollectionLimitExceeded otherwise); RepositoryHealth.ScoredCriteria and Push.Categories keep one entry per defined value. Weathertop (Enabled, BaseUrl, RefreshIntervalMinutes, RequestTimeoutSeconds) replaces the group when supplied and applies live: enabling starts fetching rate cards, disabling stops and clears them, and a BaseUrl change refetches; BaseUrl must be an absolute http or https URL (400 whose message names Weathertop BaseUrl), RefreshIntervalMinutes clamps to 5..10080 and RequestTimeoutSeconds to 1..120."));

            app.Post("/api/v1/server/reset", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                _logging.Warn(_Header + "factory reset requested via API");

                try
                {
                    return await new FactoryResetService(_database, _settings, _logging).ResetAsync(req.Http.Token).ConfigureAwait(false);
                }
                catch (FactoryResetRefusedException ex)
                {
                    req.Http.Response.StatusCode = ex.StatusCode;
                    ApiResultEnum error = ex.StatusCode == 400 ? ApiResultEnum.BadRequest : ex.StatusCode == 409 ? ApiResultEnum.Conflict : ApiResultEnum.InternalError;
                    return new ApiErrorResponse { Error = error, Message = ex.Message, Data = ex.Detail };
                }
            },
            api => api
                .WithTag("Settings")
                .WithSummary("Factory reset")
                .WithDescription("Resets the SQLite database to a new one (copied over the open database, never deleted under it) and deletes the docks, repos and logs directories, in that order. Preserves the settings file. Restart Armada afterwards to create the default administrator again. Refused with 400 (Data.Code FactoryResetSqliteOnly) on PostgreSQL, where nothing is deleted, and with 409 (FactoryResetWorkRunning) while a captain is working. A step that fails answers 500 (FactoryResetIncomplete) with what was already reset in Data.Deleted.")
                .WithResponse(200, OpenApiJson.For<ServerResetResult>("What was deleted"))
                .WithResponse(400, OpenApiJson.For<ApiErrorResponse>("The database is not SQLite; nothing was deleted"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A captain is working; nothing was deleted"))
                .WithResponse(500, OpenApiJson.For<ApiErrorResponse>("A step failed; Data says what was already reset")));
        }

        /// <summary>
        /// Launch a replacement Admiral process that waits for this one to exit, then stop this one so the port frees.
        /// </summary>
        /// <param name="header">Log header.</param>
        /// <returns>True when the replacement was launched and this instance is stopping.</returns>
        private async Task<bool> RestartThisProcessAsync(string header)
        {
            ReplacementCommand? replacement = await ResolveRestartCommandAsync().ConfigureAwait(false);
            if (replacement == null || !ReplacementProcessLauncher.Launch(replacement, _logging, _HeaderRestart)) return false;

            _logging.Info(header + "restart requested via API; replacement process launched");
            _ = Task.Run(async () =>
            {
                // Give the replacement a moment to spawn and register the predecessor wait, then stop
                // this instance so the port frees for the replacement to bind.
                await Task.Delay(500).ConfigureAwait(false);
                _stopCallback();
            });
            return true;
        }

        private async Task<ReplacementCommand?> ResolveRestartCommandAsync()
        {
            // Prefer the build named by the active slot pointer so a restart after a rebuild comes up on the new
            // build (its apphost, or its Armada.Server.dll through the dotnet host). Fall back to the running process
            // when no slot pointer is present (a classic non-slot install): the same native executable, or the same
            // dotnet host and server assembly, with the same arguments.
            try
            {
                string? currentSlot = await _slots.ReadCurrentAsync().ConfigureAwait(false);
                if (!String.IsNullOrWhiteSpace(currentSlot))
                {
                    string slotExe = _slots.GetSlotExecutablePath(currentSlot!);
                    ReplacementCommand? slotCommand = ReplacementProcessLauncher.BuildForServerExecutable(slotExe);
                    if (slotCommand != null) return slotCommand;
                    _logging.Warn(_HeaderRestart + "current slot '" + currentSlot + "' has no executable at " + slotExe + " and no " + ReplacementProcessLauncher.ServerAssemblyFileName + "; falling back to the running process");
                }
            }
            catch (Exception e)
            {
                _logging.Warn(_HeaderRestart + "could not resolve the current slot; falling back to the running process: " + e.Message);
            }

            ReplacementCommand? command = ReplacementProcessLauncher.BuildForCurrentProcess();
            if (command == null) _logging.Warn(_HeaderRestart + "could not determine how this process was started (" + (Environment.ProcessPath ?? "no process path") + "); restart aborted");
            return command;
        }

        internal const string RedactedSecret = "********";

        private static RemoteControlSettings RedactRemoteControl(RemoteControlSettings source)
        {
            RemoteControlSettings copy = JsonSerializer.Deserialize<RemoteControlSettings>(JsonSerializer.Serialize(source)) ?? new RemoteControlSettings();
            if (!String.IsNullOrEmpty(source.Password)) copy.Password = RedactedSecret;
            if (!String.IsNullOrEmpty(source.EnrollmentToken)) copy.EnrollmentToken = RedactedSecret;
            return copy;
        }

        private static PushSettings RedactPush(PushSettings source)
        {
            PushSettings copy = new PushSettings();
            copy.Enabled = source.Enabled;
            copy.Categories = new List<PushCategoryEnum>(source.Categories);
            copy.MaxPerUserPerMinute = source.MaxPerUserPerMinute;
            copy.DedupeWindowSeconds = source.DedupeWindowSeconds;
            copy.MaxDevicesPerUser = source.MaxDevicesPerUser;
            copy.ExpoAccessTokenSecret = source.ExpoAccessTokenSecret;
            copy.ExpoAccessToken = String.IsNullOrEmpty(source.ExpoAccessToken) ? null : RedactedSecret;
            return copy;
        }

        private async Task<ServerSettings> BuildSettingsResponseAsync(CancellationToken token)
        {
            UsageSelectionConfiguration usageSelection = UsageSelectionConfiguration?.Read() ?? new UsageSelectionConfiguration
            {
                Settings = _settings.EffectiveUsageSelection.Copy(), Revision = _settings.UsageSelectionRevision,
                Capabilities = new UsageSelectionCapabilities { ObserveAvailable = false, AppliedLive = false }
            };
            return new ServerSettings
            {
                DataRetentionDays = _settings.DataRetentionDays,
                RequestHistoryRetentionDays = _settings.RequestHistoryRetentionDays,
                UsageCapture = _settings.UsageCapture,
                UsageSelection = usageSelection.Settings,
                UsageSelectionRevision = usageSelection.Revision,
                UsageSelectionCapabilities = usageSelection.Capabilities,
                Concurrency = _settings.Concurrency,
                ConcurrencyRevision = _settings.ConcurrencyRevision,
                AdmiralPort = _settings.AdmiralPort,
                McpPort = _settings.McpPort,
                MaxCaptains = _settings.MaxCaptains,
                HeartbeatIntervalSeconds = _settings.HeartbeatIntervalSeconds,
                StallThresholdMinutes = _settings.StallThresholdMinutes,
                StageCheckTimeoutMinutes = _settings.StageCheckTimeoutMinutes,
                LandingMode = _settings.LandingMode ?? LandingModeEnum.MergeAndPush,
                DataDirectory = _settings.DataDirectory,
                DatabasePath = _settings.DatabasePath,
                LogDirectory = _settings.LogDirectory,
                DocksDirectory = _settings.DocksDirectory,
                ReposDirectory = _settings.ReposDirectory,
                SelfVesselId = _settings.SelfVesselId,
                RebuildSlotRetentionCount = _settings.RebuildSlotRetentionCount,
                RequireHarborForLaunch = _settings.RequireHarborForLaunch,
                BlockDependentsOfFailedStages = _settings.BlockDependentsOfFailedStages,
                OutputRepairNormalizerCaptainId = _settings.OutputRepairNormalizerCaptainId ?? "",
                TimeoutScaleReferenceTokensPerSecond = _settings.TimeoutScaleReferenceTokensPerSecond,
                PromptVariantCompactMaxContextTokens = _settings.PromptVariantCompactMaxContextTokens,
                PromptVariantLeanMaxContextTokens = _settings.PromptVariantLeanMaxContextTokens,
                MergeQueueRequeueLimit = _settings.MergeQueueRequeueLimit,
                MergeQueueBatchSize = _settings.MergeQueueBatchSize,
                MergeQueueLeaseSeconds = _settings.MergeQueueLeaseSeconds,
                UnclassifiedResumeLimit = _settings.UnclassifiedResumeLimit,
                JudgeReworkRounds = _settings.JudgeReworkRounds,
                MaxTierUps = _settings.MaxTierUps,
                MaxModelTimeoutRecoveries = _settings.MaxModelTimeoutRecoveries,
                MaxProcessExitRecoveries = _settings.MaxProcessExitRecoveries,
                MaxAdmiralRestartRecoveries = _settings.MaxAdmiralRestartRecoveries,
                MaxHostLostRecoveries = _settings.MaxHostLostRecoveries,
                FirstResponseTimeoutMs = _settings.FirstResponseTimeoutMs,
                StageBudgetMinutes = _settings.StageBudgetMinutes,
                StageOverrunAction = _settings.StageOverrunAction,
                DispatchRouting = _settings.DispatchRouting,
                FirstResponseTimeoutsPerOverrun = _settings.FirstResponseTimeoutsPerOverrun,
                FirstResponseObservationWindow = _settings.FirstResponseObservationWindow,
                StageDurationObservationWindow = _settings.StageDurationObservationWindow,
                ArchitectSliceCapSmall = _settings.ArchitectSliceCapSmall,
                ArchitectSliceCapMedium = _settings.ArchitectSliceCapMedium,
                ArchitectSliceCapLarge = _settings.ArchitectSliceCapLarge,
                StageInstructionsByReference = _settings.StageInstructionsByReference,
                MaxParallelSlices = _settings.MaxParallelSlices,
                TierUpOnOpenEndpointBreaker = _settings.TierUpOnOpenEndpointBreaker,
                RoutingData = _settings.RoutingData,
                Verification = _settings.Verification,
                RuntimeLogins = _settings.RuntimeLogins,
                RemoteControl = RedactRemoteControl(_settings.RemoteControl),
                Import = _settings.Import,
                FleetActions = _settings.FleetActions,
                RepositoryHealth = _settings.RepositoryHealth,
                Retention = _settings.Retention,
                Storage = _settings.Storage,
                BlackBox = Armada.Core.BlackBox.BlackBoxSettingsSecrets.Mask(_settings.BlackBox, RedactedSecret),
                Permissions = _settings.Permissions,
                Executives = _settings.Executives,
                ExecutiveCaptainsWarning = await ExecutiveCaptainSettingsValidator.FindWarningAsync(_database, _settings, token).ConfigureAwait(false),
                Conversations = _settings.Conversations,
                Push = RedactPush(_settings.Push),
                Weathertop = _settings.Weathertop,
                A2A = _settings.A2A
            };
        }

        private RemoteTunnelStatus BuildRemoteTunnelStatus()
        {
            return _getRemoteTunnelStatus?.Invoke() ?? new RemoteTunnelStatus
            {
                Enabled = _settings.RemoteControl.Enabled,
                State = _settings.RemoteControl.Enabled ? RemoteTunnelStateEnum.Disconnected : RemoteTunnelStateEnum.Disabled,
                TunnelUrl = _settings.RemoteControl.TunnelUrl
            };
        }
    }
}
