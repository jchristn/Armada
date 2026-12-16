namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server;

    /// <summary>
    /// Registers MCP tools for captain operations (get, create, update, stop, delete, log).
    /// </summary>
    public static class McpCaptainTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers captain MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for captain data access.</param>
        /// <param name="admiral">Admiral service for captain orchestration.</param>
        /// <param name="settings">Armada settings, or null if unavailable.</param>
        /// <param name="onStopCaptain">Optional callback invoked when a captain is stopped.</param>
        /// <param name="agentLifecycle">Optional lifecycle handler used for model validation.</param>
        /// <param name="captainToolService">Optional captain tool availability service.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, IAdmiralService admiral, ArmadaSettings? settings, Func<string, Task>? onStopCaptain = null, AgentLifecycleHandler? agentLifecycle = null, CaptainToolService? captainToolService = null)
        {
            register(
                "get_captain",
                "Get details of a specific captain (AI agent)",
                new
                {
                    type = "object",
                    properties = new
                    {
                        captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                    },
                    required = new[] { "captainId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    CaptainIdArgs request = JsonSerializer.Deserialize<CaptainIdArgs>(args!.Value, _JsonOptions)!;
                    string captainId = request.CaptainId;
                    Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, captainId).ConfigureAwait(false);
                    if (captain == null) return (object)McpToolError.NotFound("Captain not found");
                    return (object)captain;
                });

            if (settings != null)
            {
                FirstResponseObservationService firstResponses = new FirstResponseObservationService(database, settings);
                register(
                    "get_captain_first_response",
                    "Observed time to first response (p50, p95, max) of a captain over its most recent stage attempts (default 50). Display only: use it to choose a first-response timeout; nothing changes a setting automatically.",
                    new
                    {
                        type = "object",
                        properties = new
                        {
                            captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                        },
                        required = new[] { "captainId" }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        CaptainIdArgs request = JsonSerializer.Deserialize<CaptainIdArgs>(args!.Value, _JsonOptions)!;
                        Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, request.CaptainId).ConfigureAwait(false);
                        if (captain == null) return (object)McpToolError.NotFound("Captain not found");
                        return (object)await firstResponses.ObserveCaptainAsync(captain.Id).ConfigureAwait(false);
                    });

                StageSpeedService speeds = new StageSpeedService(database, settings);
                register(
                    "get_captain_stage_speed",
                    "Observed stage duration of a captain per persona (p50, p95, samples) over its most recent completed stages (default 50), with the fleet median and a slow flag (p50 more than 5 times the fleet median). Routing breaks ties by it and the Fastest strategy ranks by it.",
                    new
                    {
                        type = "object",
                        properties = new
                        {
                            captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                        },
                        required = new[] { "captainId" }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        CaptainIdArgs request = JsonSerializer.Deserialize<CaptainIdArgs>(args!.Value, _JsonOptions)!;
                        Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, request.CaptainId).ConfigureAwait(false);
                        if (captain == null) return (object)McpToolError.NotFound("Captain not found");
                        return (object)await speeds.ReadCaptainAsync(captain.TenantId, captain.Id).ConfigureAwait(false);
                    });

                register(
                    "get_stage_speed",
                    "Observed stage duration per persona of every captain with completed stages in the caller's tenant: p50, p95, samples, the fleet median and which captains are slow.",
                    new
                    {
                        type = "object",
                        properties = new { }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        return (object)await speeds.ReadAsync(caller.IsAdmin ? null : caller.TenantId).ConfigureAwait(false);
                    });
            }

            register(
                "release_captain",
                "Lift a captain's quarantine, returning it to the Idle pool so tier selection can hand it work again.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                    },
                    required = new[] { "captainId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    CaptainIdArgs request = JsonSerializer.Deserialize<CaptainIdArgs>(args!.Value, _JsonOptions)!;
                    Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, request.CaptainId).ConfigureAwait(false);
                    if (captain == null) return (object)McpToolError.NotFound("Captain not found");
                    if (captain.State != CaptainStateEnum.Quarantined)
                        return (object)new { Status = "not_quarantined", CaptainId = captain.Id };

                    captain.State = CaptainStateEnum.Idle;
                    captain.QuarantineUntilUtc = null;
                    captain.QuarantineReason = null;
                    captain.LastUpdateUtc = DateTime.UtcNow;
                    captain = await database.Captains.UpdateAsync(captain).ConfigureAwait(false);
                    return (object)captain;
                });

            if (captainToolService != null)
            {
                register(
                    "get_captain_tools",
                    "Describe the runtime-visible tool sources (at most 256) and tool counts of a specific captain, with one page of its named tools (Tools: pageNumber, pageSize 1 to 1000 default 10, ordered by source kind, source, and name). A snapshot from the last 60 seconds is reused for paging unless refresh is true.",
                    new
                    {
                        type = "object",
                        properties = new
                        {
                            captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" },
                            pageNumber = new { type = "integer", description = "One-based page of tools (default 1)" },
                            pageSize = new { type = "integer", description = "Tools per page, 1 to 1000 (default 10)" },
                            sourceKind = new { type = "string", description = "Only tools of this source kind: McpServer, RuntimeBuiltIn, or Internal" },
                            refresh = new { type = "boolean", description = "true to probe the runtime again instead of reusing the recent snapshot" }
                        },
                        required = new[] { "captainId" }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        CaptainToolsArgs request = JsonSerializer.Deserialize<CaptainToolsArgs>(args!.Value, _JsonOptions)!;
                        string captainId = request.CaptainId;
                        CaptainToolsQuery query = new CaptainToolsQuery
                        {
                            PageNumber = request.PageNumber ?? 1,
                            PageSize = request.PageSize ?? 10,
                            Refresh = request.Refresh ?? false
                        };
                        if (!String.IsNullOrWhiteSpace(request.SourceKind))
                        {
                            if (!EnumNames.TryParse(request.SourceKind.Trim(), true, out CaptainToolSourceKindEnum kind))
                                return (object)McpToolError.InvalidArgument("sourceKind must be McpServer, RuntimeBuiltIn, or Internal.");
                            query.SourceKind = kind;
                        }

                        Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, captainId).ConfigureAwait(false);
                        if (captain == null) return (object)McpToolError.NotFound("Captain not found");
                        return await captainToolService.DescribeAsync(captain, query).ConfigureAwait(false);
                    });
            }

            register(
                "create_captain",
                "Register a new captain (AI agent)",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Captain display name" },
                        runtime = new { type = "string", description = "Agent runtime: " + McpToolHelpers.EnumNames<AgentRuntimeEnum>() },
                        systemInstructions = new { type = "string", description = "System instructions for this captain -- injected into every mission prompt to specialize behavior" },
                        model = new { type = "string", description = "AI model identifier; null means runtime default" },
                        modelEndpointId = new { type = "string", description = "Managed inference endpoint ID (mep_ prefix) for an ApiEndpoint captain; persona priorities with runtime ApiEndpoint and this endpoint select it" },
                        reasoningEffort = new { type = "string", description = "Reasoning effort: " + McpToolHelpers.EnumNames<ReasoningEffortEnum>() + ". Translated per runtime (Claude thinking budget, Codex reasoning effort, Mux --effort). Ignored by runtimes without a control." },
                        tier = new { type = "string", description = "Capability tier for dispatch routing: Economy, Standard, or Premium. Empty auto-classifies from the model name." },
                        loginId = new { type = "string", description = "Runtime login (rlg_ prefix) the captain runs as; its runtime and host must match the captain's. Omit for the host default login" },
                        allowedPersonas = new { type = "string", description = "JSON array of persona names this captain can fill, e.g. [\"Worker\",\"Judge\"]. Null means any persona." },
                        preferredPersona = new { type = "string", description = "Preferred persona for dispatch routing priority" },
                        muxConfigDirectory = new { type = "string", description = "Optional Mux config directory override" },
                        muxEndpoint = new { type = "string", description = "Named Mux endpoint for this captain" },
                        muxBaseUrl = new { type = "string", description = "Optional Mux base URL override" },
                        muxAdapterType = new { type = "string", description = "Optional Mux adapter type override" },
                        muxTemperature = new { type = "number", description = "Optional Mux temperature override" },
                        muxMaxTokens = new { type = "integer", description = "Optional Mux max tokens override" },
                        muxSystemPromptPath = new { type = "string", description = "Optional Mux system prompt file path" },
                        muxApprovalPolicy = new { type = "string", description = "Optional Mux approval policy override" },
                        maxConcurrency = new { type = "integer", description = "Maximum simultaneous missions, 1..256 and bounded by the server ceiling. Defaults: CLI 1, ApiEndpoint/Mux 4. Lowering does not stop existing work." },
                        firstResponseTimeoutMs = new { type = "integer", description = "First-response timeout for stages this captain runs, in milliseconds, 1000 to 1800000; 0 clears it. A stage or persona setting wins over it; it wins over the endpoint and server" },
                        stageBudgetMinutes = new { type = "integer", description = "Run-time budget for stages this captain runs, in minutes, 1 to 1440; 0 clears it" },
                        overrunAction = new { type = "string", description = "What happens when a stage on this captain overruns: " + McpToolHelpers.EnumNames<StageOverrunActionEnum>() + "; an empty string clears it" },
                        active = new { type = "boolean", description = "Whether this captain may accept new work. Defaults true on create; omit on update to preserve. Disabling preserves in-flight work." },
                        autoApprove = new { type = "boolean", description = "Whether the CLI captain runs with its auto-approve or permission-bypass flag (default true). False runs it without auto-approve where the runtime supports it (Claude Code acceptEdits, Codex workspace-write sandbox, Gemini auto_edit, Cursor without --force, OpenCode without --auto, Pi without its bash and powershell tools, Mux deny)." }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    CaptainCreateArgs request = JsonSerializer.Deserialize<CaptainCreateArgs>(args!.Value, _JsonOptions)!;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Captain captain = new Captain();
                    captain.TenantId = String.IsNullOrEmpty(caller.TenantId) ? ArmadaConstants.DefaultTenantId : caller.TenantId;
                    captain.UserId = caller.UserId;
                    captain.Name = request.Name;
                    if (!String.IsNullOrEmpty(request.Runtime) && Enum.TryParse<AgentRuntimeEnum>(request.Runtime, true, out AgentRuntimeEnum rt))
                        captain.Runtime = rt;
                    captain.SystemInstructions = request.SystemInstructions;
                    captain.Model = String.IsNullOrWhiteSpace(request.Model) ? null : request.Model;
                    captain.ModelEndpointId = String.IsNullOrWhiteSpace(request.ModelEndpointId) ? null : request.ModelEndpointId;
                    captain.AllowedPersonas = request.AllowedPersonas;
                    captain.PreferredPersona = request.PreferredPersona;
                    captain.ReasoningEffort = ParseReasoningEffort(request.ReasoningEffort);
                    captain.Tier = ParseTier(request.Tier);
                    captain.LoginId = request.LoginId;
                    ApplyMuxOptions(captain, request);
                    captain.MaxConcurrency = request.MaxConcurrency.HasValue
                        ? ConcurrencyClamp.CaptainLimit(request.MaxConcurrency.Value, settings?.Concurrency.MaxCaptainConcurrency ?? 256)
                        : CaptainConcurrencyDefaults.For(captain.Runtime, settings?.Concurrency);
                    captain.Active = request.Active ?? true;
                    captain.RuntimeOptionsJson = CaptainRuntimeOptions.WithAutoApprove(captain.RuntimeOptionsJson, request.AutoApprove);
                    string? stageTimeError = ApplyStageTime(captain, request.FirstResponseTimeoutMs, request.StageBudgetMinutes, request.OverrunAction);
                    if (stageTimeError != null) return (object)McpToolError.InvalidArgument(stageTimeError);

                    if (agentLifecycle != null)
                    {
                        CaptainModelValidationFailure? validationFailure = await agentLifecycle.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                        if (validationFailure != null) return (object)McpToolError.InvalidArgument(validationFailure.Message, validationFailure.Reason.ToString());
                    }

                    try
                    {
                        await RuntimeLoginBindingValidator.ValidateAsync(database, captain, default, true).ConfigureAwait(false);
                    }
                    catch (RuntimeLoginMismatchException loginEx)
                    {
                        return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(loginEx), RuntimeLoginMismatchException.ErrorCode);
                    }

                    await DuplicateEntityGuard.EnsureCaptainNameAvailableAsync(database, captain).ConfigureAwait(false);
                    await TenantEntitlementGuard.EnsureCanCreateAsync(database, captain.TenantId, TenantLimitKindEnum.Captains).ConfigureAwait(false);
                    captain = await database.Captains.CreateAsync(captain).ConfigureAwait(false);
                    return (object)captain;
                });

            register(
                "update_captain",
                "Update a captain's name or runtime. Operational fields (state, process, mission) are preserved.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" },
                        name = new { type = "string", description = "New display name" },
                        runtime = new { type = "string", description = "New agent runtime: " + McpToolHelpers.EnumNames<AgentRuntimeEnum>() },
                        systemInstructions = new { type = "string", description = "New system instructions for this captain" },
                        model = new { type = "string", description = "New AI model identifier; null means runtime default" },
                        modelEndpointId = new { type = "string", description = "Managed inference endpoint ID (mep_ prefix) for an ApiEndpoint captain; empty string clears it, omitting it keeps it" },
                        reasoningEffort = new { type = "string", description = "Reasoning effort: " + McpToolHelpers.EnumNames<ReasoningEffortEnum>() + ". Empty string clears it. Translated per runtime (Claude thinking budget, Codex reasoning effort, Mux --effort)." },
                        tier = new { type = "string", description = "Capability tier: Economy, Standard, or Premium. Empty string clears it (auto-classify from model)." },
                        loginId = new { type = "string", description = "Runtime login (rlg_ prefix) the captain runs as. Empty string returns it to the host default login; omit to keep" },
                        allowedPersonas = new { type = "string", description = "JSON array of persona names this captain can fill, e.g. [\"Worker\",\"Judge\"]. Null means any persona." },
                        preferredPersona = new { type = "string", description = "Preferred persona for dispatch routing priority" },
                        muxConfigDirectory = new { type = "string", description = "Optional Mux config directory override; empty string clears it" },
                        muxEndpoint = new { type = "string", description = "Named Mux endpoint; empty string clears it" },
                        muxBaseUrl = new { type = "string", description = "Optional Mux base URL override; empty string clears it" },
                        muxAdapterType = new { type = "string", description = "Optional Mux adapter type override; empty string clears it" },
                        muxTemperature = new { type = "number", description = "Optional Mux temperature override" },
                        muxMaxTokens = new { type = "integer", description = "Optional Mux max tokens override" },
                        muxSystemPromptPath = new { type = "string", description = "Optional Mux system prompt file path; empty string clears it" },
                        muxApprovalPolicy = new { type = "string", description = "Optional Mux approval policy override; empty string clears it" },
                        maxConcurrency = new { type = "integer", description = "Maximum simultaneous missions, 1..256 and bounded by the server ceiling. Defaults: CLI 1, ApiEndpoint/Mux 4. Lowering does not stop existing work." },
                        firstResponseTimeoutMs = new { type = "integer", description = "First-response timeout for stages this captain runs, in milliseconds, 1000 to 1800000; 0 clears it. A stage or persona setting wins over it; it wins over the endpoint and server" },
                        stageBudgetMinutes = new { type = "integer", description = "Run-time budget for stages this captain runs, in minutes, 1 to 1440; 0 clears it" },
                        overrunAction = new { type = "string", description = "What happens when a stage on this captain overruns: " + McpToolHelpers.EnumNames<StageOverrunActionEnum>() + "; an empty string clears it" },
                        active = new { type = "boolean", description = "Whether this captain may accept new work. Defaults true on create; omit on update to preserve. Disabling preserves in-flight work." },
                        autoApprove = new { type = "boolean", description = "Whether the CLI captain runs with its auto-approve or permission-bypass flag. Omit to keep the current value." }
                    },
                    required = new[] { "captainId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    CaptainUpdateArgs request = JsonSerializer.Deserialize<CaptainUpdateArgs>(args!.Value, _JsonOptions)!;
                    string captainId = request.CaptainId;
                    Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, captainId).ConfigureAwait(false);
                    if (captain == null) return (object)McpToolError.NotFound("Captain not found");
                    if (request.Active.HasValue) captain.Active = request.Active.Value;
                    Captain storedBinding = new Captain(captain.Name, captain.Runtime)
                    {
                        Model = captain.Model,
                        ModelEndpointId = captain.ModelEndpointId
                    };
                    if (request.Name != null)
                        captain.Name = request.Name;
                    if (!String.IsNullOrEmpty(request.Runtime) && Enum.TryParse<AgentRuntimeEnum>(request.Runtime, true, out AgentRuntimeEnum rt))
                        captain.Runtime = rt;
                    if (request.SystemInstructions != null)
                        captain.SystemInstructions = request.SystemInstructions;
                    if (request.Model != null)
                        captain.Model = String.IsNullOrWhiteSpace(request.Model) ? null : request.Model;
                    if (request.ModelEndpointId != null)
                        captain.ModelEndpointId = String.IsNullOrWhiteSpace(request.ModelEndpointId) ? null : request.ModelEndpointId;
                    if (request.AllowedPersonas != null)
                        captain.AllowedPersonas = request.AllowedPersonas;
                    if (request.PreferredPersona != null)
                        captain.PreferredPersona = request.PreferredPersona;
                    if (request.ReasoningEffort != null)
                        captain.ReasoningEffort = ParseReasoningEffort(request.ReasoningEffort);
                    if (request.Tier != null)
                        captain.Tier = ParseTier(request.Tier);
                    if (request.LoginId != null)
                        captain.LoginId = request.LoginId;
                    bool? existingAutoApprove = CaptainRuntimeOptions.GetExplicitAutoApprove(captain.RuntimeOptionsJson);
                    try
                    {
                        ApplyMuxOptions(captain, request, captain.Runtime == AgentRuntimeEnum.Mux ? captain : null);
                        captain.RuntimeOptionsJson = CaptainRuntimeOptions.WithAutoApprove(captain.RuntimeOptionsJson, request.AutoApprove ?? existingAutoApprove);
                    }
                    catch (Exception ex)
                    {
                        return (object)McpToolError.InvalidArgument(ex.Message, CaptainModelValidationFailureEnum.InvalidRuntimeOptions.ToString());
                    }

                    // Live model validation runs only when the merged update changes Model, Runtime, or ModelEndpointId.
                    if (agentLifecycle != null && AgentLifecycleHandler.ModelBindingChanged(storedBinding, captain))
                    {
                        CaptainModelValidationFailure? validationFailure = await agentLifecycle.Models.ValidateCaptainModelDetailedAsync(captain).ConfigureAwait(false);
                        if (validationFailure != null) return (object)McpToolError.InvalidArgument(validationFailure.Message, validationFailure.Reason.ToString());
                    }

                    try
                    {
                        await RuntimeLoginBindingValidator.ValidateAsync(database, captain, default, true).ConfigureAwait(false);
                    }
                    catch (RuntimeLoginMismatchException loginEx)
                    {
                        return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(loginEx), RuntimeLoginMismatchException.ErrorCode);
                    }

                    string? updateStageTimeError = ApplyStageTime(captain, request.FirstResponseTimeoutMs, request.StageBudgetMinutes, request.OverrunAction);
                    if (updateStageTimeError != null) return (object)McpToolError.InvalidArgument(updateStageTimeError);
                    captain.LastUpdateUtc = DateTime.UtcNow;
                    await DuplicateEntityGuard.EnsureCaptainNameAvailableAsync(database, captain).ConfigureAwait(false);
                    if (request.MaxConcurrency.HasValue) captain.MaxConcurrency = ConcurrencyClamp.CaptainLimit(request.MaxConcurrency.Value, settings?.Concurrency.MaxCaptainConcurrency ?? 256);
                    captain = await database.Captains.UpdateAsync(captain, updateActive: request.Active.HasValue, updateConcurrency: request.MaxConcurrency.HasValue).ConfigureAwait(false);
                    return (object)captain;
                });

            register(
                "stop_captain",
                "Stop a specific captain agent, killing its process and recalling it to idle state",
                new
                {
                    type = "object",
                    properties = new
                    {
                        captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                    },
                    required = new[] { "captainId" }
                },
                async (args) =>
                {
                    CaptainIdArgs request = JsonSerializer.Deserialize<CaptainIdArgs>(args!.Value, _JsonOptions)!;
                    string captainId = request.CaptainId;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, captainId).ConfigureAwait(false);

                    // Same typed answer for an id that does not exist and for one in another tenant.
                    if (captain == null) return (object)McpToolError.NotFound("Captain not found: " + captainId);
                    if (onStopCaptain != null)
                        await onStopCaptain(captainId).ConfigureAwait(false);
                    await admiral.RecallCaptainAsync(captainId, new OperatorStopContext(OperatorStopContext.SourceMcpStopCaptain, caller.UserId)).ConfigureAwait(false);
                    return (object)new { Status = "stopped", CaptainId = captainId };
                });

            register(
                "stop_all",
                "Emergency stop all running captains",
                new { type = "object", properties = new { } },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (McpCallerScope.IsGlobal(caller))
                    {
                        await admiral.RecallAllAsync(new OperatorStopContext(OperatorStopContext.SourceMcpStopAll, caller.UserId)).ConfigureAwait(false);
                        return (object)new { Status = "all_stopped" };
                    }

                    // A tenant admin stops only the working captains of their own tenant.
                    List<Captain> working = await database.Captains.EnumerateByStateAsync(CaptainStateEnum.Working).ConfigureAwait(false);
                    foreach (Captain captain in working)
                    {
                        if (!McpCallerScope.CanAccess(caller, captain.TenantId, captain.UserId)) continue;
                        if (onStopCaptain != null)
                            await onStopCaptain(captain.Id).ConfigureAwait(false);
                        await admiral.RecallCaptainAsync(captain.Id, new OperatorStopContext(OperatorStopContext.SourceMcpStopAll, caller.UserId)).ConfigureAwait(false);
                    }
                    return (object)new { Status = "all_stopped" };
                });

            register(
                "delete_captain",
                "Delete a captain. If working, the captain is recalled first.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" }
                    },
                    required = new[] { "captainId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    CaptainIdArgs request = JsonSerializer.Deserialize<CaptainIdArgs>(args!.Value, _JsonOptions)!;
                    string captainId = request.CaptainId;
                    Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, captainId).ConfigureAwait(false);
                    if (captain == null) return (object)McpToolError.NotFound("Captain not found");

                    // Block deletion of working captains
                    if (captain.State == CaptainStateEnum.Working)
                        return (object)McpToolError.Conflict("Cannot delete captain while state is Working. Stop the captain first.");

                    // Block deletion if captain has active missions
                    List<Mission> captainMissions = await database.Missions.EnumerateByCaptainAsync(captainId).ConfigureAwait(false);
                    int activeMissionCount = captainMissions.Count(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress);
                    if (activeMissionCount > 0)
                        return (object)McpToolError.Conflict("Cannot delete captain with " + activeMissionCount + " active mission(s) in Assigned or InProgress status. Cancel or complete them first.");

                    await database.Captains.DeleteAsync(captainId).ConfigureAwait(false);
                    return (object)new { Status = "deleted", CaptainId = captainId };
                });

            register(
                "delete_captains",
                "Permanently delete multiple captains from the database by ID. Captains that are Working or have active missions are skipped. At most 1000 ids (InvalidArgument, Code CollectionLimitExceeded, otherwise). Returns a summary of deleted and skipped entries. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        ids = new { type = "array", items = new { type = "string" }, description = "List of captain IDs to delete (cpt_ prefix)" }
                    },
                    required = new[] { "ids" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    DeleteMultipleArgs request = JsonSerializer.Deserialize<DeleteMultipleArgs>(args!.Value, _JsonOptions)!;
                    if (request.Ids == null || request.Ids.Count == 0)
                        return (object)McpToolError.InvalidArgument("ids is required and must not be empty");
                    CollectionLimits.RequireRequestItems(request.Ids, "Ids");

                    DeleteMultipleResult result = new DeleteMultipleResult();
                    foreach (string id in request.Ids)
                    {
                        if (String.IsNullOrEmpty(id))
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                            continue;
                        }
                        Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, id).ConfigureAwait(false);
                        if (captain == null)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                            continue;
                        }
                        if (captain.State == CaptainStateEnum.Working)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete captain while state is Working. Stop the captain first."));
                            continue;
                        }
                        List<Mission> captainMissions = await database.Missions.EnumerateByCaptainAsync(id).ConfigureAwait(false);
                        int activeMissionCount = captainMissions.Count(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress);
                        if (activeMissionCount > 0)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete captain with " + activeMissionCount + " active mission(s). Cancel or complete them first."));
                            continue;
                        }
                        await database.Captains.DeleteAsync(id).ConfigureAwait(false);
                        result.Deleted++;
                    }
                    result.ResolveStatus();
                    return (object)result;
                });

            // Captain log requires settings
            if (settings != null)
            {
                register(
                    "get_captain_log",
                    "Get the current session log for a captain. Supports pagination.",
                    new
                    {
                        type = "object",
                        properties = new
                        {
                            captainId = new { type = "string", description = "Captain ID (cpt_ prefix)" },
                            lines = new { type = "integer", description = "Number of lines to return (default 100)" },
                            offset = new { type = "integer", description = "Line offset to start from (default 0)" }
                        },
                        required = new[] { "captainId" }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        CaptainLogArgs request = JsonSerializer.Deserialize<CaptainLogArgs>(args!.Value, _JsonOptions)!;
                        string captainId = request.CaptainId;
                        Captain? captain = await McpCallerScope.ReadCaptainAsync(database, caller, captainId).ConfigureAwait(false);
                        if (captain == null) return (object)McpToolError.NotFound("Captain not found");

                        string pointerPath = Path.Combine(settings.LogDirectory, "captains", captainId + ".current");
                        string? logPath = null;

                        if (File.Exists(pointerPath))
                        {
                            string target = (await McpToolHelpers.ReadTextFileSafeAsync(pointerPath).ConfigureAwait(false)).Trim();
                            if (File.Exists(target))
                                logPath = target;
                        }

                        if (logPath == null)
                            return (object)new { CaptainId = captainId, Log = "", Lines = 0, TotalLines = 0 };

                        string[] allLines = await McpToolHelpers.ReadLogFileSafeAsync(logPath).ConfigureAwait(false);
                        int totalLines = allLines.Length;

                        int offset = Math.Max(0, request.Offset ?? 0);
                        int lineCount = Math.Clamp(request.Lines ?? 100, 1, Armada.Core.Constants.MaxLogLinesPerRequest);

                        string[] slice = allLines.Skip(offset).Take(lineCount).ToArray();
                        string log = String.Join("\n", slice);
                        return (object)new { CaptainId = captainId, Log = log, Lines = slice.Length, TotalLines = totalLines };
                    });
            }
        }

        private static ReasoningEffortEnum? ParseReasoningEffort(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<ReasoningEffortEnum>(value.Trim(), true, out ReasoningEffortEnum parsed)
                ? parsed
                : (ReasoningEffortEnum?)null;
        }

        // R17-4.1: a value sets a stage time setting, 0 (or an empty action) clears it, and an omitted one keeps it.
        private static string? ApplyStageTime(Captain captain, int? firstResponseTimeoutMs, int? stageBudgetMinutes, string? overrunAction)
        {
            try
            {
                if (firstResponseTimeoutMs.HasValue) captain.FirstResponseTimeoutMs = firstResponseTimeoutMs.Value == 0 ? null : firstResponseTimeoutMs.Value;
            }
            catch (ArgumentOutOfRangeException)
            {
                return "firstResponseTimeoutMs must be 0 (clear) or between 1000 and 1800000";
            }
            try
            {
                if (stageBudgetMinutes.HasValue) captain.StageBudgetMinutes = stageBudgetMinutes.Value == 0 ? null : stageBudgetMinutes.Value;
            }
            catch (ArgumentOutOfRangeException)
            {
                return "stageBudgetMinutes must be 0 (clear) or between 1 and 1440";
            }
            if (overrunAction != null)
            {
                if (String.IsNullOrWhiteSpace(overrunAction))
                {
                    captain.OverrunAction = null;
                }
                else if (Enum.TryParse<StageOverrunActionEnum>(overrunAction.Trim(), true, out StageOverrunActionEnum parsed) && Enum.IsDefined(typeof(StageOverrunActionEnum), parsed))
                {
                    captain.OverrunAction = parsed;
                }
                else
                {
                    return "overrunAction must be one of " + McpToolHelpers.EnumNames<StageOverrunActionEnum>() + ", or empty to clear";
                }
            }
            return null;
        }

        private static CaptainTierEnum? ParseTier(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            return Enum.TryParse<CaptainTierEnum>(value.Trim(), true, out CaptainTierEnum parsed)
                ? parsed
                : (CaptainTierEnum?)null;
        }

        private static void ApplyMuxOptions(Captain captain, CaptainCreateArgs request)
        {
            if (captain.Runtime != AgentRuntimeEnum.Mux)
            {
                captain.RuntimeOptionsJson = null;
                return;
            }

            MuxCaptainOptions options = new MuxCaptainOptions
            {
                ConfigDirectory = request.MuxConfigDirectory,
                Endpoint = request.MuxEndpoint,
                BaseUrl = request.MuxBaseUrl,
                AdapterType = request.MuxAdapterType,
                Temperature = request.MuxTemperature,
                MaxTokens = request.MuxMaxTokens,
                SystemPromptPath = request.MuxSystemPromptPath,
                ApprovalPolicy = request.MuxApprovalPolicy
            };

            captain.RuntimeOptionsJson = CaptainRuntimeOptions.Serialize(options);
        }

        private static void ApplyMuxOptions(Captain captain, CaptainUpdateArgs request, Captain? existingCaptain)
        {
            if (captain.Runtime != AgentRuntimeEnum.Mux)
            {
                captain.RuntimeOptionsJson = null;
                return;
            }

            MuxCaptainOptions options = GetExistingMuxOptions(existingCaptain);

            if (request.MuxConfigDirectory != null) options.ConfigDirectory = request.MuxConfigDirectory;
            if (request.MuxEndpoint != null) options.Endpoint = request.MuxEndpoint;
            if (request.MuxBaseUrl != null) options.BaseUrl = request.MuxBaseUrl;
            if (request.MuxAdapterType != null) options.AdapterType = request.MuxAdapterType;
            if (request.MuxTemperature.HasValue) options.Temperature = request.MuxTemperature;
            if (request.MuxMaxTokens.HasValue) options.MaxTokens = request.MuxMaxTokens;
            if (request.MuxSystemPromptPath != null) options.SystemPromptPath = request.MuxSystemPromptPath;
            if (request.MuxApprovalPolicy != null) options.ApprovalPolicy = request.MuxApprovalPolicy;

            captain.RuntimeOptionsJson = CaptainRuntimeOptions.Serialize(options);
        }

        private static MuxCaptainOptions GetExistingMuxOptions(Captain? captain)
        {
            if (captain == null || captain.Runtime != AgentRuntimeEnum.Mux || String.IsNullOrWhiteSpace(captain.RuntimeOptionsJson))
            {
                return new MuxCaptainOptions();
            }

            return CaptainRuntimeOptions.GetMuxOptions(captain)
                ?? new MuxCaptainOptions();
        }
    }
}
