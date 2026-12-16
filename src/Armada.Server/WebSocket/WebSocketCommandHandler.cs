namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Handles all WebSocket command actions, extracted from the ArmadaWebSocketHub command route.
    /// </summary>
    public class WebSocketCommandHandler
    {
        private readonly IAdmiralService _Admiral;
        private readonly PersonaWriteService _PersonaWrites;
        private readonly DatabaseDriver _Database;
        private readonly IMergeQueueService _MergeQueue;
        private readonly ArmadaSettings? _Settings;
        private readonly IRepositoryInspector? _Git;
        private readonly Action? _OnStop;
        private readonly JsonSerializerOptions _JsonOptions;
        private readonly Action<Mission, string?> _BroadcastMissionChange;
        private readonly Action<Voyage, string?> _BroadcastVoyageChange;

        /// <summary>
        /// CLI permission service for the CLI permission commands, or null (the commands then answer Unavailable).
        /// </summary>
        public CliPermissionService? CliPermissions { get; set; } = null;

        /// <summary>
        /// Mission service for restart_mission (pipeline-aware restart), or null (the command then answers Unavailable).
        /// </summary>
        public IMissionService? Missions { get; set; } = null;

        /// <summary>
        /// Runtime login access for list_runtime_logins, get_runtime_login and verify_runtime_login, or null (the
        /// commands then answer Unavailable).
        /// </summary>
        public RuntimeLoginAccessService? RuntimeLogins { get; set; } = null;

        /// <summary>
        /// Black box service for blackbox.get, blackbox.brief and blackbox.list, or null (the commands then answer
        /// Unavailable).
        /// </summary>
        public Armada.Core.BlackBox.IBlackBoxService? BlackBox { get; set; } = null;

        /// <summary>
        /// Black box capture for the operator actions of delete_vessel (step VesselDeleted) and transition_mission_status
        /// (step OperatorTransition), or null.
        /// </summary>
        public Armada.Core.BlackBox.IBlackBoxCapture? BlackBoxCapture { get; set; } = null;

        /// <summary>
        /// Instantiate the command handler.
        /// </summary>
        /// <param name="admiral">Admiral service for command handling.</param>
        /// <param name="database">Database driver for data access.</param>
        /// <param name="mergeQueue">Merge queue service.</param>
        /// <param name="settings">Optional Armada settings for log/diff paths.</param>
        /// <param name="git">Optional git service for diff generation.</param>
        /// <param name="onStop">Optional callback invoked when stop_server is requested.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        /// <param name="broadcastMissionChange">Callback to broadcast mission state changes.</param>
        /// <param name="broadcastVoyageChange">Callback to broadcast voyage state changes.</param>
        public WebSocketCommandHandler(
            IAdmiralService admiral,
            DatabaseDriver database,
            IMergeQueueService mergeQueue,
            ArmadaSettings? settings,
            IRepositoryInspector? git,
            Action? onStop,
            JsonSerializerOptions jsonOptions,
            Action<Mission, string?> broadcastMissionChange,
            Action<Voyage, string?> broadcastVoyageChange)
        {
            _Admiral = admiral;
            _PersonaWrites = new PersonaWriteService(database);
            _Database = database;
            _MergeQueue = mergeQueue;
            _Settings = settings;
            _Git = git;
            _OnStop = onStop;
            _JsonOptions = jsonOptions;
            _BroadcastMissionChange = broadcastMissionChange;
            _BroadcastVoyageChange = broadcastVoyageChange;
        }

        /// <summary>
        /// Whether an identity may run a WebSocket command. The command handler operates outside tenant scope (it reads
        /// and writes by id across every tenant, like the server-wide admin tools), so every command, including reads,
        /// requires a global administrator; tenant admins and users use the tenant-scoped REST API instead. This keeps
        /// stop_server, backup, and restore admin-only and makes it impossible for a tenant to touch another tenant's
        /// records through the socket.
        /// </summary>
        /// <param name="auth">Identity of the socket.</param>
        /// <param name="action">Command action.</param>
        /// <returns>True when the command may run.</returns>
        public static bool IsAuthorized(AuthContext? auth, string? action)
        {
            if (auth == null || !auth.IsAuthenticated) return false;
            if (String.IsNullOrWhiteSpace(action)) return false;
            return auth.IsAdmin;
        }

        /// <summary>
        /// Reads all text from a file using FileShare.ReadWrite to avoid locking conflicts with writer processes.
        /// </summary>
        private async Task<string> ReadFileSharedAsync(string path)
        {
            using System.IO.FileStream fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
            using System.IO.StreamReader reader = new System.IO.StreamReader(fs);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Reads all lines from a file using FileShare.ReadWrite to avoid locking conflicts with writer processes.
        /// </summary>
        private async Task<string[]> ReadLinesSharedAsync(string path)
        {
            List<string> lines = new List<string>();
            using System.IO.FileStream fs = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
            using System.IO.StreamReader reader = new System.IO.StreamReader(fs);
            string? line;
            while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                lines.Add(line);
            }
            return lines.ToArray();
        }

        /// <summary>
        /// Handle a WebSocket command by dispatching to the appropriate action.
        /// </summary>
        /// <param name="action">The action string from the command.</param>
        /// <param name="command">The deserialized WebSocket command.</param>
        /// <param name="rawBody">The raw JSON body string for data commands.</param>
        /// <returns>The result object to serialize and send back to the client.</returns>
        public Task<object> HandleCommandAsync(string action, WebSocketCommand command, string rawBody)
        {
            return HandleCommandAsync(action, command, rawBody, null);
        }

        /// <summary>
        /// Handle a command for a known caller (commands that act as the caller, such as CLI permission decisions).
        /// </summary>
        /// <param name="action">Command action.</param>
        /// <param name="command">Parsed command.</param>
        /// <param name="rawBody">Raw message body.</param>
        /// <param name="caller">Caller identity, or null.</param>
        /// <returns>Command result or error.</returns>
        public async Task<object> HandleCommandAsync(string action, WebSocketCommand command, string rawBody, AuthContext? caller)
        {
            try
            {
                return await DispatchCommandAsync(action, command, rawBody, caller).ConfigureAwait(false);
            }
            catch (Exception ex) when (UniqueConstraintViolation.Translate(ex) != null)
            {
                // A taken name (or any unique value) is a Conflict reply for this action, never provider text.
                return WebSocketCommandError.FromException(action, ex);
            }
            catch (CollectionLimitExceededException ex)
            {
                // A collection over its limit (for example a persona's CaptainPriorities) is InvalidArgument naming the
                // field and the limit, never an internal error.
                return WebSocketCommandError.FromException(action, ex);
            }
            catch (HostedModeRefusedException ex)
            {
                // Work a hosted Admiral (1.8.0) will not run on its own host is a Conflict reply, never an internal error.
                return WebSocketCommandError.FromException(action, ex);
            }
        }

        // The repository URL rules (always) and, on a hosted Admiral, no LocalPath or WorkingDirectory from anyone but a
        // global admin (HostedModePolicy). Throws ArgumentException.
        private void EnsureVesselInputAllowed(AuthContext? caller, Vessel incoming, Vessel? existing)
        {
            if (_Settings != null) new HostedModePolicy(_Settings).EnsureVesselInputAllowed(caller, incoming, existing);
            else if (existing == null || !String.Equals(existing.RepoUrl, incoming.RepoUrl, StringComparison.Ordinal)) RepoUrlValidator.Validate(incoming.RepoUrl, false);
        }

        private async Task<object> HandleRuntimeLoginCommandAsync(string action, WebSocketCommand command, AuthContext? caller)
        {
            if (RuntimeLogins == null)
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, "Runtime logins are not available on this server.");
            // Commands run as a global administrator (see IsAuthorized); the caller identity scopes nothing further.
            AuthContext admin = caller ?? new AuthContext { IsAuthenticated = true, IsAdmin = true };
            try
            {
                switch (action)
                {
                    case "list_runtime_logins":
                        RuntimeLoginEnumerateRequest query = new RuntimeLoginEnumerateRequest();
                        if (command.Query != null)
                        {
                            query.PageNumber = command.Query.PageNumber;
                            query.PageSize = command.Query.PageSize;
                            query.Order = command.Query.Order;
                            query.CreatedAfter = command.Query.CreatedAfter;
                            query.CreatedBefore = command.Query.CreatedBefore;
                            query.Status = command.Query.Status;
                        }
                        return new { type = "command.result", action, data = (object)await RuntimeLogins.EnumerateAsync(admin, query).ConfigureAwait(false) };
                    case "get_runtime_login":
                        return new { type = "command.result", action, data = (object)await RuntimeLogins.ReadAsync(admin, command.Id ?? "").ConfigureAwait(false) };
                    default:
                        return new { type = "command.result", action, data = (object)await RuntimeLogins.VerifyAsync(admin, command.Id ?? "").ConfigureAwait(false) };
                }
            }
            catch (RuntimeLoginOperationsUnavailableException ex)
            {
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, ex.Message);
            }
            catch (RuntimeLoginUnavailableException ex)
            {
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, ex.Message);
            }
            catch (KeyNotFoundException)
            {
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.NotFound, "Runtime login not found");
            }
            catch (ArgumentException ex)
            {
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.InvalidArgument, UserFacingExceptionMessage.For(ex));
            }
        }

        private async Task<object> DispatchCommandAsync(string action, WebSocketCommand command, string rawBody, AuthContext? caller)
        {
            // Only the declared surface is dispatched; an action handled below but missing from WebSocketSurface is a bug
            // that the API contract test catches.
            if (!WebSocketSurface.IsCommandAction(action))
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.UnknownAction, "Unknown action: " + action);

            switch (action)
            {
                // ── Status & Control ──────────────────────────────────────

                case "status":
                    ArmadaStatus cmdStatus = await _Admiral.GetStatusAsync().ConfigureAwait(false);
                    return new { type = "command.result", action = "status", data = (object)cmdStatus };

                case "stop_captain":
                    string captainId = command.CaptainId ?? "";
                    await _Admiral.RecallCaptainAsync(captainId, new OperatorStopContext(OperatorStopContext.SourceWebSocketStopCaptain, caller?.UserId)).ConfigureAwait(false);
                    return new { type = "command.result", action = "stop_captain", data = (object)new { status = "stopped", captainId = captainId } };

                case "stop_all":
                    await _Admiral.RecallAllAsync(new OperatorStopContext(OperatorStopContext.SourceWebSocketStopAll, caller?.UserId)).ConfigureAwait(false);
                    return new { type = "command.result", action = "stop_all", data = (object)new { status = "all_stopped" } };

                case "stop_server":
                    if (_OnStop != null)
                    {
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(500).ConfigureAwait(false);
                            _OnStop();
                        });
                    }
                    return new { type = "command.result", action = "stop_server", data = (object)new { status = "shutting_down" } };

                // ── Fleet actions ──────────────────────────────────────────

                case "list_fleets":
                    EnumerationQuery fleetQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch fleetSw = Stopwatch.StartNew();
                    EnumerationResult<Fleet> fleetResult = await _Database.Fleets.EnumerateAsync(fleetQuery).ConfigureAwait(false);
                    fleetResult.TotalMs = Math.Round(fleetSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_fleets", data = (object)fleetResult };

                case "get_fleet":
                    string getFleetId = command.Id ?? "";
                    Fleet? foundFleet = await _Database.Fleets.ReadAsync(getFleetId).ConfigureAwait(false);
                    if (foundFleet == null)
                        return WebSocketCommandError.Create("get_fleet", WebSocketCommandErrorCodeEnum.NotFound, "Fleet not found");
                    else
                    {
                        // Vessels are not embedded: page them with list_vessels and query.fleetId.
                        EnumerationResult<Vessel> fleetVesselPage = await _Database.Vessels.EnumerateAsync(new EnumerationQuery { FleetId = getFleetId, PageSize = 1 }).ConfigureAwait(false);
                        return new { type = "command.result", action = "get_fleet", data = (object)new FleetDetailResponse { Fleet = foundFleet, VesselCount = fleetVesselPage.TotalRecords } };
                    }

                case "create_fleet":
                    Fleet newFleet = JsonSerializer.Deserialize<WebSocketDataCommand<Fleet>>(rawBody, _JsonOptions)?.Data!;
                    await DuplicateEntityGuard.EnsureFleetNameAvailableAsync(_Database, newFleet).ConfigureAwait(false);
                    newFleet = await _Database.Fleets.CreateAsync(newFleet).ConfigureAwait(false);
                    return new { type = "command.result", action = "create_fleet", data = (object)newFleet };

                case "update_fleet":
                    string updFleetId = command.Id ?? "";
                    Fleet? existFleet = await _Database.Fleets.ReadAsync(updFleetId).ConfigureAwait(false);
                    if (existFleet == null)
                        return WebSocketCommandError.Create("update_fleet", WebSocketCommandErrorCodeEnum.NotFound, "Fleet not found");
                    else
                    {
                        Fleet? updFleetBody = JsonSerializer.Deserialize<WebSocketDataCommand<Fleet>>(rawBody, _JsonOptions)?.Data;
                        if (updFleetBody == null)
                            return WebSocketCommandError.Create("update_fleet", WebSocketCommandErrorCodeEnum.InvalidArgument, "data is required");
                        Fleet updFleet = EntityUpdateMerger.MergeFleet(existFleet, updFleetBody);
                        await DuplicateEntityGuard.EnsureFleetNameAvailableAsync(_Database, updFleet).ConfigureAwait(false);
                        updFleet = await _Database.Fleets.UpdateAsync(updFleet).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_fleet", data = (object)updFleet };
                    }

                case "delete_fleet":
                    string delFleetId = command.Id ?? "";
                    await _Database.Fleets.DeleteAsync(delFleetId).ConfigureAwait(false);
                    return new { type = "command.result", action = "delete_fleet", data = (object)new { status = "deleted" } };

                // ── Vessel actions ─────────────────────────────────────────

                case "list_vessels":
                    EnumerationQuery vesselQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch vesselSw = Stopwatch.StartNew();
                    EnumerationResult<Vessel> vesselResult = await _Database.Vessels.EnumerateAsync(vesselQuery).ConfigureAwait(false);
                    vesselResult.TotalMs = Math.Round(vesselSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_vessels", data = (object)vesselResult };

                case "get_vessel":
                    string getVesselId = command.Id ?? "";
                    Vessel? foundVessel = await _Database.Vessels.ReadAsync(getVesselId).ConfigureAwait(false);
                    if (foundVessel == null)
                        return WebSocketCommandError.Create("get_vessel", WebSocketCommandErrorCodeEnum.NotFound, "Vessel not found");
                    else
                        return new { type = "command.result", action = "get_vessel", data = (object)foundVessel };

                case "create_vessel":
                    Vessel newVessel = JsonSerializer.Deserialize<WebSocketDataCommand<Vessel>>(rawBody, _JsonOptions)?.Data!;
                    using (JsonDocument vesselInput = JsonDocument.Parse(rawBody))
                    {
                        JsonElement data = vesselInput.RootElement.EnumerateObject().First(p => String.Equals(p.Name, "data", StringComparison.OrdinalIgnoreCase)).Value;
                        if (!data.EnumerateObject().Any(p => String.Equals(p.Name, "maxParallelVoyages", StringComparison.OrdinalIgnoreCase)))
                            newVessel.MaxParallelVoyages = _Settings?.Concurrency.DefaultVesselMaxParallelVoyages ?? Armada.Core.Constants.DefaultVesselMaxParallelVoyages;
                        if (!data.EnumerateObject().Any(p => String.Equals(p.Name, "maxParallelMissionsPerVoyage", StringComparison.OrdinalIgnoreCase)))
                            newVessel.MaxParallelMissionsPerVoyage = _Settings?.Concurrency.DefaultVesselMaxParallelMissionsPerVoyage ?? Armada.Core.Constants.DefaultVesselMaxParallelMissionsPerVoyage;
                    }
                    if (String.IsNullOrEmpty(newVessel.RepoUrl))
                        return WebSocketCommandError.Create("create_vessel", WebSocketCommandErrorCodeEnum.InvalidArgument, "repoUrl is required when creating a vessel");
                    newVessel.NormalizeGitHubTokenOverride();
                    try
                    {
                        EnsureVesselInputAllowed(caller, newVessel, null);
                        newVessel.WorkerEnvelope = WorkerEnvelopeRules.Normalize(newVessel.WorkerEnvelope);
                    }
                    catch (ArgumentException envelopeEx)
                    {
                        return WebSocketCommandError.Create("create_vessel", WebSocketCommandErrorCodeEnum.InvalidArgument, UserFacingExceptionMessage.For(envelopeEx));
                    }
                    await DuplicateEntityGuard.EnsureVesselNameAvailableAsync(_Database, newVessel).ConfigureAwait(false);
                    await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, newVessel.TenantId, TenantLimitKindEnum.Vessels).ConfigureAwait(false);
                    newVessel = await _Database.Vessels.CreateAsync(newVessel).ConfigureAwait(false);
                    return new { type = "command.result", action = "create_vessel", data = (object)newVessel };

                case "update_vessel":
                    string updVesselId = command.Id ?? "";
                    Vessel? existVessel = await _Database.Vessels.ReadAsync(updVesselId).ConfigureAwait(false);
                    if (existVessel == null)
                        return WebSocketCommandError.Create("update_vessel", WebSocketCommandErrorCodeEnum.NotFound, "Vessel not found");
                    else
                    {
                        WebSocketDataCommand<VesselReplacementFields>? updVesselFields = JsonSerializer.Deserialize<WebSocketDataCommand<VesselReplacementFields>>(rawBody, _JsonOptions);
                        if (updVesselFields?.Data == null)
                            return WebSocketCommandError.Create("update_vessel", WebSocketCommandErrorCodeEnum.InvalidArgument, "data is required");
                        string? updVesselMissing = VesselReplacementFields.MissingFieldsMessage(updVesselFields.Data, "update_vessel");
                        if (updVesselMissing != null)
                            return WebSocketCommandError.Create("update_vessel", WebSocketCommandErrorCodeEnum.InvalidArgument, updVesselMissing);
                        Vessel? updVesselBody = JsonSerializer.Deserialize<WebSocketDataCommand<Vessel>>(rawBody, _JsonOptions)?.Data;
                        if (updVesselBody == null)
                            return WebSocketCommandError.Create("update_vessel", WebSocketCommandErrorCodeEnum.InvalidArgument, "data is required");
                        Vessel updVessel = EntityUpdateMerger.MergeVessel(existVessel, updVesselBody);
                        try
                        {
                            EnsureVesselInputAllowed(caller, updVessel, existVessel);
                            updVessel.WorkerEnvelope = WorkerEnvelopeRules.Normalize(updVessel.WorkerEnvelope);
                        }
                        catch (ArgumentException envelopeEx)
                        {
                            return WebSocketCommandError.Create("update_vessel", WebSocketCommandErrorCodeEnum.InvalidArgument, UserFacingExceptionMessage.For(envelopeEx));
                        }
                        await DuplicateEntityGuard.EnsureVesselNameAvailableAsync(_Database, updVessel).ConfigureAwait(false);
                        updVessel = await _Database.Vessels.UpdateAsync(updVessel).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_vessel", data = (object)updVessel };
                    }

                case "update_vessel_context":
                    string ctxVesselId = command.Id ?? "";
                    Vessel? ctxVessel = await _Database.Vessels.ReadAsync(ctxVesselId).ConfigureAwait(false);
                    if (ctxVessel == null)
                        return WebSocketCommandError.Create("update_vessel_context", WebSocketCommandErrorCodeEnum.NotFound, "Vessel not found");
                    else
                    {
                        Vessel ctxPatch = JsonSerializer.Deserialize<WebSocketDataCommand<Vessel>>(rawBody, _JsonOptions)?.Data!;
                        if (ctxPatch.ProjectContext != null)
                            ctxVessel.ProjectContext = ctxPatch.ProjectContext;
                        if (ctxPatch.StyleGuide != null)
                            ctxVessel.StyleGuide = ctxPatch.StyleGuide;
                        ctxVessel = await _Database.Vessels.UpdateAsync(ctxVessel).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_vessel_context", data = (object)ctxVessel };
                    }

                case "delete_vessel":
                {
                    string delVesselId = command.Id ?? "";
                    Vessel? delVessel = await _Database.Vessels.ReadAsync(delVesselId).ConfigureAwait(false);
                    if (delVessel == null)
                        return WebSocketCommandError.Create("delete_vessel", WebSocketCommandErrorCodeEnum.NotFound, "Vessel not found");

                    // Cancel active missions on this vessel through the shared cancel path, as REST and MCP do: it stops the
                    // agent first and records the single VesselDeleted entry. A stop that is not confirmed leaves that
                    // mission as it was and is reported in the result's warnings; the vessel is still deleted.
                    List<string> delVesselWarnings = new List<string>();
                    List<Mission> delVesselMissions = await _Database.Missions.EnumerateByVesselAsync(delVesselId).ConfigureAwait(false);
                    foreach (Mission dvm in delVesselMissions)
                    {
                        if (dvm.Status == MissionStatusEnum.Pending
                            || dvm.Status == MissionStatusEnum.Blocked
                            || dvm.Status == MissionStatusEnum.Assigned
                            || dvm.Status == MissionStatusEnum.InProgress
                            || dvm.Status == MissionStatusEnum.Review
                            || dvm.Status == MissionStatusEnum.Testing)
                        {
                            MissionStatusEnum dvmBefore = dvm.Status;
                            try { await _Admiral.CancelMissionAsync(dvm, BlackBoxOperatorCapture.VesselDeletedCancel(dvmBefore, delVessel, dvm.VesselId, "WebSocket")).ConfigureAwait(false); }
                            catch (InvalidOperationException ex) { delVesselWarnings.Add("Mission " + dvm.Id + ": " + ex.Message); }
                        }
                    }

                    // Clean up docks/worktrees for this vessel
                    try
                    {
                        List<Dock> delVesselDocks = await _Database.Docks.EnumerateByVesselAsync(delVesselId).ConfigureAwait(false);
                        foreach (Dock dvd in delVesselDocks)
                        {
                            if (!(_Settings?.HostedMode ?? false) && !String.IsNullOrEmpty(dvd.WorktreePath) && System.IO.Directory.Exists(dvd.WorktreePath))
                            {
                                try { System.IO.Directory.Delete(dvd.WorktreePath, true); }
                                catch { }
                            }
                            await _Database.Docks.DeleteAsync(dvd.Id).ConfigureAwait(false);
                        }
                    }
                    catch { }

                    // Clean up bare repo
                    if (!String.IsNullOrEmpty(delVessel.LocalPath) && System.IO.Directory.Exists(delVessel.LocalPath)
                        && Armada.Core.Services.ManagedPaths.IsStrictlyUnder(delVessel.LocalPath, _Settings?.ReposDirectory))
                    {
                        try { System.IO.Directory.Delete(delVessel.LocalPath, true); }
                        catch { }
                    }

                    await _Database.Vessels.DeleteAsync(delVesselId).ConfigureAwait(false);
                    return new { type = "command.result", action = "delete_vessel", data = (object)VesselDeleteResult.Create(delVesselId, delVesselWarnings) };
                }

                // ── Voyage actions ─────────────────────────────────────────

                case "list_voyages":
                    EnumerationQuery voyageQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch voyageSw = Stopwatch.StartNew();
                    EnumerationResult<Voyage> voyageResult = await _Database.Voyages.EnumerateAsync(voyageQuery).ConfigureAwait(false);
                    voyageResult.TotalMs = Math.Round(voyageSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_voyages", data = (object)voyageResult };

                case "get_voyage":
                    string getVoyageId = command.Id ?? "";
                    Voyage? foundVoyage = await _Database.Voyages.ReadAsync(getVoyageId).ConfigureAwait(false);
                    if (foundVoyage == null)
                        return WebSocketCommandError.Create("get_voyage", WebSocketCommandErrorCodeEnum.NotFound, "Voyage not found");
                    else
                    {
                        // The voyage with mission counts; its missions are paged with list_missions (query.voyageId).
                        VoyageProgress voyageProgress = await VoyageProgressReader.ReadAsync(_Database, foundVoyage).ConfigureAwait(false);
                        return new { type = "command.result", action = "get_voyage", data = (object)voyageProgress };
                    }

                case "list_voyage_progress":
                {
                    if (caller == null)
                        return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, "Voyage progress needs an authenticated connection.");
                    EnumerationQuery progressQuery = command.Query ?? new EnumerationQuery();
                    if (!String.IsNullOrWhiteSpace(command.Status)) progressQuery.Status = command.Status;
                    EnumerationResult<VoyageProgress> progressPage = await VoyageProgressReader.EnumerateAsync(_Database, caller, progressQuery).ConfigureAwait(false);
                    return new { type = "command.result", action, data = (object)progressPage };
                }

                case "create_voyage":
                    WebSocketVoyageData voyageData = JsonSerializer.Deserialize<WebSocketDataCommand<WebSocketVoyageData>>(rawBody, _JsonOptions)?.Data ?? new WebSocketVoyageData();
                    string voyTitle = voyageData.Title ?? "";
                    string voyDesc = voyageData.Description ?? "";
                    string voyVesselId = voyageData.VesselId ?? "";

                    Voyage createdVoyage = await _Admiral.CreateVoyageAsync(caller, new VoyageCreationRequest
                    {
                        Title = voyTitle,
                        Description = voyDesc,
                        VesselId = voyVesselId,
                        Missions = voyageData.Missions ?? new List<MissionDescription>(),
                        AllowBareVoyage = true
                    }).ConfigureAwait(false);
                    return new { type = "command.result", action = "create_voyage", data = (object)createdVoyage };

                case "cancel_voyage":
                {
                    string cvId = command.Id ?? "";
                    Voyage? cvVoyage = await _Database.Voyages.ReadAsync(cvId).ConfigureAwait(false);
                    if (cvVoyage == null)
                        return WebSocketCommandError.Create("cancel_voyage", WebSocketCommandErrorCodeEnum.NotFound, "Voyage not found");
                    else
                    {
                        VoyageCancelResult cvResult = await VoyageCancellation.CancelAsync(_Database, _Admiral, cvVoyage, null).ConfigureAwait(false);
                        _BroadcastVoyageChange(cvResult.Voyage, VoyageStatusEnum.Cancelled.ToString());
                        foreach (Mission cvCm in cvResult.Cancelled)
                        {
                            _BroadcastMissionChange(cvCm, MissionStatusEnum.Cancelled.ToString());
                        }
                        return new { type = "command.result", action = "cancel_voyage", data = (object)cvResult };
                    }
                }

                case "purge_voyage":
                {
                    string pvId = command.Id ?? "";
                    Voyage? pvVoyage = await _Database.Voyages.ReadAsync(pvId).ConfigureAwait(false);
                    if (pvVoyage == null)
                        return WebSocketCommandError.Create("purge_voyage", WebSocketCommandErrorCodeEnum.NotFound, "Voyage not found");
                    else if (pvVoyage.Status == VoyageStatusEnum.Open || pvVoyage.Status == VoyageStatusEnum.InProgress)
                        return WebSocketCommandError.Create("purge_voyage", WebSocketCommandErrorCodeEnum.Conflict, "Cannot delete voyage while status is " + pvVoyage.Status + ". Cancel the voyage first.");
                    else
                    {
                        List<Mission> pvMissions = await _Database.Missions.EnumerateByVoyageAsync(pvId).ConfigureAwait(false);
                        int pvActiveCount = pvMissions.Count(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress);
                        if (pvActiveCount > 0)
                            return WebSocketCommandError.Create("purge_voyage", WebSocketCommandErrorCodeEnum.Conflict, "Cannot delete voyage with " + pvActiveCount + " active mission(s) in Assigned or InProgress status. Cancel or complete them first.");
                        else
                        {
                            foreach (Mission m in pvMissions)
                            {
                                // Clean up associated dock/worktree
                                if (!String.IsNullOrEmpty(m.DockId))
                                {
                                    try
                                    {
                                        Dock? pvDock = await _Database.Docks.ReadAsync(m.DockId).ConfigureAwait(false);
                                        if (pvDock != null)
                                        {
                                            if (!String.IsNullOrEmpty(pvDock.WorktreePath) && System.IO.Directory.Exists(pvDock.WorktreePath))
                                            {
                                                try { System.IO.Directory.Delete(pvDock.WorktreePath, true); }
                                                catch { }
                                            }
                                            await _Database.Docks.DeleteAsync(pvDock.Id).ConfigureAwait(false);
                                        }
                                    }
                                    catch { }
                                }

                                // Clean up log and diff files
                                if (_Settings != null)
                                {
                                    try
                                    {
                                        string pvLogPath = System.IO.Path.Combine(_Settings.LogDirectory, "missions", m.Id + ".log");
                                        if (System.IO.File.Exists(pvLogPath)) System.IO.File.Delete(pvLogPath);
                                    }
                                    catch { }
                                    try
                                    {
                                        string pvDiffPath = System.IO.Path.Combine(_Settings.LogDirectory, "diffs", m.Id + ".diff");
                                        if (System.IO.File.Exists(pvDiffPath)) System.IO.File.Delete(pvDiffPath);
                                    }
                                    catch { }
                                }

                                await _Database.Missions.DeleteAsync(m.Id).ConfigureAwait(false);
                            }
                            await _Database.Voyages.DeleteAsync(pvId).ConfigureAwait(false);
                            return new { type = "command.result", action = "purge_voyage", data = (object)new { status = "deleted", voyageId = pvId, missionsDeleted = pvMissions.Count } };
                        }
                    }
                }

                // ── Mission actions ────────────────────────────────────────

                case "list_missions":
                    EnumerationQuery missionQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch missionSw = Stopwatch.StartNew();
                    EnumerationResult<Mission> missionResult = await _Database.Missions.EnumerateAsync(missionQuery).ConfigureAwait(false);
                    missionResult.TotalMs = Math.Round(missionSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_missions", data = (object)missionResult };

                case "list_missions_summary":
                    EnumerationQuery missionSummaryQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch missionSummarySw = Stopwatch.StartNew();
                    EnumerationResult<MissionSummary> missionSummaryResult = await _Database.Missions.EnumerateSummariesAsync(missionSummaryQuery).ConfigureAwait(false);
                    missionSummaryResult.TotalMs = Math.Round(missionSummarySw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_missions_summary", data = (object)missionSummaryResult };

                case "get_mission":
                    string getMissionId = command.Id ?? "";
                    Mission? foundMission = await _Database.Missions.ReadAsync(getMissionId).ConfigureAwait(false);
                    if (foundMission == null)
                        return WebSocketCommandError.Create("get_mission", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else
                        return new { type = "command.result", action = "get_mission", data = (object)foundMission };

                case "create_mission":
                {
                    Mission newMission = JsonSerializer.Deserialize<WebSocketDataCommand<Mission>>(rawBody, _JsonOptions)?.Data!;
                    EntityUpdateMerger.ResetMissionConcurrencyMetadata(newMission);
                    string? newMissionReferenceError = await new CaptainReferenceValidator(_Database).CheckTargetAsync(null, newMission.CaptainTarget, "CaptainTarget").ConfigureAwait(false);
                    if (newMissionReferenceError != null)
                        return WebSocketCommandError.Create("create_mission", WebSocketCommandErrorCodeEnum.InvalidArgument, newMissionReferenceError);
                    newMission = await _Admiral.DispatchMissionAsync(newMission).ConfigureAwait(false);
                    if (newMission.Status == MissionStatusEnum.Pending)
                    {
                        return new { type = "command.result", action = "create_mission", data = (object)newMission, warning = "Mission created but could not be assigned to any captain. It will be retried on the next health check cycle." };
                    }
                    else
                    {
                        return new { type = "command.result", action = "create_mission", data = (object)newMission };
                    }
                }

                case "update_mission":
                {
                    string updMissionId = command.Id ?? "";
                    Mission? existMission = await _Database.Missions.ReadAsync(updMissionId).ConfigureAwait(false);
                    if (existMission == null)
                        return WebSocketCommandError.Create("update_mission", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else
                    {
                        Mission? updMissionBody = JsonSerializer.Deserialize<WebSocketDataCommand<Mission>>(rawBody, _JsonOptions)?.Data;
                        if (updMissionBody == null)
                            return WebSocketCommandError.Create("update_mission", WebSocketCommandErrorCodeEnum.InvalidArgument, "data is required");
                        Mission updMission = EntityUpdateMerger.MergeMission(existMission, updMissionBody);
                        if (updMissionBody.WorkerEnvelope != null)
                        {
                            // Same rule as REST PUT: null keeps, {} clears, a change only tightens and only before the mission starts.
                            Vessel? envelopeVessel = String.IsNullOrEmpty(updMission.VesselId) ? null : await _Database.Vessels.ReadAsync(updMission.VesselId).ConfigureAwait(false);
                            try { updMission.WorkerEnvelope = WorkerEnvelopeRules.ValidateMissionEnvelopeUpdate(updMission, envelopeVessel?.WorkerEnvelope, updMissionBody.WorkerEnvelope); }
                            catch (ArgumentException ex) { return WebSocketCommandError.Create("update_mission", WebSocketCommandErrorCodeEnum.InvalidArgument, UserFacingExceptionMessage.For(ex)); }
                            catch (InvalidOperationException ex) { return WebSocketCommandError.Create("update_mission", WebSocketCommandErrorCodeEnum.Conflict, ex.Message); }
                        }
                        updMission = await _Database.Missions.UpdateAsync(updMission).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_mission", data = (object)updMission };
                    }
                }

                case "transition_mission_status":
                {
                    string tmId = command.Id ?? "";
                    string tmStatus = command.Status ?? "";
                    Mission? tmMission = await _Database.Missions.ReadAsync(tmId).ConfigureAwait(false);
                    if (tmMission == null)
                    {
                        return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    }
                    else if (!Enum.TryParse<MissionStatusEnum>(tmStatus, true, out MissionStatusEnum tmNewStatus))
                    {
                        return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.InvalidArgument, "Invalid status: " + tmStatus);
                    }
                    else if (!IsValidTransition(tmMission.Status, tmNewStatus))
                    {
                        return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.Conflict, "Invalid transition from " + tmMission.Status + " to " + tmNewStatus);
                    }
                    // Same gates as REST and MCP: a review gate is passed through approve/deny review, and a manual
                    // WorkProduced/Complete must land the branch instead of writing the status.
                    else if (tmMission.Status == MissionStatusEnum.Review && tmNewStatus != MissionStatusEnum.Cancelled)
                    {
                        return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.Conflict, "Mission " + tmId + " is waiting at a review gate; use approve_mission_review or deny_mission_review.");
                    }
                    else if (ManualMissionHandoff.Refusal(tmMission, tmNewStatus) is string tmRefusal)
                    {
                        return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.Conflict, tmRefusal);
                    }
                    else if ((tmNewStatus == MissionStatusEnum.WorkProduced || tmNewStatus == MissionStatusEnum.Complete)
                        && !MissionModeContract.IsReadOnly(tmMission.Mode))
                    {
                        Mission tmLanded;
                        try
                        {
                            tmLanded = await ManualMissionHandoff.LandAsync(_Database, _Admiral, tmMission).ConfigureAwait(false);
                        }
                        catch (InvalidOperationException ex)
                        {
                            return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.Conflict, ex.Message);
                        }
                        _BroadcastMissionChange(tmLanded, tmLanded.Status.ToString());
                        return new { type = "command.result", action = "transition_mission_status", data = (object)tmLanded };
                    }
                    else
                    {
                        MissionStatusEnum tmBefore = tmMission.Status;
                        if (tmNewStatus == MissionStatusEnum.Complete || tmNewStatus == MissionStatusEnum.Failed || tmNewStatus == MissionStatusEnum.LandingFailed || tmNewStatus == MissionStatusEnum.Cancelled)
                            tmMission.CompletedUtc = DateTime.UtcNow;
                        MissionTransitionRequest tmManual = new MissionTransitionRequest { To = tmNewStatus, Operator = true, Message = "Mission " + tmId + " transitioned to " + tmNewStatus };
                        tmManual.AllowedFrom.Add(tmBefore);
                        if (!await _Admiral.Transitions.TryTransitionAsync(tmMission, tmManual).ConfigureAwait(false))
                            return WebSocketCommandError.Create("transition_mission_status", WebSocketCommandErrorCodeEnum.Conflict, "Mission " + tmId + " changed to " + tmMission.Status + " before the transition was recorded");
                        await BlackBoxOperatorCapture.RecordTransitionAsync(BlackBoxCapture, tmMission, tmBefore, "WebSocket").ConfigureAwait(false);
                        Signal tmSignal = new Signal(SignalTypeEnum.Progress, "Mission " + tmId + " transitioned to " + tmNewStatus);
                        if (!String.IsNullOrEmpty(tmMission.CaptainId)) tmSignal.FromCaptainId = tmMission.CaptainId;
                        await _Database.Signals.CreateAsync(tmSignal).ConfigureAwait(false);
                        _BroadcastMissionChange(tmMission, tmNewStatus.ToString());
                        return new { type = "command.result", action = "transition_mission_status", data = (object)tmMission };
                    }
                }

                case "cancel_mission":
                {
                    string cmId = command.Id ?? "";
                    Mission? cmMission = await _Database.Missions.ReadAsync(cmId).ConfigureAwait(false);
                    if (cmMission == null)
                        return WebSocketCommandError.Create("cancel_mission", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else
                    {
                        try
                        {
                            cmMission = await _Admiral.CancelMissionAsync(cmMission).ConfigureAwait(false);
                        }
                        catch (InvalidOperationException ex)
                        {
                            return WebSocketCommandError.Create("cancel_mission", WebSocketCommandErrorCodeEnum.Conflict, ex.Message);
                        }
                        _BroadcastMissionChange(cmMission, MissionStatusEnum.Cancelled.ToString());
                        return new { type = "command.result", action = "cancel_mission", data = (object)cmMission };
                    }
                }

                case "purge_mission":
                {
                    string pmId = command.Id ?? "";
                    Mission? pmMission = await _Database.Missions.ReadAsync(pmId).ConfigureAwait(false);
                    if (pmMission == null)
                        return WebSocketCommandError.Create("purge_mission", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else
                    {
                        // Clean up associated dock/worktree
                        if (!String.IsNullOrEmpty(pmMission.DockId))
                        {
                            try
                            {
                                Dock? pmDock = await _Database.Docks.ReadAsync(pmMission.DockId).ConfigureAwait(false);
                                if (pmDock != null)
                                {
                                    if (!String.IsNullOrEmpty(pmDock.WorktreePath) && System.IO.Directory.Exists(pmDock.WorktreePath))
                                    {
                                        try { System.IO.Directory.Delete(pmDock.WorktreePath, true); }
                                        catch { }
                                    }
                                    await _Database.Docks.DeleteAsync(pmDock.Id).ConfigureAwait(false);
                                }
                            }
                            catch { }
                        }

                        // Clean up log and diff files
                        if (_Settings != null)
                        {
                            try
                            {
                                string pmLogPath = System.IO.Path.Combine(_Settings.LogDirectory, "missions", pmId + ".log");
                                if (System.IO.File.Exists(pmLogPath)) System.IO.File.Delete(pmLogPath);
                            }
                            catch { }
                            try
                            {
                                string pmDiffPath = System.IO.Path.Combine(_Settings.LogDirectory, "diffs", pmId + ".diff");
                                if (System.IO.File.Exists(pmDiffPath)) System.IO.File.Delete(pmDiffPath);
                            }
                            catch { }
                        }

                        await _Database.Missions.DeleteAsync(pmId).ConfigureAwait(false);
                        return new { type = "command.result", action = "purge_mission", data = (object)new { status = "deleted", missionId = pmId } };
                    }
                }

                case "restart_mission":
                {
                    string rmId = command.Id ?? "";
                    Mission? rmMission = await _Database.Missions.ReadAsync(rmId).ConfigureAwait(false);
                    if (rmMission == null)
                        return WebSocketCommandError.Create("restart_mission", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else if (!MissionRestartRules.CanRestart(rmMission))
                        return WebSocketCommandError.Create("restart_mission", WebSocketCommandErrorCodeEnum.Conflict, MissionRestartRules.RestartableText + " (current: " + rmMission.Status + ")");
                    else
                    {
                        if (Missions == null)
                            return WebSocketCommandError.Create("restart_mission", WebSocketCommandErrorCodeEnum.Unavailable, "Mission restart is not available");
                        WebSocketDataCommand<MissionRestartData>? rmData = null;
                        try { rmData = JsonSerializer.Deserialize<WebSocketDataCommand<MissionRestartData>>(rawBody, _JsonOptions); } catch (JsonException) { }
                        try { await MissionRestartRules.ApplyAsync(_Database, rmMission, rmData?.Data?.StageBudgetMinutes, rmData?.Data?.RequestedCaptainId).ConfigureAwait(false); }
                        catch (ArgumentException ex) { return WebSocketCommandError.Create("restart_mission", WebSocketCommandErrorCodeEnum.InvalidArgument, ex.Message); }
                        rmMission = await Missions.RestartAsync(rmMission, rmData?.Data?.Title, rmData?.Data?.Description).ConfigureAwait(false);

                        Signal rmSignal = new Signal(SignalTypeEnum.Progress, "Mission " + rmId + " restarted");
                        await _Database.Signals.CreateAsync(rmSignal).ConfigureAwait(false);

                        _BroadcastMissionChange(rmMission, MissionStatusEnum.Pending.ToString());
                        return new { type = "command.result", action = "restart_mission", data = (object)rmMission };
                    }
                }

                case "get_mission_diff":
                {
                    string mdId = command.Id ?? "";
                    Mission? mdMission = await _Database.Missions.ReadAsync(mdId).ConfigureAwait(false);
                    if (mdMission == null)
                        return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else if (_Settings == null)
                        return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.Unavailable, "Diff not available - settings not configured");
                    else
                    {
                        string savedDiffPath = System.IO.Path.Combine(_Settings.LogDirectory, "diffs", mdId + ".diff");
                        if (System.IO.File.Exists(savedDiffPath))
                        {
                            string savedDiff = await ReadFileSharedAsync(savedDiffPath).ConfigureAwait(false);
                            return new { type = "command.result", action = "get_mission_diff", data = (object)new { MissionId = mdId, Branch = mdMission.BranchName ?? "", Diff = savedDiff } };
                        }
                        else if (!String.IsNullOrEmpty(mdMission.DiffSnapshot))
                        {
                            return new { type = "command.result", action = "get_mission_diff", data = (object)new { MissionId = mdId, Branch = mdMission.BranchName ?? "", Diff = mdMission.DiffSnapshot } };
                        }
                        else
                        {
                            Dock? mdDock = await MissionDockResolver.ReadAsync(_Database, mdMission).ConfigureAwait(false);
                            if (mdDock == null || String.IsNullOrEmpty(mdDock.WorktreePath))
                                return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.Unavailable, "No diff available - worktree was already reclaimed and no saved diff exists");

                            DockHost? mdHost = null;
                            bool mdRemote = DockHostResolver.IsHarborDock(mdDock);
                            try
                            {
                                if (mdRemote)
                                {
                                    DockHostResolver? mdHosts = (Missions as MissionService)?.DockHosts;
                                    if (mdHosts == null) throw new InvalidOperationException("Harbor delegation is not available.");
                                    mdHost = mdHosts.ForDock(mdDock);
                                }

                                bool mdExists = mdHost != null
                                    ? await mdHost.Files.DirectoryExistsAsync(mdDock.WorktreePath).ConfigureAwait(false)
                                    : System.IO.Directory.Exists(mdDock.WorktreePath);
                                if (!mdExists)
                                {
                                    string mdMissing = mdRemote
                                        ? "No diff available: the worktree is not accessible on its owning host and no saved diff exists"
                                        : "No diff available - worktree was already reclaimed and no saved diff exists";
                                    return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.Unavailable, mdMissing);
                                }
                            }
                            catch (Exception ex) when (mdRemote && (ex is InvalidOperationException || ex is TimeoutException || ex is System.IO.IOException))
                            {
                                return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.Unavailable, "The mission worktree is on Harbor " + mdDock.HarborId + ". Connect that Harbor, ensure it supports mission docks, and try again; its diff is currently unavailable.");
                            }

                            IRepositoryInspector? mdGit = mdHost != null ? mdHost.Git : _Git;
                            if (mdGit == null)
                                return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.Unavailable, "Git service not available");

                            string baseBranch = "main";
                            if (!String.IsNullOrEmpty(mdMission.VesselId))
                            {
                                Vessel? mdVessel = await _Database.Vessels.ReadAsync(mdMission.VesselId).ConfigureAwait(false);
                                if (mdVessel != null) baseBranch = mdVessel.DefaultBranch;
                            }

                            try
                            {
                                string diff = await mdGit.DiffAsync(mdDock.WorktreePath, baseBranch).ConfigureAwait(false);
                                return new { type = "command.result", action = "get_mission_diff", data = (object)new { MissionId = mdId, Branch = mdDock.BranchName ?? "", Diff = diff } };
                            }
                            catch (Exception ex) when (mdRemote && (ex is InvalidOperationException || ex is TimeoutException || ex is System.IO.IOException))
                            {
                                return WebSocketCommandError.Create("get_mission_diff", WebSocketCommandErrorCodeEnum.Unavailable, "The mission diff could not be read on Harbor " + mdDock.HarborId + ". Check its connection and mission log, then try again.");
                            }
                        }
                    }
                }

                case "get_mission_log":
                {
                    string mlId = command.Id ?? "";
                    Mission? mlMission = await _Database.Missions.ReadAsync(mlId).ConfigureAwait(false);
                    if (mlMission == null)
                        return WebSocketCommandError.Create("get_mission_log", WebSocketCommandErrorCodeEnum.NotFound, "Mission not found");
                    else if (_Settings == null)
                        return WebSocketCommandError.Create("get_mission_log", WebSocketCommandErrorCodeEnum.Unavailable, "Logs not available - settings not configured");
                    else
                    {
                        string mlLogPath = System.IO.Path.Combine(_Settings.LogDirectory, "missions", mlId + ".log");
                        if (!System.IO.File.Exists(mlLogPath))
                            return new { type = "command.result", action = "get_mission_log", data = (object)new { MissionId = mlId, Log = "", Lines = 0, TotalLines = 0 } };
                        else
                        {
                            string[] mlAllLines = await ReadLinesSharedAsync(mlLogPath).ConfigureAwait(false);
                            int mlTotalLines = mlAllLines.Length;
                            int mlOffset = command.Offset ?? 0;
                            int mlLineCount = Math.Clamp(command.Lines ?? 100, 1, Armada.Core.Constants.MaxLogLinesPerRequest);
                            string[] mlSlice = mlAllLines.Skip(mlOffset).Take(mlLineCount).ToArray();
                            string mlLog = String.Join("\n", mlSlice);
                            return new { type = "command.result", action = "get_mission_log", data = (object)new { MissionId = mlId, Log = mlLog, Lines = mlSlice.Length, TotalLines = mlTotalLines } };
                        }
                    }
                }

                // ── Captain actions ────────────────────────────────────────

                case "list_cli_permission_requests":
                {
                    if (CliPermissions == null || caller == null)
                        return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, "CLI permissions are not available.");
                    CliPermissionRequestQuery cliQuery = new CliPermissionRequestQuery();
                    if (!String.IsNullOrWhiteSpace(command.Status))
                    {
                        if (!Armada.Core.EnumNames.TryParse(command.Status, true, out CliPermissionRequestStatusEnum cliStatus))
                            return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.InvalidArgument, "Invalid status: " + command.Status);
                        cliQuery.Status = cliStatus;
                    }

                    if (!String.IsNullOrWhiteSpace(command.CaptainId)) cliQuery.CaptainId = command.CaptainId;
                    // One page (query.pageNumber, query.pageSize 1-1000, default 10), never the whole list.
                    EnumerationQuery cliPage = command.Query ?? new EnumerationQuery();
                    EnumerationResult<CliPermissionRequest> cliRequests = await CliPermissions.EnumerateAsync(caller, cliQuery, cliPage.PageNumber, cliPage.PageSize).ConfigureAwait(false);
                    return new { type = "command.result", action, data = (object)cliRequests };
                }

                case "decide_cli_permission_request":
                {
                    if (CliPermissions == null || caller == null)
                        return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, "CLI permissions are not available.");
                    CliPermissionDecisionRequest? decisionBody = JsonSerializer.Deserialize<WebSocketDataCommand<CliPermissionDecisionRequest>>(rawBody, _JsonOptions)?.Data;
                    if (decisionBody == null || String.IsNullOrWhiteSpace(command.Id))
                        return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.InvalidArgument, "id and data (decision) are required");
                    CliPermissionRequest decided = await CliPermissions.DecideAsync(caller, command.Id!, decisionBody).ConfigureAwait(false);
                    return new { type = "command.result", action, data = (object)decided };
                }

                case "list_captains":
                    EnumerationQuery captainQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch captainSw = Stopwatch.StartNew();
                    EnumerationResult<Captain> captainResult = await _Database.Captains.EnumerateAsync(captainQuery).ConfigureAwait(false);
                    captainResult.TotalMs = Math.Round(captainSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_captains", data = (object)captainResult };

                case "get_captain":
                    string getCaptainId = command.Id ?? "";
                    Captain? foundCaptain = await _Database.Captains.ReadAsync(getCaptainId).ConfigureAwait(false);
                    if (foundCaptain == null)
                        return WebSocketCommandError.Create("get_captain", WebSocketCommandErrorCodeEnum.NotFound, "Captain not found");
                    else
                        return new { type = "command.result", action = "get_captain", data = (object)foundCaptain };

                case "create_captain":
                    Captain newCaptain = JsonSerializer.Deserialize<WebSocketDataCommand<Captain>>(rawBody, _JsonOptions)?.Data!;
                    newCaptain.MaxConcurrency = newCaptain.MaxConcurrencySpecified
                        ? Armada.Core.Services.ConcurrencyClamp.CaptainLimit(newCaptain.MaxConcurrency, _Settings?.Concurrency.MaxCaptainConcurrency ?? 256)
                        : Armada.Core.Services.CaptainConcurrencyDefaults.For(newCaptain.Runtime, _Settings?.Concurrency);
                    EntityUpdateMerger.ResetCaptainOperationalState(newCaptain);
                    try
                    {
                        await RuntimeLoginBindingValidator.ValidateAsync(_Database, newCaptain, default, true).ConfigureAwait(false);
                    }
                    catch (RuntimeLoginMismatchException loginEx)
                    {
                        return WebSocketCommandError.Create("create_captain", WebSocketCommandErrorCodeEnum.InvalidArgument, loginEx.Message);
                    }
                    await DuplicateEntityGuard.EnsureCaptainNameAvailableAsync(_Database, newCaptain).ConfigureAwait(false);
                    await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, newCaptain.TenantId, TenantLimitKindEnum.Captains).ConfigureAwait(false);
                    newCaptain = await _Database.Captains.CreateAsync(newCaptain).ConfigureAwait(false);
                    return new { type = "command.result", action = "create_captain", data = (object)newCaptain };

                case "update_captain":
                {
                    string updCptId = command.Id ?? "";
                    Captain? existCpt = await _Database.Captains.ReadAsync(updCptId).ConfigureAwait(false);
                    if (existCpt == null)
                        return WebSocketCommandError.Create("update_captain", WebSocketCommandErrorCodeEnum.NotFound, "Captain not found");
                    else
                    {
                        Captain? updCptBody = JsonSerializer.Deserialize<WebSocketDataCommand<Captain>>(rawBody, _JsonOptions)?.Data;
                        if (updCptBody == null)
                            return WebSocketCommandError.Create("update_captain", WebSocketCommandErrorCodeEnum.InvalidArgument, "data is required");
                        // Only the fields the command carries change (parity with REST PUT /captains/{id}).
                        string? updCptData = JsonSerializer.Deserialize<WebSocketDataCommand<System.Text.Json.Nodes.JsonObject>>(rawBody, _JsonOptions)?.Data?.ToJsonString();
                        Captain updCpt = EntityUpdateMerger.MergeCaptain(existCpt, updCptBody, CaptainUpdateFieldPresence.FromJson(updCptData, _JsonOptions));
                        string? updCptUsageError = await CaptainUsageCaptureValidator.ValidateAsync(_Database, updCpt, _Settings?.HostedMode ?? false).ConfigureAwait(false);
                        if (updCptUsageError != null)
                            return WebSocketCommandError.Create("update_captain", WebSocketCommandErrorCodeEnum.InvalidArgument, updCptUsageError);
                        try
                        {
                            await RuntimeLoginBindingValidator.ValidateAsync(_Database, updCpt, default, true).ConfigureAwait(false);
                        }
                        catch (RuntimeLoginMismatchException loginEx)
                        {
                            return WebSocketCommandError.Create("update_captain", WebSocketCommandErrorCodeEnum.InvalidArgument, loginEx.Message);
                        }
                        await DuplicateEntityGuard.EnsureCaptainNameAvailableAsync(_Database, updCpt).ConfigureAwait(false);
                        updCpt.MaxConcurrency = Armada.Core.Services.ConcurrencyClamp.CaptainLimit(updCpt.MaxConcurrency, _Settings?.Concurrency.MaxCaptainConcurrency ?? 256);
                        updCpt = await _Database.Captains.UpdateAsync(updCpt, updateConcurrency: CaptainUpdateFieldPresence.FromJson(updCptData, _JsonOptions).Has(nameof(Captain.MaxConcurrency))).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_captain", data = (object)updCpt };
                    }
                }

                case "delete_captain":
                {
                    string delCptId = command.Id ?? "";
                    Captain? delCpt = await _Database.Captains.ReadAsync(delCptId).ConfigureAwait(false);
                    if (delCpt == null)
                        return WebSocketCommandError.Create("delete_captain", WebSocketCommandErrorCodeEnum.NotFound, "Captain not found");
                    else if (delCpt.State == CaptainStateEnum.Working)
                        return WebSocketCommandError.Create("delete_captain", WebSocketCommandErrorCodeEnum.Conflict, "Cannot delete captain while state is Working. Stop the captain first.");
                    else
                    {
                        List<Mission> delCptMissions = await _Database.Missions.EnumerateByCaptainAsync(delCptId).ConfigureAwait(false);
                        int delCptActiveCount = delCptMissions.Count(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress);
                        if (delCptActiveCount > 0)
                            return WebSocketCommandError.Create("delete_captain", WebSocketCommandErrorCodeEnum.Conflict, "Cannot delete captain with " + delCptActiveCount + " active mission(s) in Assigned or InProgress status. Cancel or complete them first.");
                        else
                        {
                            await _Database.Captains.DeleteAsync(delCptId).ConfigureAwait(false);
                            return new { type = "command.result", action = "delete_captain", data = (object)new { status = "deleted" } };
                        }
                    }
                }

                case "get_captain_log":
                {
                    string clId = command.Id ?? "";
                    Captain? clCaptain = await _Database.Captains.ReadAsync(clId).ConfigureAwait(false);
                    if (clCaptain == null)
                        return WebSocketCommandError.Create("get_captain_log", WebSocketCommandErrorCodeEnum.NotFound, "Captain not found");
                    else if (_Settings == null)
                        return WebSocketCommandError.Create("get_captain_log", WebSocketCommandErrorCodeEnum.Unavailable, "Logs not available - settings not configured");
                    else
                    {
                        string clPointerPath = System.IO.Path.Combine(_Settings.LogDirectory, "captains", clId + ".current");
                        string? clLogPath = null;
                        if (System.IO.File.Exists(clPointerPath))
                        {
                            string clTarget = (await ReadFileSharedAsync(clPointerPath).ConfigureAwait(false)).Trim();
                            if (System.IO.File.Exists(clTarget))
                                clLogPath = clTarget;
                        }
                        if (clLogPath == null)
                            return new { type = "command.result", action = "get_captain_log", data = (object)new { CaptainId = clId, Log = "", Lines = 0, TotalLines = 0 } };
                        else
                        {
                            string[] clAllLines = await ReadLinesSharedAsync(clLogPath).ConfigureAwait(false);
                            int clTotalLines = clAllLines.Length;
                            int clOffset = command.Offset ?? 0;
                            int clLineCount = Math.Clamp(command.Lines ?? 100, 1, Armada.Core.Constants.MaxLogLinesPerRequest);
                            string[] clSlice = clAllLines.Skip(clOffset).Take(clLineCount).ToArray();
                            string clLog = String.Join("\n", clSlice);
                            return new { type = "command.result", action = "get_captain_log", data = (object)new { CaptainId = clId, Log = clLog, Lines = clSlice.Length, TotalLines = clTotalLines } };
                        }
                    }
                }

                // ── Signal actions ─────────────────────────────────────────

                case "list_runtime_logins":
                case "get_runtime_login":
                case "verify_runtime_login":
                    return await HandleRuntimeLoginCommandAsync(action, command, caller).ConfigureAwait(false);

                case "list_signals":
                    EnumerationQuery signalQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch signalSw = Stopwatch.StartNew();
                    EnumerationResult<Signal> signalResult = await _Database.Signals.EnumerateAsync(signalQuery).ConfigureAwait(false);
                    signalResult.TotalMs = Math.Round(signalSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_signals", data = (object)signalResult };

                case "send_signal":
                    Signal newSignal = JsonSerializer.Deserialize<WebSocketDataCommand<Signal>>(rawBody, _JsonOptions)?.Data!;
                    newSignal = await _Database.Signals.CreateAsync(newSignal).ConfigureAwait(false);
                    return new { type = "command.result", action = "send_signal", data = (object)newSignal };

                // ── Event actions ──────────────────────────────────────────

                case "list_events":
                    EnumerationQuery eventQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch eventSw = Stopwatch.StartNew();
                    EnumerationResult<ArmadaEvent> eventResult = await _Database.Events.EnumerateAsync(eventQuery).ConfigureAwait(false);
                    eventResult.TotalMs = Math.Round(eventSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_events", data = (object)eventResult };

                // ── Dock actions ───────────────────────────────────────────

                case "list_docks":
                    EnumerationQuery dockQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch dockSw = Stopwatch.StartNew();
                    EnumerationResult<Dock> dockResult = await _Database.Docks.EnumerateAsync(dockQuery).ConfigureAwait(false);
                    dockResult.TotalMs = Math.Round(dockSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_docks", data = (object)dockResult };

                // ── Merge Queue actions ───────────────────────────────────

                case "list_merge_queue":
                {
                    EnumerationQuery mergeQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch mergeSw = Stopwatch.StartNew();
                    // Paged in the database (LIMIT/OFFSET with a COUNT), never loaded whole and sliced.
                    EnumerationResult<MergeEntry> mergeResult = await _Database.MergeEntries.EnumerateAsync(mergeQuery).ConfigureAwait(false);
                    mergeResult.TotalMs = Math.Round(mergeSw.Elapsed.TotalMilliseconds, 2);
                    return new { type = "command.result", action = "list_merge_queue", data = (object)mergeResult };
                }

                case "get_merge_entry":
                    string meId = command.Id ?? "";
                    MergeEntry? foundEntry = await _MergeQueue.GetAsync(meId).ConfigureAwait(false);
                    if (foundEntry == null)
                        return WebSocketCommandError.Create("get_merge_entry", WebSocketCommandErrorCodeEnum.NotFound, "Merge entry not found");
                    else
                        return new { type = "command.result", action = "get_merge_entry", data = (object)foundEntry };

                case "enqueue_merge":
                    MergeEntry newEntry = JsonSerializer.Deserialize<WebSocketDataCommand<MergeEntry>>(rawBody, _JsonOptions)?.Data!;
                    if (_MergeQueue is MergeQueueService wsQueue) wsQueue.Policy.ScrubMergeEntry(newEntry, caller);
                    newEntry = await _MergeQueue.EnqueueAsync(newEntry).ConfigureAwait(false);
                    return new { type = "command.result", action = "enqueue_merge", data = (object)newEntry };

                case "cancel_merge":
                    string cmEntryId = command.Id ?? "";
                    await _MergeQueue.CancelAsync(cmEntryId).ConfigureAwait(false);
                    return new { type = "command.result", action = "cancel_merge", data = (object)new { status = "cancelled" } };

                case "process_merge_queue":
                    await _MergeQueue.ProcessQueueAsync().ConfigureAwait(false);
                    return new { type = "command.result", action = "process_merge_queue", data = (object)new { status = "processed" } };

                // ── Enumerate ────────────────────────────────────────────

                case "enumerate":
                {
                    string entityType = (command.EntityType ?? "").ToLowerInvariant();
                    EnumerationQuery enumQuery = command.Query ?? new EnumerationQuery();
                    Stopwatch enumSw = Stopwatch.StartNew();

                    object? enumData = null;
                    switch (entityType)
                    {
                        case "fleets":
                        case "fleet":
                            EnumerationResult<Fleet> enumFleets = await _Database.Fleets.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumFleets.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumFleets;
                            break;
                        case "vessels":
                        case "vessel":
                            EnumerationResult<Vessel> enumVessels = await _Database.Vessels.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumVessels.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumVessels;
                            break;
                        case "captains":
                        case "captain":
                            EnumerationResult<Captain> enumCaptains = await _Database.Captains.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumCaptains.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumCaptains;
                            break;
                        case "missions":
                        case "mission":
                            EnumerationResult<Mission> enumMissions = await _Database.Missions.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumMissions.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumMissions;
                            break;
                        case "voyages":
                        case "voyage":
                            EnumerationResult<Voyage> enumVoyages = await _Database.Voyages.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumVoyages.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumVoyages;
                            break;
                        case "docks":
                        case "dock":
                            EnumerationResult<Dock> enumDocks = await _Database.Docks.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumDocks.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumDocks;
                            break;
                        case "signals":
                        case "signal":
                            EnumerationResult<Signal> enumSignals = await _Database.Signals.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumSignals.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumSignals;
                            break;
                        case "events":
                        case "event":
                            EnumerationResult<ArmadaEvent> enumEvents = await _Database.Events.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumEvents.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumEvents;
                            break;
                        case "merge_queue":
                        case "merge-queue":
                        case "mergequeue":
                            EnumerationResult<MergeEntry> enumMerge = await _Database.MergeEntries.EnumerateAsync(enumQuery).ConfigureAwait(false);
                            enumMerge.TotalMs = Math.Round(enumSw.Elapsed.TotalMilliseconds, 2);
                            enumData = enumMerge;
                            break;
                    }

                    if (enumData == null)
                        return WebSocketCommandError.Create("enumerate", WebSocketCommandErrorCodeEnum.InvalidArgument, "Unknown entity type: " + entityType + ". Valid types: fleets, vessels, captains, missions, voyages, docks, signals, events, merge_queue");
                    else
                        return new { type = "command.result", action = "enumerate", data = enumData };
                }

                // ── Backup & Restore ─────────────────────────────────────

                case "backup":
                    object backupData = await Mcp.Tools.McpToolHelpers.PerformBackupAsync(_Database, _Settings!, command.OutputPath).ConfigureAwait(false);
                    return new { type = "command.result", action = "backup", data = backupData };

                case "restore":
                {
                    string restoreFilePath = command.FilePath ?? "";
                    if (String.IsNullOrEmpty(restoreFilePath))
                    {
                        return WebSocketCommandError.Create("restore", WebSocketCommandErrorCodeEnum.InvalidArgument, "filePath is required");
                    }
                    object restoreData = await Mcp.Tools.McpToolHelpers.PerformRestoreAsync(_Database, _Settings!, restoreFilePath).ConfigureAwait(false);
                    return new { type = "command.result", action = "restore", data = restoreData };
                }

                // ── Personas ──────────────────────────────────────────────

                case "get_persona":
                    string getPersonaName = command.Id ?? "";
                    Persona? foundPersona = await _Database.Personas.ReadByNameAsync(getPersonaName).ConfigureAwait(false);
                    if (foundPersona == null)
                        return WebSocketCommandError.Create("get_persona", WebSocketCommandErrorCodeEnum.NotFound, "Persona not found");
                    return new { type = "command.result", action = "get_persona", data = (object)foundPersona };

                case "create_persona":
                {
                    Persona? newPersona;
                    try
                    {
                        newPersona = JsonSerializer.Deserialize<WebSocketDataCommand<Persona>>(rawBody, _JsonOptions)?.Data;
                    }
                    catch (Exception ex) when (ex is ArgumentException || ex is JsonException)
                    {
                        return WebSocketCommandError.Create("create_persona", WebSocketCommandErrorCodeEnum.InvalidArgument, "Invalid persona: " + ex.Message);
                    }

                    if (newPersona == null) return WebSocketCommandError.Create("create_persona", WebSocketCommandErrorCodeEnum.InvalidArgument, "data is required");
                    PersonaWriteResult created = await _PersonaWrites.CreateAsync(caller!, newPersona).ConfigureAwait(false);
                    if (created.Status != PersonaWriteStatusEnum.Ok) return PersonaError("create_persona", created);
                    return new { type = "command.result", action = "create_persona", data = (object)created.Persona! };
                }

                case "update_persona":
                {
                    PersonaUpdateRequest update = JsonSerializer.Deserialize<WebSocketDataCommand<PersonaUpdateRequest>>(rawBody, _JsonOptions)?.Data ?? new PersonaUpdateRequest();
                    // Same rule as REST: the default captain changes only when data carries it, and null or empty clears it.
                    PersonaUpdateFieldPresence? personaPresence = JsonSerializer.Deserialize<WebSocketDataCommand<PersonaUpdateFieldPresence>>(rawBody, _JsonOptions)?.Data;
                    bool hasDefaultCaptain = personaPresence?.HasDefaultCaptainId ?? false;
                    personaPresence?.ApplyTo(update);
                    PersonaWriteResult updated = await _PersonaWrites.UpdateAsync(caller!, command.Id ?? "", update, hasDefaultCaptain).ConfigureAwait(false);
                    if (updated.Status != PersonaWriteStatusEnum.Ok) return PersonaError("update_persona", updated);
                    return new { type = "command.result", action = "update_persona", data = (object)updated.Persona! };
                }

                case "delete_persona":
                {
                    string delPersonaName = command.Id ?? "";
                    PersonaWriteResult deleted = await _PersonaWrites.DeleteAsync(caller!, delPersonaName).ConfigureAwait(false);
                    if (deleted.Status != PersonaWriteStatusEnum.Ok) return PersonaError("delete_persona", deleted);
                    return new { type = "command.result", action = "delete_persona", data = (object)new { Status = "deleted", Name = delPersonaName } };
                }

                // ── Prompt Templates ─────────────────────────────────────────

                case "get_prompt_template":
                    string getTemplateName = command.Id ?? "";
                    PromptTemplate? foundTemplate = await _Database.PromptTemplates.ReadByNameAsync(getTemplateName).ConfigureAwait(false);
                    if (foundTemplate == null)
                        return WebSocketCommandError.Create("get_prompt_template", WebSocketCommandErrorCodeEnum.NotFound, "Prompt template not found");
                    return new { type = "command.result", action = "get_prompt_template", data = (object)foundTemplate };

                case "update_prompt_template":
                    string updTemplateName = command.Id ?? "";
                    PromptTemplate? existTemplate = await _Database.PromptTemplates.ReadByNameAsync(updTemplateName).ConfigureAwait(false);
                    if (existTemplate == null)
                        return WebSocketCommandError.Create("update_prompt_template", WebSocketCommandErrorCodeEnum.NotFound, "Prompt template not found");
                    else
                    {
                        PromptTemplate patchTemplate = JsonSerializer.Deserialize<WebSocketDataCommand<PromptTemplate>>(rawBody, _JsonOptions)?.Data!;
                        if (patchTemplate.Content != null) existTemplate.Content = patchTemplate.Content;
                        if (patchTemplate.Description != null) existTemplate.Description = patchTemplate.Description;
                        existTemplate = await _Database.PromptTemplates.UpdateAsync(existTemplate).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_prompt_template", data = (object)existTemplate };
                    }

                // ── Pipelines ────────────────────────────────────────────────

                case "get_pipeline":
                    string getPipelineName = command.Id ?? "";
                    Pipeline? foundPipeline = await _Database.Pipelines.ReadByNameAsync(getPipelineName).ConfigureAwait(false);
                    if (foundPipeline == null)
                        return WebSocketCommandError.Create("get_pipeline", WebSocketCommandErrorCodeEnum.NotFound, "Pipeline not found");
                    return new { type = "command.result", action = "get_pipeline", data = (object)foundPipeline };

                case "create_pipeline":
                    Pipeline newPipeline = JsonSerializer.Deserialize<WebSocketDataCommand<Pipeline>>(rawBody, _JsonOptions)?.Data!;
                    newPipeline.JudgeStrength ??= Armada.Core.Enums.JudgeStrengthPolicyEnum.Wait;
                    CollectionBounds.Validate(newPipeline);
                    string? newPipelineReferenceError = await new CaptainReferenceValidator(_Database).CheckStagesAsync(null, newPipeline.Stages).ConfigureAwait(false);
                    if (newPipelineReferenceError != null)
                        return WebSocketCommandError.Create("create_pipeline", WebSocketCommandErrorCodeEnum.InvalidArgument, newPipelineReferenceError);
                    await DuplicateEntityGuard.EnsurePipelineNameAvailableAsync(_Database, newPipeline).ConfigureAwait(false);
                    newPipeline = await _Database.Pipelines.CreateAsync(newPipeline).ConfigureAwait(false);
                    return new { type = "command.result", action = "create_pipeline", data = (object)newPipeline };

                case "update_pipeline":
                    string updPipelineName = command.Id ?? "";
                    Pipeline? existPipeline = await _Database.Pipelines.ReadByNameAsync(updPipelineName).ConfigureAwait(false);
                    if (existPipeline == null)
                        return WebSocketCommandError.Create("update_pipeline", WebSocketCommandErrorCodeEnum.NotFound, "Pipeline not found");
                    else
                    {
                        Pipeline patchPipeline = JsonSerializer.Deserialize<WebSocketDataCommand<Pipeline>>(rawBody, _JsonOptions)?.Data!;
                        if (patchPipeline.Description != null) existPipeline.Description = patchPipeline.Description;
                        if (patchPipeline.JudgeStrength.HasValue) existPipeline.JudgeStrength = patchPipeline.JudgeStrength;
                        PipelineStagesPresence? sentPipeline = JsonSerializer.Deserialize<WebSocketDataCommand<PipelineStagesPresence>>(rawBody, _JsonOptions)?.Data;
                        if (sentPipeline != null && sentPipeline.MaxArchitectSlicesSent) existPipeline.MaxArchitectSlices = patchPipeline.MaxArchitectSlices;
                        if (sentPipeline != null && sentPipeline.MaxParallelSlicesSent) existPipeline.MaxParallelSlices = patchPipeline.MaxParallelSlices;
                        if (patchPipeline.Stages != null && patchPipeline.Stages.Count > 0)
                        {
                            string? updPipelineReferenceError = await new CaptainReferenceValidator(_Database).CheckStagesAsync(null, patchPipeline.Stages).ConfigureAwait(false);
                            if (updPipelineReferenceError != null)
                                return WebSocketCommandError.Create("update_pipeline", WebSocketCommandErrorCodeEnum.InvalidArgument, updPipelineReferenceError);
                            PipelineStagesPresence? sentStages = JsonSerializer.Deserialize<WebSocketDataCommand<PipelineStagesPresence>>(rawBody, _JsonOptions)?.Data;
                            PipelineStageMerge.PreserveOmitted(existPipeline.Stages, patchPipeline.Stages, sentStages?.Stages);
                            existPipeline.Stages = patchPipeline.Stages;
                            foreach (PipelineStage stage in existPipeline.Stages)
                                stage.PipelineId = existPipeline.Id;
                        }
                        CollectionBounds.Validate(existPipeline);
                        existPipeline = await _Database.Pipelines.UpdateAsync(existPipeline).ConfigureAwait(false);
                        return new { type = "command.result", action = "update_pipeline", data = (object)existPipeline };
                    }

                case "delete_pipeline":
                    string delPipelineName = command.Id ?? "";
                    Pipeline? delPipeline = await _Database.Pipelines.ReadByNameAsync(delPipelineName).ConfigureAwait(false);
                    if (delPipeline == null)
                        return WebSocketCommandError.Create("delete_pipeline", WebSocketCommandErrorCodeEnum.NotFound, "Pipeline not found");
                    if (delPipeline.IsBuiltIn)
                        return WebSocketCommandError.Create("delete_pipeline", WebSocketCommandErrorCodeEnum.Conflict, "Cannot delete built-in pipeline");
                    ObjectiveService objectives = new ObjectiveService(_Database);
                    await objectives.ClearSuggestedPipelineAsync(delPipeline.Id).ConfigureAwait(false);
                    await _Database.Pipelines.DeleteAsync(delPipeline.Id).ConfigureAwait(false);
                    return new { type = "command.result", action = "delete_pipeline", data = (object)new { Status = "deleted", Name = delPipelineName } };

                // ── Black box ──────────────────────────────────────────────

                case "blackbox.get":
                case "blackbox.brief":
                case "blackbox.list":
                    return await HandleBlackBoxAsync(action, command, rawBody, caller).ConfigureAwait(false);

                // ── Default ────────────────────────────────────────────────

                default:
                    return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.UnknownAction, "Unknown action: " + action);
            }
        }

        private async Task<object> HandleBlackBoxAsync(string action, WebSocketCommand command, string rawBody, AuthContext? caller)
        {
            if (BlackBox == null) return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, "The black box is not available on this server.");
            AuthContext ctx = caller ?? AuthContext.Authenticated(Armada.Core.Constants.DefaultTenantId, Armada.Core.Constants.DefaultUserId, true, true, "WebSocket", null, null);
            try
            {
                if (action == "blackbox.list")
                {
                    BlackBoxEnumerateRequest query = JsonSerializer.Deserialize<WebSocketDataCommand<BlackBoxEnumerateRequest>>(rawBody, _JsonOptions)?.Data ?? new BlackBoxEnumerateRequest();
                    if (command.Query != null)
                    {
                        query.PageNumber = command.Query.PageNumber;
                        query.PageSize = command.Query.PageSize;
                        query.Order = command.Query.Order;
                    }

                    EnumerationResult<BlackBoxEntrySummary> page = await BlackBox.EnumerateAsync(ctx, query).ConfigureAwait(false);
                    return new { type = "command.result", action = action, data = (object)page };
                }

                WebSocketBlackBoxData data = JsonSerializer.Deserialize<WebSocketDataCommand<WebSocketBlackBoxData>>(rawBody, _JsonOptions)?.Data ?? new WebSocketBlackBoxData();
                string? id = String.IsNullOrWhiteSpace(command.Id) ? null : command.Id.Trim();
                string? entryId = data.EntryId;
                string? missionId = data.MissionId;
                string? voyageId = data.VoyageId;
                if (id != null && entryId == null && missionId == null && voyageId == null)
                {
                    if (id.StartsWith(Armada.Core.Constants.MissionIdPrefix, StringComparison.Ordinal)) missionId = id;
                    else if (id.StartsWith(Armada.Core.Constants.VoyageIdPrefix, StringComparison.Ordinal)) voyageId = id;
                    else entryId = id;
                }

                string resolved = await BlackBox.ResolveEntryIdAsync(ctx, missionId, voyageId, entryId).ConfigureAwait(false);
                if (action == "blackbox.get")
                {
                    BlackBoxEntry entry = await BlackBox.GetEntryAsync(ctx, resolved, data.IncludeRecord ?? true).ConfigureAwait(false);
                    return new { type = "command.result", action = action, data = (object)entry };
                }

                string brief = await BlackBox.GetBriefAsync(ctx, resolved, data.RedactHosts ?? false).ConfigureAwait(false);
                return new { type = "command.result", action = action, data = (object)new BlackBoxBriefResult { EntryId = resolved, Brief = brief } };
            }
            catch (Armada.Core.BlackBox.BlackBoxNotFoundException ex)
            {
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.NotFound, ex.Message);
            }
            catch (Armada.Core.BlackBox.BlackBoxStoreUnavailableException ex)
            {
                return WebSocketCommandError.Create(action, WebSocketCommandErrorCodeEnum.Unavailable, ex.Message);
            }
            catch (Armada.Core.BlackBox.BlackBoxException ex)
            {
                return WebSocketCommandError.Create(action, ex is Armada.Core.BlackBox.BlackBoxObjectMissingException ? WebSocketCommandErrorCodeEnum.NotFound : WebSocketCommandErrorCodeEnum.Conflict, ex.Message);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is JsonException || ex is UnauthorizedAccessException)
            {
                return WebSocketCommandError.FromException(action, ex);
            }
        }

        private bool IsValidTransition(MissionStatusEnum current, MissionStatusEnum target)
        {
            return MissionStateMachine.IsValidTransition(current, target);
        }

        private static WebSocketCommandError PersonaError(string action, PersonaWriteResult result)
        {
            WebSocketCommandErrorCodeEnum code = result.Status == PersonaWriteStatusEnum.NotFound ? WebSocketCommandErrorCodeEnum.NotFound
                : result.Status == PersonaWriteStatusEnum.Forbidden ? WebSocketCommandErrorCodeEnum.Forbidden
                : WebSocketCommandErrorCodeEnum.InvalidArgument;
            return WebSocketCommandError.Create(action, code, result.Message);
        }
}
}
