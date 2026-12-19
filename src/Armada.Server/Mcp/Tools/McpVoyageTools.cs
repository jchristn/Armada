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
    using Armada.Server.WebSocket;
    using SyslogLogging;

    /// <summary>
    /// Registers MCP tools for voyage operations (dispatch, status, cancel, purge).
    /// </summary>
    public static class McpVoyageTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers voyage MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for voyage data access.</param>
        /// <param name="admiral">Admiral service for voyage orchestration.</param>
        /// <param name="settings">Optional settings for log/diff cleanup during purge.</param>
        /// <param name="logging">Optional logging module for playbook validation; a default module is used when null.</param>
        /// <param name="webSocketHub">Optional WebSocket hub. When set, cancellation broadcasts the updated voyage and each cancelled mission.</param>
        /// <param name="missionService">Optional mission service; the voyage blocker explainer reads assignment blockers through it.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, IAdmiralService admiral, ArmadaSettings? settings = null, LoggingModule? logging = null, ArmadaWebSocketHub? webSocketHub = null, IMissionService? missionService = null)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (admiral == null) throw new ArgumentNullException(nameof(admiral));
            VoyageBlockerExplainer blockers = new VoyageBlockerExplainer(database, missionService);

            register(
                "dispatch",
                "Dispatch a new voyage with missions to a vessel",
                new
                {
                    type = "object",
                    properties = new
                    {
                        title = new { type = "string", description = "Voyage title" },
                        description = new { type = "string", description = "Voyage description" },
                        vesselId = new { type = "string", description = "Target vessel: its ID (vsl_ prefix), or its name when only one vessel has it" },
                        missions = new
                        {
                            type = "array",
                            description = "Missions to dispatch, at most 1000",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    title = new { type = "string" },
                                    description = new { type = "string" },
                                    requestedCaptainId = new { type = "string", description = "Optional captain (cpt_ prefix) to run this mission (the first stage in a pipeline); overrides employee captain priorities" },
                                    captainTarget = McpCaptainTargetSchema.Build("Optional captain target for this mission (first stage): a captain, any captain on a login, or any captain of a runtime, with an optional strategy and strict flag. Wins over requestedCaptainId"),
                                    tier = new { type = "string", description = "Optional minimum captain tier for this mission: Economy, Standard, or Premium" },
                                    employee = new { type = "string", description = "Optional employee (e.g. Worker, Judge, Test Engineer). When every mission names one and no pipeline is given, each runs as one stage with its employee; a single-stage pipeline takes it; a multi-stage pipeline ignores it" },
                                    workspaceKind = McpWorkspaceSchema.Kind(),
                                    workspace = McpWorkspaceSchema.Request(),
                                    mode = new { type = "string", description = "Optional mode: Implementation (default), Audit, or Research. Audit and Research are read-only report modes whose empty diff counts as success; every stage of the mission gets this mode" },
                                    key = new { type = "string", description = "Optional key naming this mission so a later mission can name it as parentKey" },
                                    parentKey = new { type = "string", description = "Optional key of an earlier mission in this dispatch: this mission becomes its child and starts once the parent finishes, on its result. Use it only when this mission needs the parent's code; unrelated missions run in parallel. An unknown or later key creates nothing" },
                                    branchStrategy = new { type = "string", description = "Optional branch relationship to the parent: New, ContinueParent (default for the first child) or ForkFromParent (default for later children)" },
                                    ownedPaths = new { type = "array", items = new { type = "string" }, description = "Optional files or directories (trailing / for a directory) this mission may change; missions that can run at the same time should not share them" },
                                    duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Optional duty of the work (default: the employee's first, else Build)" },
                                    estimate = new { type = "object", description = "Optional size of the work. With an estimate or a verifier on any mission, the dispatch first passes the plan validator and the fit check, and one that does not fit creates nothing (PlanDoesNotFit); preview_fit runs the same check", properties = new { files = new { type = "integer" }, steps = new { type = "integer" }, contextTokens = new { type = "integer" } } },
                                    verifier = new { type = "string", description = "Optional employee (ID or name) that does the verifying stages of this mission; never its builder" }
                                }
                            }
                        },
                        landingMode = new { type = "string", description = "Optional landing mode for this voyage: LocalMerge, MergeAndPush, PullRequest, MergeQueue, or None (overrides the vessel and server default)" },
                        draft = new { type = "boolean", description = "True to create the voyage empty and add its missions later with create_mission and voyageId. Without it vesselId and at least one mission are required. Default false." },
                        isEvaluation = new { type = "boolean", description = "True for evaluation work (fixture battery, model evaluation): the voyage and its missions are flagged and their stage outcomes never count as production data. Default false." },
                        pipelineId = new { type = "string", description = "Pipeline ID to use for this dispatch (overrides vessel/fleet default)" },
                        pipeline = new { type = "string", description = "Pipeline name to use (convenience alias for pipelineId -- resolves by name)" },
                        objectiveId = new { type = "string", description = "Optional objective (obj_ prefix) to link this voyage to; must exist. Parity with REST dispatch." },
                        selectedPlaybooks = new
                        {
                            type = "array",
                            description = "Ordered playbooks to apply during dispatch, at most 256",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    playbookId = new { type = "string", description = "Playbook ID (pbk_ prefix)" },
                                    deliveryMode = new { type = "string", description = "InlineFullContent, InstructionWithReference (default), or AttachIntoWorktree" }
                                },
                                required = new[] { "playbookId", "deliveryMode" }
                            }
                        },
                        approvalOptions = new { type = "object", description = "Per-run tool and review approvals; ApproveAll and timeout Approve require admin.", properties = new {
                            approveAll = new { type = "boolean" }, timeoutSeconds = new { type = "integer", minimum = 10, maximum = 3600 }, timeoutDecision = new { type = "string", @enum = new[] { "Deny", "Approve" } }
                        } },
                        captainTarget = McpCaptainTargetSchema.Build("Optional default captain target for every mission that names neither captainTarget nor requestedCaptainId, for example any Codex or lowest usage Claude Code"),
                        captainAssignments = new
                        {
                            type = "array",
                            description = "Optional per-employee captain overrides. Each entry binds a pipeline step (employee) to a preferred captain, a login, or a runtime (with an optional model and strategy), and a fallback tier.",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    employeeName = new { type = "string", description = "Employee name the override applies to (e.g. Worker, Architect, Judge)" },
                                    captainId = new { type = "string", description = "Preferred captain id (cpt_ prefix), or omit for tier-only routing" },
                                    fallbackTier = new { type = "string", description = "Fallback tier when the preferred captain is busy: Economy, Standard, or Premium" },
                                    strictCaptain = new { type = "boolean", description = "Wait for the named captain, login or runtime instead of falling back (default false)" },
                                    loginId = new { type = "string", description = "Any captain on this runtime login (rlg_ prefix); use instead of captainId" },
                                    runtime = new { type = "string", @enum = Enum.GetNames<AgentRuntimeEnum>(), description = "Any captain of this runtime; use instead of captainId and loginId" },
                                    model = new { type = "string", description = "Optional exact model narrowing runtime" },
                                    strategy = new { type = "string", @enum = Enum.GetNames<CaptainSelectionStrategyEnum>(), description = "Selection strategy for this employee; MostRemainingAllowance is Lowest usage per login, MostUsedAllowance is Drain one login first. Omit for the server setting" }
                                },
                                required = new[] { "employeeName" }
                            }
                        }
                    },
                    required = new[] { "title" }
                },
                async (args) =>
                {
                    VoyageDispatchArgs request = JsonSerializer.Deserialize<VoyageDispatchArgs>(args!.Value, _JsonOptions)!;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (request.ApprovalOptions != null && (request.ApprovalOptions.ApproveAll || request.ApprovalOptions.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve)
                        && !McpToolHelpers.HasPresentedCredential())
                        return (object)McpToolError.Forbidden("Automatic approval requires an administrator's credential; unauthenticated loopback callers cannot enable it.");
                    // One creation path for every surface (RS-4.1): validation, caller scope, pipeline, playbooks,
                    // hierarchy, landing mode, and objective linking are the same as REST.
                    Voyage voyage = await admiral.CreateVoyageAsync(caller, new VoyageCreationRequest
                    {
                        Title = request.Title,
                        Description = request.Description ?? "",
                        VesselId = request.VesselId,
                        Missions = CaptainTargetDefaults.Apply(request.Missions ?? new List<MissionDescription>(), request.CaptainTarget),
                        PipelineId = request.PipelineId,
                        PipelineName = request.Pipeline,
                        SelectedPlaybooks = request.SelectedPlaybooks ?? new List<SelectedPlaybook>(),
                        CaptainOverrides = request.CaptainAssignments ?? new List<CaptainAssignmentOverride>(),
                        LandingMode = request.LandingMode,
                        ApprovalOptions = request.ApprovalOptions,
                        IsEvaluation = request.IsEvaluation,
                        ObjectiveId = request.ObjectiveId,
                        AllowBareVoyage = request.Draft
                    }).ConfigureAwait(false);

                    return (object)voyage;
                });

            register(
                "voyage_status",
                "Get status of a specific voyage: the voyage with its mission counts (TotalMissions, MissionCountsByStatus) and LastBlackBoxEntryId (its current black box entry, read it with get_blackbox). Missions are never embedded; read them one page at a time with enumerate (entityType missions, voyageId).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        voyageId = new { type = "string", description = "Voyage ID (vyg_ prefix)" },
                        summary = new { type = "boolean", description = "Return a trimmed voyage (id, title, description, status, timestamps, approval options, evaluation flag, LastBlackBoxEntryId) with the counts (default true). Set false for the full voyage object with the counts." },
                        includeBlockers = new { type = "boolean", description = "Add Blockers (VoyageBlockerReport): why the voyage is not finished, as get_voyage_blockers (default false)." }
                    },
                    required = new[] { "voyageId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    VoyageStatusArgs request = JsonSerializer.Deserialize<VoyageStatusArgs>(args!.Value, _JsonOptions)!;
                    string voyageId = request.VoyageId;
                    Voyage? voyage = await McpCallerScope.ReadVoyageAsync(database, caller, voyageId).ConfigureAwait(false);
                    if (voyage == null) return (object)McpToolError.NotFound("Voyage not found");

                    VoyageProgress progress = await VoyageProgressReader.ReadAsync(database, voyage).ConfigureAwait(false);
                    VoyageBlockerReport? report = request.IncludeBlockers == true ? await blockers.ExplainAsync(voyage).ConfigureAwait(false) : null;
                    if (request.Summary != false)
                    {
                        if (report != null)
                        {
                            return (object)new
                            {
                                Voyage = new { voyage.Id, voyage.Title, voyage.Description, voyage.Status, voyage.CreatedUtc, voyage.LastUpdateUtc, voyage.ApprovalOptions, voyage.IsEvaluation, voyage.LastBlackBoxEntryId },
                                TotalMissions = progress.TotalMissions,
                                MissionCountsByStatus = progress.MissionCountsByStatus,
                                Blockers = report
                            };
                        }
                        return (object)new
                        {
                            Voyage = new { voyage.Id, voyage.Title, voyage.Description, voyage.Status, voyage.CreatedUtc, voyage.LastUpdateUtc, voyage.ApprovalOptions, voyage.IsEvaluation, voyage.LastBlackBoxEntryId },
                            TotalMissions = progress.TotalMissions,
                            MissionCountsByStatus = progress.MissionCountsByStatus
                        };
                    }

                    if (report != null) return (object)new { Voyage = voyage, TotalMissions = progress.TotalMissions, MissionCountsByStatus = progress.MissionCountsByStatus, Blockers = report };
                    return (object)new { Voyage = voyage, TotalMissions = progress.TotalMissions, MissionCountsByStatus = progress.MissionCountsByStatus };
                });

            register(
                "get_voyage_blockers",
                "Why a voyage is not finished (VoyageBlockerReport, R17-6.3): one blocker per unfinished stage that is not simply running, with its Reason (WaitingForCapacity, WaitingOnDependency, HeldForReview, AwaitingLanding, LandingInProgress, LandingFailed, BackingOff, OverBudget, PausedForPerson, RecoveryPending, NoEligibleCaptain, Unknown), MissionId, SinceUtc, EstimatedClearUtc when computable, Summary (one sentence) and Actions (each an existing mission endpoint: retry landing, approve the review, restart with a longer budget or a chosen captain). The stage holding the voyage longest comes first; stages that only wait on another stage come after. A finished voyage has none. Read only.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        voyageId = new { type = "string", description = "Voyage ID (vyg_ prefix)" }
                    },
                    required = new[] { "voyageId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    VoyageStatusArgs request = JsonSerializer.Deserialize<VoyageStatusArgs>(args!.Value, _JsonOptions)!;
                    Voyage? voyage = await McpCallerScope.ReadVoyageAsync(database, caller, request.VoyageId).ConfigureAwait(false);
                    if (voyage == null) return (object)McpToolError.NotFound("Voyage not found");
                    return (object)await blockers.ExplainAsync(voyage).ConfigureAwait(false);
                });

            register(
                "list_voyage_progress",
                "Page through voyages with their mission counts (the voyages the status tool counts in ActiveVoyages). With no status the view is the active voyages: InProgress first, then Open, newest first within each. A status selects one voyage status. Returns ContinuationToken, TotalRecords, and Objects (VoyageProgress).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        maxResults = McpPagingSchema.MaxResults(),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken,
                        status = new { type = "string", description = "Optional voyage status: Building, Open, InProgress, Complete, Failed, or Cancelled" },
                        order = new { type = "string", description = "CreatedDescending (default) or CreatedAscending" },
                        includeBlockers = new { type = "boolean", description = "Add each voyage's Blockers (VoyageBlockerReport); maxResults is then at most 100 (default false)." }
                    }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    VoyageProgressListArgs request = args == null
                        ? new VoyageProgressListArgs()
                        : JsonSerializer.Deserialize<VoyageProgressListArgs>(args.Value, _JsonOptions) ?? new VoyageProgressListArgs();
                    EnumerationQuery query = new EnumerationQuery { Status = request.Status };
                    request.ApplyTo(query);
                    if (!String.IsNullOrWhiteSpace(request.Order))
                    {
                        if (!Enum.TryParse<EnumerationOrderEnum>(request.Order.Trim(), true, out EnumerationOrderEnum order))
                            return (object)McpToolError.InvalidArgument("Unknown order: " + request.Order);
                        query.Order = order;
                    }

                    // A page size over the maximum is lowered, as on every list.
                    if (request.IncludeBlockers == true && query.Limit > 100) query.MaxResults = 100;
                    try
                    {
                        EnumerationResult<VoyageProgress> page = await VoyageProgressReader.EnumerateAsync(database, caller, query).ConfigureAwait(false);
                        if (request.IncludeBlockers == true)
                            foreach (VoyageProgress progress in page.Objects) progress.Blockers = await blockers.ExplainAsync(progress.Voyage).ConfigureAwait(false);
                        return (object)page;
                    }
                    catch (ArgumentException ex) when (!(ex is CollectionLimitExceededException || ex is PagingException))
                    {
                        return (object)McpToolError.FromException(ex);
                    }
                });

            register(
                "cancel_voyage",
                "Cancel an entire voyage and its Pending, Assigned, and Blocked missions. Missions that are running, in review or landing go on. Returns the voyage with the counts CancelledMissions, NotCancelledMissions and ContinuingMissions, and Continuing, which names the first 20 that go on; cancel_mission stops one.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        voyageId = new { type = "string", description = "Voyage ID (vyg_ prefix)" }
                    },
                    required = new[] { "voyageId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    VoyageIdArgs request = JsonSerializer.Deserialize<VoyageIdArgs>(args!.Value, _JsonOptions)!;
                    string voyageId = request.VoyageId;
                    Voyage? voyage = await McpCallerScope.ReadVoyageAsync(database, caller, voyageId).ConfigureAwait(false);
                    if (voyage == null) return (object)McpToolError.NotFound("Voyage not found");

                    // Cancel only pending/assigned/blocked missions (in-progress work is left running)
                    VoyageCancelResult cancel = await VoyageCancellation.CancelAsync(database, admiral, voyage, McpCallerScope.IsGlobal(caller) ? null : caller.TenantId).ConfigureAwait(false);
                    if (webSocketHub != null)
                    {
                        webSocketHub.BroadcastVoyageChange(cancel.Voyage, VoyageStatusEnum.Cancelled.ToString());
                        foreach (Mission cancelledMission in cancel.Cancelled)
                        {
                            webSocketHub.BroadcastMissionChange(cancelledMission, MissionStatusEnum.Cancelled.ToString());
                        }
                    }

                    return (object)cancel;
                });

            register(
                "purge_voyage",
                "Permanently delete a voyage and all its missions from the database. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        voyageId = new { type = "string", description = "Voyage ID (vyg_ prefix)" }
                    },
                    required = new[] { "voyageId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    VoyageIdArgs request = JsonSerializer.Deserialize<VoyageIdArgs>(args!.Value, _JsonOptions)!;
                    string voyageId = request.VoyageId;
                    Voyage? voyage = await McpCallerScope.ReadVoyageAsync(database, caller, voyageId).ConfigureAwait(false);
                    if (voyage == null) return (object)McpToolError.NotFound("Voyage not found");

                    // Block deletion of active voyages
                    if (voyage.Status == VoyageStatusEnum.Open || voyage.Status == VoyageStatusEnum.InProgress)
                        return (object)McpToolError.Conflict("Cannot delete voyage while status is " + voyage.Status + ". Cancel the voyage first.");

                    List<Mission> missions = await database.Missions.EnumerateByVoyageAsync(voyageId).ConfigureAwait(false);

                    // Block deletion if any missions are actively assigned or in progress
                    int activeMissionCount = missions.Count(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress);
                    if (activeMissionCount > 0)
                        return (object)McpToolError.Conflict("Cannot delete voyage with " + activeMissionCount + " active mission(s) in Assigned or InProgress status. Cancel or complete them first.");

                    foreach (Mission m in missions)
                    {
                        await CleanupMissionResourcesAsync(m, database, settings).ConfigureAwait(false);
                        await database.Missions.DeleteAsync(m.Id).ConfigureAwait(false);
                    }

                    await database.Voyages.DeleteAsync(voyageId).ConfigureAwait(false);
                    return (object)new { Status = "deleted", VoyageId = voyageId, MissionsDeleted = missions.Count };
                });

            register(
                "delete_voyages",
                "Permanently delete multiple voyages and their associated missions from the database by ID. Voyages that are Open/InProgress or have active missions are skipped. Returns a summary of deleted and skipped entries. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        ids = new { type = "array", items = new { type = "string" }, description = "List of voyage IDs to delete (vyg_ prefix), at most 1000" }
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
                        Voyage? voyage = await McpCallerScope.ReadVoyageAsync(database, caller, id).ConfigureAwait(false);
                        if (voyage == null)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                            continue;
                        }
                        if (voyage.Status == VoyageStatusEnum.Open || voyage.Status == VoyageStatusEnum.InProgress)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete voyage while status is " + voyage.Status + ". Cancel the voyage first."));
                            continue;
                        }
                        List<Mission> missions = await database.Missions.EnumerateByVoyageAsync(id).ConfigureAwait(false);
                        int activeMissionCount = missions.Count(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress);
                        if (activeMissionCount > 0)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Cannot delete voyage with " + activeMissionCount + " active mission(s). Cancel or complete them first."));
                            continue;
                        }
                        foreach (Mission m in missions)
                        {
                            await CleanupMissionResourcesAsync(m, database, settings).ConfigureAwait(false);
                            await database.Missions.DeleteAsync(m.Id).ConfigureAwait(false);
                        }
                        await database.Voyages.DeleteAsync(id).ConfigureAwait(false);
                        result.Deleted++;
                    }
                    result.ResolveStatus();
                    return (object)result;
                });
        }

        /// <summary>
        /// Cleans up filesystem resources associated with a mission (dock/worktree, log files, diff files).
        /// Cleanup failures are silently caught to avoid blocking the mission delete.
        /// </summary>
        /// <param name="mission">The mission being deleted.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Optional settings for log/diff paths.</param>
        private static async Task CleanupMissionResourcesAsync(Mission mission, DatabaseDriver database, ArmadaSettings? settings)
        {
            // Clean up associated dock/worktree
            if (!String.IsNullOrEmpty(mission.DockId))
            {
                try
                {
                    Dock? dock = await database.Docks.ReadAsync(mission.DockId).ConfigureAwait(false);
                    if (dock != null)
                    {
                        if (!String.IsNullOrEmpty(dock.WorktreePath) && Directory.Exists(dock.WorktreePath))
                        {
                            try { Directory.Delete(dock.WorktreePath, true); }
                            catch { }
                        }
                        await database.Docks.DeleteAsync(dock.Id).ConfigureAwait(false);
                    }
                }
                catch { }
            }

            // Clean up log and diff files
            if (settings != null)
            {
                try
                {
                    string logPath = Path.Combine(settings.LogDirectory, "missions", mission.Id + ".log");
                    if (File.Exists(logPath)) File.Delete(logPath);
                }
                catch { }
                try
                {
                    string diffPath = Path.Combine(settings.LogDirectory, "diffs", mission.Id + ".diff");
                    if (File.Exists(diffPath)) File.Delete(diffPath);
                }
                catch { }
            }
        }
    }
}
