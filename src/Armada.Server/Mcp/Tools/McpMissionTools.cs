namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;

    /// <summary>
    /// Registers MCP tools for mission operations (status, create, update, cancel, purge, restart, transition, diff, log).
    /// </summary>
    public static class McpMissionTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers mission MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for mission data access.</param>
        /// <param name="admiral">Admiral service for mission orchestration.</param>
        /// <param name="settings">Armada settings, or null if unavailable.</param>
        /// <param name="git">Git service for diff operations, or null if unavailable.</param>
        /// <param name="landingService">Optional landing service for mission landing operations.</param>
        /// <param name="missionService">Optional mission service for pipeline-aware restart_mission; without it restart answers Unavailable.</param>
        /// <param name="blackBox">Optional black box capture for transition_mission_status to Failed, LandingFailed, Cancelled or Blocked (step OperatorTransition).</param>
        /// <param name="blackBoxHooks">Optional black box lifecycle hooks, called after deletes and updates (retention cascades, expiry recompute).</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database, IAdmiralService admiral, ArmadaSettings? settings, IGitService? git, ILandingService? landingService = null, IMissionService? missionService = null, Armada.Core.BlackBox.IBlackBoxCapture? blackBox = null, Armada.Core.BlackBox.IBlackBoxLifecycleHooks? blackBoxHooks = null)
        {
            DispatchTermsService terms = new DispatchTermsService(database, settings ?? new ArmadaSettings());
            register(
                "mission_status",
                "Get status of a specific mission. LastBlackBoxEntryId names its current black box entry when it failed (read it with get_blackbox). A Pending mission carries AssignmentBlocker; includeWaits adds its scheduling waits.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" },
                        includeWaits = new { type = "boolean", description = "Include Waits, the mission's 100 most recent wait intervals, oldest first (default false)" }
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionStatusArgs request = JsonSerializer.Deserialize<MissionStatusArgs>(args!.Value, _JsonOptions)!;
                    string missionId = request.MissionId;
                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");
                    mission.DiffSnapshot = null;
                    if (request.IncludeWaits == true)
                    {
                        // The 100 most recent waits, oldest first; GET /api/v1/missions/{id}/waits pages the rest.
                        List<MissionWaitInterval> waits = await database.MissionWaitIntervals.EnumerateByMissionAsync(mission.Id, null).ConfigureAwait(false);
                        mission.Waits = waits.Skip(Math.Max(0, waits.Count - 100)).ToList();
                    }
                    if (missionService != null)
                    {
                        mission.AssignmentBlocker = await missionService.GetAssignmentBlockerAsync(mission).ConfigureAwait(false);
                        if (!caller.IsAdmin && mission.AssignmentBlocker != null)
                            foreach (AssignmentBlockerAdvice advice in mission.AssignmentBlocker.Advice) advice.Action = null;
                    }
                    return (object)mission;
                });

            register(
                "evaluate_autoland",
                "Dry-run the vessel's auto-land predicate against a mission's captured diff without landing it. Returns whether the change would auto-land and, if not, the hold reason.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" }
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionIdArgs request = JsonSerializer.Deserialize<MissionIdArgs>(args!.Value, _JsonOptions)!;
                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, request.MissionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");
                    Armada.Core.Services.AutoLandDecision? decision = await admiral.EvaluateAutoLandAsync(request.MissionId).ConfigureAwait(false);
                    if (decision == null) return (object)McpToolError.Conflict("Mission does not have an associated vessel");
                    return (object)decision;
                });

            register(
                "create_mission",
                "Create and dispatch a standalone mission to a vessel, or, with workspaceKind Scratch or None, one that needs no repository",
                new
                {
                    type = "object",
                    properties = new
                    {
                        title = new { type = "string", description = "Mission title" },
                        description = new { type = "string", description = "Mission description/instructions. When it changes files, first list the unfinished missions of the vessel, from everyone, and name the files it will change, shared docs included; dispatch takes them as ownedPaths, which the overlap check uses" },
                        vesselId = new { type = "string", description = "Target vessel: its ID (vsl_ prefix), or its name when only one vessel has it. Required for workspaceKind Dock" },
                        voyageId = new { type = "string", description = "Optional voyage ID to associate with (vyg_ prefix)" },
                        employee = new { type = "string", description = "Employee ID or name for this mission (e.g. Software Engineer, Principal Architect, Code Reviewer, QA Engineer)" },
                        duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Duty of the work (default: the employee's first). With no employee, the built-in employee of the duty does it" },
                        workspaceKind = McpWorkspaceSchema.Kind(),
                        workspace = McpWorkspaceSchema.Request(),
                        mode = new { type = "string", description = "Execution mode: Implementation (default), Audit, or Research. Audit and Research are read-only modes that produce a written report instead of a commit; their empty diff is treated as success." },
                        tier = new { type = "string", description = "Optional minimum captain tier for this mission (Economy, Standard, or Premium); only captains at or above it are assigned" },
                        requestedCaptainId = new { type = "string", description = "Optional preferred captain (cpt_ prefix); when busy, dispatch falls back by tier" },
                        captainTarget = McpCaptainTargetSchema.Build("Optional captain target: a captain, any captain on a runtime login, or any captain of a runtime, with an optional strategy (MostRemainingAllowance is Lowest usage, MostUsedAllowance is Drain one login first) and strict flag. Wins over requestedCaptainId"),
                        isEvaluation = new { type = "boolean", description = "True for evaluation work: the mission's stage outcomes never count as production data. A mission added to an evaluation voyage is flagged regardless. Default false." },
                        parentMissionId = new { type = "string", description = "Optional parent logical mission (msn_ prefix) in the same voyage, or a standalone mission on the same vessel. The new mission waits until the parent's last stage finishes; a failed or cancelled parent cancels it." },
                        branchStrategy = new { type = "string", description = "Branch relationship to the parent: New (default), ContinueParent (the first child continues the parent's branch) or ForkFromParent (fork from the parent's head)" },
                        workerEnvelope = McpVesselTools.WorkerEnvelopeSchema("Optional build eligibility envelope for this mission. It may only tighten the vessel's default envelope (fewer files or steps, a larger context minimum, more required tools); a looser or invalid one is rejected with InvalidArgument. Omit or pass {} to use the vessel default."),
                        selectedPlaybooks = new
                        {
                            type = "array",
                            description = "Ordered playbooks to apply during mission dispatch",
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
                        }
                    },
                    required = new[] { "title", "description" }
                },
                async (args) =>
                {
                    MissionCreateArgs request = JsonSerializer.Deserialize<MissionCreateArgs>(args!.Value, _JsonOptions)!;
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (!String.IsNullOrWhiteSpace(request.VesselId) && await McpCallerScope.ReadVesselAsync(database, caller, request.VesselId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Vessel not found");
                    if (!String.IsNullOrEmpty(request.VoyageId) && await McpCallerScope.ReadVoyageAsync(database, caller, request.VoyageId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Voyage not found");
                    Mission mission = new Mission();
                    mission.TenantId = String.IsNullOrEmpty(caller.TenantId) ? ArmadaConstants.DefaultTenantId : caller.TenantId;
                    mission.UserId = caller.UserId;
                    mission.Title = request.Title;
                    mission.Description = request.Description;
                    mission.VesselId = String.IsNullOrWhiteSpace(request.VesselId) ? null : request.VesselId;
                    mission.WorkspaceKind = request.WorkspaceKind;
                    mission.Workspace = request.Workspace;
                    if (request.VoyageId != null)
                        mission.VoyageId = request.VoyageId;
                    try { await new StageEmployeeResolver(database).AssignRequestedAsync(mission, request.Employee, request.Duty).ConfigureAwait(false); }
                    catch (ArgumentException ex) { return (object)McpToolError.FromException(ex); }
                    WorkspaceKindDefaults.Settle(mission);
                    if (String.IsNullOrWhiteSpace(request.VesselId) && mission.WorkspaceKind == WorkspaceKindEnum.Dock)
                        return (object)McpToolError.InvalidArgument("vesselId is required for a mission that works in a dock; set workspaceKind to Scratch or None for work without a repository.");
                    if (!String.IsNullOrWhiteSpace(request.Tier) && Enum.TryParse<CaptainTierEnum>(request.Tier.Trim(), true, out CaptainTierEnum missionTier))
                        mission.Tier = missionTier;
                    if (!String.IsNullOrWhiteSpace(request.Mode) && Enum.TryParse<MissionModeEnum>(request.Mode.Trim(), true, out MissionModeEnum missionMode))
                        mission.Mode = missionMode;
                    mission.SelectedPlaybooks = request.SelectedPlaybooks ?? new List<SelectedPlaybook>();
                    mission.IsEvaluation = request.IsEvaluation;
                    mission.RequestedCaptainId = String.IsNullOrWhiteSpace(request.RequestedCaptainId) ? null : request.RequestedCaptainId.Trim();
                    if (request.CaptainTarget != null)
                    {
                        try { request.CaptainTarget.Validate(); }
                        catch (ArgumentException ex) { return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(ex)); }
                        string? targetReferenceError = await new CaptainReferenceValidator(database).CheckTargetAsync(caller.IsAdmin ? null : caller.TenantId, request.CaptainTarget, "captainTarget").ConfigureAwait(false);
                        if (targetReferenceError != null) return (object)McpToolError.InvalidArgument(targetReferenceError);
                        mission.CaptainTarget = request.CaptainTarget;
                    }
                    if (!String.IsNullOrWhiteSpace(request.ParentMissionId))
                    {
                        if (await McpCallerScope.ReadMissionAsync(database, caller, request.ParentMissionId).ConfigureAwait(false) == null)
                            return (object)McpToolError.NotFound("Parent mission not found");
                        mission.ParentMissionId = request.ParentMissionId;
                    }
                    if (!String.IsNullOrWhiteSpace(request.BranchStrategy))
                    {
                        if (!Enum.TryParse<MissionBranchStrategyEnum>(request.BranchStrategy.Trim(), true, out MissionBranchStrategyEnum strategy) || !Enum.IsDefined(typeof(MissionBranchStrategyEnum), strategy))
                            return (object)McpToolError.InvalidArgument("branchStrategy must be New, ContinueParent or ForkFromParent.");
                        mission.BranchStrategy = strategy;
                    }
                    if (request.WorkerEnvelope != null)
                    {
                        // Same rule as REST dispatch: a mission may only tighten its vessel's Worker envelope.
                        Vessel? envelopeVessel = await McpCallerScope.ReadVesselAsync(database, caller, request.VesselId).ConfigureAwait(false);
                        try
                        {
                            mission.WorkerEnvelope = WorkerEnvelopeRules.ValidateMissionEnvelope(envelopeVessel?.WorkerEnvelope, request.WorkerEnvelope);
                        }
                        catch (ArgumentException ex)
                        {
                            return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(ex));
                        }
                    }
                    try { mission = await admiral.DispatchMissionAsync(caller, mission).ConfigureAwait(false); }
                    catch (ArgumentException ex) { return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(ex)); }
                    catch (UnauthorizedAccessException ex) { return (object)McpToolError.Forbidden(ex.Message, AuthorityDecisionTable.AuthorityRequiredCode); }
                    if (mission.Status == Armada.Core.Enums.MissionStatusEnum.Pending)
                    {
                        return (object)new
                        {
                            Mission = mission,
                            Warning = "Mission created but could not be assigned to any captain. It will be retried on the next health check cycle."
                        };
                    }
                    return (object)mission;
                });

            register(
                "update_mission",
                "Update an existing mission's title, description, priority, vessel, voyage, branch, PR URL, employee, duty, mode, or build eligibility envelope. Operational fields (status, timestamps, captain) are managed by the system.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" },
                        title = new { type = "string", description = "New mission title" },
                        description = new { type = "string", description = "New mission description/instructions" },
                        vesselId = new { type = "string", description = "New target vessel ID (vsl_ prefix)" },
                        voyageId = new { type = "string", description = "New voyage association (vyg_ prefix)" },
                        priority = new { type = "integer", description = "New priority (lower is higher priority)" },
                        branchName = new { type = "string", description = "Git branch name for this mission" },
                        prUrl = new { type = "string", description = "Pull request URL" },
                        parentMissionId = new { type = "string", description = "Parent mission ID for sub-tasks (msn_ prefix)" },
                        employee = new { type = "string", description = "Employee ID or name for this mission (e.g. Software Engineer, Principal Architect, Code Reviewer, QA Engineer). The employee and the duty can only change until the mission starts (Conflict after that)" },
                        duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Duty of the work (default: the employee's first). With no employee, the built-in employee of the duty does it" },
                        mode = new { type = "string", description = "Execution mode: Implementation, Audit, or Research (read-only report modes)" },
                        workerEnvelope = McpVesselTools.WorkerEnvelopeSchema("Build eligibility envelope for this mission. The object replaces the mission's envelope; pass {} to clear it; omit it to keep the stored value. It may only tighten the vessel default (InvalidArgument otherwise) and may only change while the mission is Pending or Assigned and not started (Conflict otherwise).")
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionUpdateArgs request = JsonSerializer.Deserialize<MissionUpdateArgs>(args!.Value, _JsonOptions)!;
                    string missionId = request.MissionId;
                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");
                    if (!String.IsNullOrEmpty(request.VesselId) && await McpCallerScope.ReadVesselAsync(database, caller, request.VesselId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Vessel not found");
                    if (!String.IsNullOrEmpty(request.VoyageId) && await McpCallerScope.ReadVoyageAsync(database, caller, request.VoyageId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Voyage not found");
                    if (!String.IsNullOrEmpty(request.ParentMissionId) && await McpCallerScope.ReadMissionAsync(database, caller, request.ParentMissionId).ConfigureAwait(false) == null)
                        return (object)McpToolError.NotFound("Parent mission not found");
                    if (DispatchTermsService.ActsAlone(caller))
                    {
                        // Where a mission belongs and what lands for it was settled when it was dispatched.
                        try { await terms.RequireOwnLineageAsync(caller, mission.LineageId, "Mission " + mission.Id).ConfigureAwait(false); }
                        catch (UnauthorizedAccessException ex) { return (object)McpToolError.Forbidden(ex.Message, AuthorityDecisionTable.AuthorityRequiredCode); }
                        if (Moves(request.VoyageId, mission.VoyageId) || Moves(request.VesselId, mission.VesselId) || Moves(request.ParentMissionId, mission.ParentMissionId)
                            || Moves(request.BranchName, mission.BranchName) || Moves(request.PrUrl, mission.PrUrl))
                            return (object)McpToolError.Forbidden("You cannot change the voyage, vessel, parent, branch or pull request of a mission. Create a new mission instead.", AuthorityDecisionTable.AuthorityRequiredCode);
                    }
                    if (request.Title != null)
                        mission.Title = request.Title;
                    if (request.Description != null)
                        mission.Description = request.Description;
                    if (request.VesselId != null)
                        mission.VesselId = request.VesselId;
                    if (request.VoyageId != null)
                        mission.VoyageId = request.VoyageId;
                    if (request.Priority.HasValue)
                        mission.Priority = request.Priority.Value;
                    if (request.BranchName != null)
                        mission.BranchName = request.BranchName;
                    if (request.PrUrl != null)
                        mission.PrUrl = request.PrUrl;
                    string? previousParent = mission.ParentMissionId;
                    if (request.ParentMissionId != null)
                        mission.ParentMissionId = request.ParentMissionId.Length == 0 ? null : request.ParentMissionId;
                    try { await new MissionHierarchyValidator(database, settings ?? new ArmadaSettings()).NormalizeAsync(mission, true, previousParent).ConfigureAwait(false); }
                    catch (ArgumentException ex) { return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(ex)); }
                    try { await new StageEmployeeResolver(database).ReassignAsync(mission, request.Employee, request.Duty).ConfigureAwait(false); }
                    catch (ArgumentException ex) { return (object)McpToolError.FromException(ex); }
                    catch (InvalidOperationException ex) { return (object)McpToolError.Conflict(ex.Message); }
                    if (!String.IsNullOrWhiteSpace(request.Mode) && Enum.TryParse<MissionModeEnum>(request.Mode.Trim(), true, out MissionModeEnum updatedMode))
                        mission.Mode = updatedMode;
                    if (request.WorkerEnvelope != null)
                    {
                        Vessel? envelopeVessel = String.IsNullOrEmpty(mission.VesselId) ? null : await McpCallerScope.ReadVesselAsync(database, caller, mission.VesselId).ConfigureAwait(false);
                        try
                        {
                            mission.WorkerEnvelope = WorkerEnvelopeRules.ValidateMissionEnvelopeUpdate(mission, envelopeVessel?.WorkerEnvelope, request.WorkerEnvelope);
                        }
                        catch (ArgumentException ex)
                        {
                            return (object)McpToolError.InvalidArgument(UserFacingExceptionMessage.For(ex));
                        }
                        catch (InvalidOperationException ex)
                        {
                            return (object)McpToolError.Conflict(ex.Message);
                        }
                    }
                    mission.LastUpdateUtc = DateTime.UtcNow;
                    mission = await database.Missions.UpdateAsync(mission).ConfigureAwait(false);
                    return (object)mission;
                });

            register(
                "cancel_mission",
                "Cancel a specific mission",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" }
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionIdArgs request = JsonSerializer.Deserialize<MissionIdArgs>(args!.Value, _JsonOptions)!;
                    string missionId = request.MissionId;
                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");

                    try
                    {
                        return (object)await admiral.CancelMissionAsync(mission).ConfigureAwait(false);
                    }
                    catch (InvalidOperationException ex)
                    {
                        return (object)McpToolError.Conflict(ex.Message);
                    }
                });

            register(
                "purge_mission",
                "Permanently delete a mission from the database. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" }
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionIdArgs request = JsonSerializer.Deserialize<MissionIdArgs>(args!.Value, _JsonOptions)!;
                    string missionId = request.MissionId;
                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");
                    // D17: a parent with unfinished descendants is not purged (REST offers cascade=true for the subtree).
                    List<Mission> unfinished = await new MissionHierarchyValidator(database, settings ?? new ArmadaSettings()).UnfinishedDescendantsAsync(mission).ConfigureAwait(false);
                    if (unfinished.Count > 0)
                        return (object)McpToolError.Conflict("Mission " + missionId + " has " + unfinished.Count + " unfinished descendant mission(s), for example '"
                            + unfinished[0].Title + "'. Finish or cancel them first.", "HierarchyHasUnfinishedDescendants");

                    // Clean up associated dock/worktree if present
                    if (!String.IsNullOrEmpty(mission.DockId))
                    {
                        try
                        {
                            Dock? dock = await database.Docks.ReadAsync(mission.DockId).ConfigureAwait(false);
                            if (dock != null)
                            {
                                if (!String.IsNullOrEmpty(dock.WorktreePath) && Directory.Exists(dock.WorktreePath))
                                {
                                    try { DirectoryRemoval.Delete(dock.WorktreePath); }
                                    catch { }
                                }
                                await database.Docks.DeleteAsync(dock.Id).ConfigureAwait(false);
                            }
                        }
                        catch { }
                    }

                    // Clean up log files if settings are available
                    if (settings != null)
                    {
                        try
                        {
                            string logPath = Path.Combine(settings.LogDirectory, "missions", missionId + ".log");
                            if (File.Exists(logPath)) File.Delete(logPath);
                        }
                        catch { }
                        try
                        {
                            string diffPath = Path.Combine(settings.LogDirectory, "diffs", missionId + ".diff");
                            if (File.Exists(diffPath)) File.Delete(diffPath);
                        }
                        catch { }
                    }

                    await database.Missions.DeleteAsync(missionId).ConfigureAwait(false);
                    if (blackBoxHooks != null) await blackBoxHooks.OnMissionDeletedAsync(missionId).ConfigureAwait(false);
                    return (object)new { Status = "deleted", MissionId = missionId };
                });

            register(
                "delete_missions",
                "Permanently delete multiple missions from the database by ID. Returns a summary of deleted and skipped entries. This cannot be undone.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        ids = new { type = "array", items = new { type = "string" }, description = "List of mission IDs to delete (msn_ prefix), at most 1000" }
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
                        Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, id).ConfigureAwait(false);
                        if (mission == null)
                        {
                            result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                            continue;
                        }
                        // Clean up associated dock/worktree if present
                        if (!String.IsNullOrEmpty(mission.DockId))
                        {
                            try
                            {
                                Dock? dock = await database.Docks.ReadAsync(mission.DockId).ConfigureAwait(false);
                                if (dock != null)
                                {
                                    if (!String.IsNullOrEmpty(dock.WorktreePath) && Directory.Exists(dock.WorktreePath))
                                    {
                                        try { DirectoryRemoval.Delete(dock.WorktreePath); }
                                        catch { }
                                    }
                                    await database.Docks.DeleteAsync(dock.Id).ConfigureAwait(false);
                                }
                            }
                            catch { }
                        }

                        // Clean up log files if settings are available
                        if (settings != null)
                        {
                            try
                            {
                                string logPath = Path.Combine(settings.LogDirectory, "missions", id + ".log");
                                if (File.Exists(logPath)) File.Delete(logPath);
                            }
                            catch { }
                            try
                            {
                                string diffPath = Path.Combine(settings.LogDirectory, "diffs", id + ".diff");
                                if (File.Exists(diffPath)) File.Delete(diffPath);
                            }
                            catch { }
                        }

                        await database.Missions.DeleteAsync(id).ConfigureAwait(false);
                        if (blackBoxHooks != null) await blackBoxHooks.OnMissionDeletedAsync(id).ConfigureAwait(false);
                        result.Deleted++;
                    }
                    result.ResolveStatus();
                    return (object)result;
                });

            register(
                "restart_mission",
                "Restart a Failed, LandingFailed, or Cancelled mission, or a stage held over its time budget, resetting it to Pending for re-dispatch, or start a Pending mission as it is. A held stage can get a longer budget (stageBudgetMinutes) or a captain (requestedCaptainId). A later pipeline stage keeps the previous stage's branch, a finished voyage is reopened, and the stages cancelled because this one failed are restored, as are descendants cancelled with ParentFailed; RestoredMissionIds lists them. The mission is then dispatched at once when a captain is available; otherwise it stays Pending for the regular dispatcher. Optionally update title and description (instructions) before restarting.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" },
                        title = new { type = "string", description = "Optional new title. Omit to keep original." },
                        description = new { type = "string", description = "Optional new description/instructions. Omit to keep original." },
                        stageBudgetMinutes = new { type = "integer", minimum = 1, maximum = 1440, description = "Optional new stage budget in minutes for a stage held over its budget; must exceed the time the stage already ran." },
                        requestedCaptainId = new { type = "string", description = "Optional captain (cpt_ prefix) to run the stage; it becomes a strict Captain target." }
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionRestartArgs request = JsonSerializer.Deserialize<MissionRestartArgs>(args!.Value, _JsonOptions)!;
                    string missionId = request.MissionId;
                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");

                    if (missionService == null) return (object)McpToolError.Unavailable("Mission restart is not available on this MCP server; use the Admiral's HTTP MCP endpoint.");
                    if (!MissionRestartRules.CanRestart(mission)) return (object)McpToolError.Conflict(MissionRestartRules.RestartableText + " (current: " + mission.Status + ").");
                    try
                    {
                        await MissionRestartRules.ApplyAsync(database, mission, request.StageBudgetMinutes, request.RequestedCaptainId).ConfigureAwait(false);
                    }
                    catch (ArgumentException ex)
                    {
                        return (object)McpToolError.InvalidArgument(ex.Message);
                    }
                    await terms.SettleRestartAsync(caller, mission, request.RequestedCaptainId).ConfigureAwait(false);
                    try
                    {
                        mission = await missionService.RestartAsync(mission, request.Title, request.Description).ConfigureAwait(false);
                    }
                    catch (InvalidOperationException ex)
                    {
                        return (object)McpToolError.Conflict(ex.Message);
                    }

                    await database.Events.CreateAsync(new ArmadaEvent("mission.restarted", "Mission " + missionId + " restarted")
                    {
                        TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = missionId, MissionId = missionId, VesselId = mission.VesselId, VoyageId = mission.VoyageId
                    }).ConfigureAwait(false);

                    return (object)mission;
                });

            register(
                "retry_landing",
                "Land the finished work of a mission that did not land: a landing that failed, or one that is held (LandingHeld) because the employee that asked for the work may not land it. The call allows a held landing. Rebases the mission branch onto the current target and lands it.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix) to retry landing for" }
                    },
                    required = new[] { "missionId" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (landingService == null) return (object)McpToolError.Unavailable("Landing service not configured");
                    MissionRetryLandingArgs request = JsonSerializer.Deserialize<MissionRetryLandingArgs>(args!.Value, _JsonOptions)!;
                    Mission? landing = await McpCallerScope.ReadMissionAsync(database, caller, request.MissionId).ConfigureAwait(false);
                    if (landing == null) return (object)McpToolError.NotFound("Mission not found");
                    string? waits = await new HeldLandingTree(database).FindRefusalAsync(landing).ConfigureAwait(false);
                    if (waits != null) return (object)McpToolError.Conflict(waits);
                    if (landingService.IsLanding(landing.Id)) return (object)McpToolError.Conflict(LandingService.InProgressText);
                    // Whoever may call this may land the work, so the call also allows a landing that is held.
                    if (landing.Status == MissionStatusEnum.WorkProduced || landing.Status == MissionStatusEnum.LandingFailed) await HeldLandings.ReleaseAsync(database, caller, landing).ConfigureAwait(false);
                    bool success = await landingService.RetryLandingAsync(request.MissionId).ConfigureAwait(false);
                    Mission? mission = await database.Missions.ReadAsync(request.MissionId).ConfigureAwait(false);
                    return (object)new { Success = success, Reason = success ? null : (String.IsNullOrWhiteSpace(mission?.FailureReason) ? "Landing retry did not complete; mission status: " + mission?.Status : mission.FailureReason), Mission = mission };
                });

            register(
                "transition_mission_status",
                "Transition a mission to a new status with validation (the same rules as PUT /api/v1/missions/{id}/status). Valid transitions: " + McpToolHelpers.DescribeMissionTransitions() + ". Complete, Failed, and Cancelled are terminal. Manual Complete verifies the commit on origin/targetBranch, releases the dock, or returns Conflict. Asynchronous landing returns status=in_progress with the actual missionStatus.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        missionId = new { type = "string", description = "Mission ID (msn_ prefix)" },
                        status = new { type = "string", description = "Target status: " + McpToolHelpers.EnumNames<MissionStatusEnum>() },
                        targetBranch = new { type = "string", description = "For Complete with landing mode None: published integration branch on origin (default: vessel default branch). Armada mission branches are refused." }
                    },
                    required = new[] { "missionId", "status" }
                },
                async (args) =>
                {
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    MissionTransitionArgs request = JsonSerializer.Deserialize<MissionTransitionArgs>(args!.Value, _JsonOptions)!;
                    string missionId = request.MissionId;
                    string statusStr = request.Status;

                    Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                    if (mission == null) return (object)McpToolError.NotFound("Mission not found");

                    if (!Enum.TryParse<MissionStatusEnum>(statusStr, true, out MissionStatusEnum newStatus))
                        return (object)McpToolError.InvalidArgument("Invalid status: " + statusStr);

                    if (!McpToolHelpers.IsValidTransition(mission.Status, newStatus))
                        return (object)McpToolError.Conflict("Invalid transition from " + mission.Status + " to " + newStatus);

                    // A review gate is passed through approve_mission_review / deny_mission_review, which hand the
                    // branch, diff, and output to the next stage. Writing the status directly would skip that.
                    if (mission.Status == MissionStatusEnum.Review && newStatus != MissionStatusEnum.Cancelled)
                        return (object)McpToolError.Conflict("Mission " + missionId + " is waiting at a review gate; use approve_mission_review or deny_mission_review.");

                    string? handoffRefusal = ManualMissionHandoff.Refusal(mission, newStatus);
                    if (handoffRefusal != null) return (object)McpToolError.Conflict(handoffRefusal);
                    if ((newStatus == MissionStatusEnum.WorkProduced || newStatus == MissionStatusEnum.Complete)
                        && !MissionModeContract.IsReadOnly(mission.Mode))
                    {
                        try
                        {
                            Mission result = await ManualMissionHandoff.LandAsync(database, admiral, mission, newStatus, git, settings, targetBranch: request.TargetBranch).ConfigureAwait(false);
                            if (newStatus == MissionStatusEnum.Complete && result.Status != newStatus)
                                return (object)new Armada.Server.Responses.MissionLandingResult { Status = "in_progress", MissionId = result.Id, MissionStatus = result.Status };
                            return (object)result;
                        }
                        catch (InvalidOperationException ex) { return (object)McpToolError.Conflict(ex.Message); }
                    }

                    MissionStatusEnum statusBefore = mission.Status;

                    if (newStatus == MissionStatusEnum.Complete || newStatus == MissionStatusEnum.Failed || newStatus == MissionStatusEnum.Cancelled)
                        mission.CompletedUtc = DateTime.UtcNow;

                    MissionTransitionRequest manual = new MissionTransitionRequest { To = newStatus, Operator = true, Message = "Mission " + missionId + " transitioned to " + newStatus };
                    manual.AllowedFrom.Add(statusBefore);
                    if (!await admiral.Transitions.TryTransitionAsync(mission, manual).ConfigureAwait(false))
                        return (object)McpToolError.Conflict("Mission " + missionId + " changed to " + mission.Status + " before the transition was recorded");
                    await BlackBoxOperatorCapture.RecordTransitionAsync(blackBox, mission, statusBefore, "MCP").ConfigureAwait(false);

                    return (object)mission;
                });

            // Diff and log tools require settings and git service
            if (settings != null)
            {
                register(
                    "get_mission_diff",
                    "Get the git diff of changes made by a captain for a mission. Returns saved diff if available, otherwise live worktree diff.",
                    new
                    {
                        type = "object",
                        properties = new
                        {
                            missionId = new { type = "string", description = "Mission ID (msn_ prefix)" }
                        },
                        required = new[] { "missionId" }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        MissionIdArgs request = JsonSerializer.Deserialize<MissionIdArgs>(args!.Value, _JsonOptions)!;
                        string missionId = request.MissionId;
                        Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                        if (mission == null) return (object)McpToolError.NotFound("Mission not found");

                        // Check for a saved diff file first
                        string savedDiffPath = Path.Combine(settings.LogDirectory, "diffs", missionId + ".diff");
                        if (File.Exists(savedDiffPath))
                        {
                            string savedDiff = await McpToolHelpers.ReadTextFileSafeAsync(savedDiffPath).ConfigureAwait(false);
                            return (object)new { MissionId = missionId, Branch = mission.BranchName ?? "", Diff = savedDiff };
                        }

                        // Check for database-persisted diff snapshot
                        if (!String.IsNullOrEmpty(mission.DiffSnapshot))
                        {
                            return (object)new { MissionId = missionId, Branch = mission.BranchName ?? "", Diff = mission.DiffSnapshot };
                        }

                        // Fall back to live worktree diff
                        if (git == null)
                            return (object)McpToolError.Unavailable("No saved diff available and git service not configured");

                        Dock? dock = await MissionDockResolver.ReadAsync(database, mission, caller: caller).ConfigureAwait(false);

                        if (dock == null || String.IsNullOrEmpty(dock.WorktreePath))
                            return (object)McpToolError.Unavailable("No diff available: no mission worktree or saved diff exists");

                        DockHost? host = null;
                        bool remote = DockHostResolver.IsHarborDock(dock);
                        try
                        {
                            if (remote)
                            {
                                DockHostResolver? hosts = (missionService as MissionService)?.DockHosts;
                                if (hosts == null) throw new InvalidOperationException("Harbor delegation is not available.");
                                host = hosts.ForDock(dock);
                            }
                            bool exists = host != null
                                ? await host.Files.DirectoryExistsAsync(dock.WorktreePath).ConfigureAwait(false)
                                : Directory.Exists(dock.WorktreePath);
                            if (!exists)
                                return (object)McpToolError.Unavailable("No diff available: the worktree is not accessible on its owning host and no saved diff exists");
                        }
                        catch (Exception ex) when (remote && (ex is InvalidOperationException || ex is TimeoutException || ex is IOException))
                        {
                            return (object)McpToolError.Unavailable("The mission worktree is on Harbor " + dock.HarborId + ". Connect that Harbor, ensure it supports mission docks, and try again; its diff is currently unavailable.");
                        }

                        string baseBranch = "main";
                        if (!String.IsNullOrEmpty(mission.VesselId))
                        {
                            Vessel? vessel = await database.Vessels.ReadAsync(mission.VesselId).ConfigureAwait(false);
                            if (vessel != null) baseBranch = vessel.DefaultBranch;
                        }

                        try
                        {
                            // The worktree holds what the run wrote, values handed to it included: hide them as the saved diff does.
                            string diff = DeliveredSecrets.Redact(await (host?.Git ?? git).DiffAsync(dock.WorktreePath, baseBranch).ConfigureAwait(false) ?? "", RedactionStreamEnum.Handoff);
                            return (object)new { MissionId = missionId, Branch = dock.BranchName ?? "", Diff = diff };
                        }
                        catch (Exception ex) when (remote && (ex is InvalidOperationException || ex is TimeoutException || ex is IOException))
                        {
                            return (object)McpToolError.Unavailable("The mission diff could not be read on Harbor " + dock.HarborId + ". Check its connection and mission log, then try again.");
                        }
                    });

                register(
                    "get_mission_log",
                    "Get the session log for a mission.",
                    new
                    {
                        type = "object",
                        properties = new
                        {
                            missionId = new { type = "string", description = "Mission ID (msn_ prefix)" },
                            lines = new { type = "integer", description = "Number of lines to return (default 100)" },
                            offset = new { type = "integer", description = "Line offset to start from (default 0)" },
                            formatted = new { type = "boolean", description = "Apply the readable runtime-log formatter (tool names, secret redaction, noise removal) instead of raw lines (default false)" }
                        },
                        required = new[] { "missionId" }
                    },
                    async (args) =>
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        MissionLogArgs request = JsonSerializer.Deserialize<MissionLogArgs>(args!.Value, _JsonOptions)!;
                        string missionId = request.MissionId;
                        Mission? mission = await McpCallerScope.ReadMissionAsync(database, caller, missionId).ConfigureAwait(false);
                        if (mission == null) return (object)McpToolError.NotFound("Mission not found");

                        string logPath = Path.Combine(settings.LogDirectory, "missions", missionId + ".log");
                        if (!File.Exists(logPath))
                            return (object)new { MissionId = missionId, Log = "", Lines = 0, TotalLines = 0 };

                        string[] allLines = await McpToolHelpers.ReadLogFileSafeAsync(logPath).ConfigureAwait(false);
                        int totalLines = allLines.Length;

                        int offset = Math.Max(0, request.Offset ?? 0);
                        int lineCount = Math.Clamp(request.Lines ?? 100, 1, Armada.Core.Constants.MaxLogLinesPerRequest);

                        string[] slice = allLines.Skip(offset).Take(lineCount).ToArray();

                        if (request.Formatted == true)
                        {
                            // Resolve the mission's captain runtime so per-runtime tool-name resolution applies;
                            // default to Claude Code when the captain is unknown.
                            Armada.Core.Enums.AgentRuntimeEnum runtime = Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode;
                            if (!String.IsNullOrEmpty(mission.CaptainId))
                            {
                                Captain? logCaptain = await database.Captains.ReadAsync(mission.CaptainId).ConfigureAwait(false);
                                if (logCaptain != null) runtime = logCaptain.Runtime;
                            }

                            List<string> formattedLines = new List<string>();
                            foreach (string raw in slice)
                            {
                                Armada.Core.Services.FormattedLogLine formatted = Armada.Core.Services.RuntimeLogFormatter.Format(raw, runtime);
                                if (formatted.Dropped) continue;
                                formattedLines.Add(formatted.Text);
                            }
                            string formattedLog = String.Join("\n", formattedLines);
                            return (object)new { MissionId = missionId, Log = UntrustedContent.Wrap(UntrustedSourceEnum.CaptainLog, formattedLog), Lines = formattedLines.Count, TotalLines = totalLines, Formatted = true };
                        }

                        string log = String.Join("\n", slice);
                        return (object)new { MissionId = missionId, Log = UntrustedContent.Wrap(UntrustedSourceEnum.CaptainLog, log), Lines = slice.Length, TotalLines = totalLines };
                    });
            }
        }

        private static bool Moves(string? requested, string? current)
        {
            return requested != null && !String.Equals(requested, current ?? String.Empty, StringComparison.Ordinal);
        }
    }
}
