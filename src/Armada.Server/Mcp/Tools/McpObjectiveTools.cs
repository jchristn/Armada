namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Server;

    /// <summary>
    /// Registers MCP tools for objective inspection and creation.
    /// </summary>
    public static class McpObjectiveTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Registers objective MCP tools.
        /// </summary>
        public static void Register(
            RegisterToolDelegate register,
            DatabaseDriver database,
            ObjectiveService objectiveService)
        {
            register(
                "list_objectives",
                "Enumerate backlog objectives with optional vessel, fleet, status, backlog-state, priority, and free-text filters.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        owner = new { type = "string", description = "Optional owner filter" },
                        category = new { type = "string", description = "Optional category filter" },
                        parentObjectiveId = new { type = "string", description = "Optional parent objective filter" },
                        vesselId = new { type = "string", description = "Optional vessel filter: its ID, or its name when only one vessel has it" },
                        fleetId = new { type = "string", description = "Optional fleet filter" },
                        status = new { type = "string", description = "Optional lifecycle status filter: " + McpToolHelpers.EnumNames<ObjectiveStatusEnum>() },
                        backlogState = new { type = "string", description = "Optional backlog-state filter: " + McpToolHelpers.EnumNames<ObjectiveBacklogStateEnum>() },
                        kind = new { type = "string", description = "Optional kind filter: " + McpToolHelpers.EnumNames<ObjectiveKindEnum>() },
                        priority = new { type = "string", description = "Optional priority filter: " + McpToolHelpers.EnumNames<ObjectivePriorityEnum>() },
                        effort = new { type = "string", description = "Optional effort filter: " + McpToolHelpers.EnumNames<ObjectiveEffortEnum>() },
                        targetVersion = new { type = "string", description = "Optional target-version filter" },
                        search = new { type = "string", description = "Optional free-text search" },
                        maxResults = McpPagingSchema.MaxResults(50),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async (args) =>
                {
                    ObjectiveQuery query = JsonSerializer.Deserialize<ObjectiveQuery>(args!.Value, _JsonOptions) ?? new ObjectiveQuery();
                    AuthContext auth = McpToolHelpers.ResolveCallerContext();
                    return (object)await objectiveService.EnumerateAsync(auth, query).ConfigureAwait(false);
                });

            register(
                "get_objective",
                "Inspect one objective including linked repositories, conversations, voyages, releases, deployments, incidents, and acceptance criteria.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        objectiveId = new { type = "string", description = "Objective ID (obj_ prefix)" }
                    },
                    required = new[] { "objectiveId" }
                },
                async (args) =>
                {
                    ObjectiveIdArgs request = JsonSerializer.Deserialize<ObjectiveIdArgs>(args!.Value, _JsonOptions)
                        ?? throw new InvalidOperationException("Could not deserialize ObjectiveIdArgs.");
                    AuthContext auth = McpToolHelpers.ResolveCallerContext();
                    Objective? objective = await objectiveService.ReadAsync(auth, request.ObjectiveId).ConfigureAwait(false);
                    if (objective == null) return (object)McpToolError.NotFound("Objective not found");
                    return (object)objective;
                });

            register(
                "create_objective",
                "Create an internal-first objective or intake-style record that can link vessels, conversations, voyages, checks, releases, deployments, and incidents.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        title = new { type = "string", description = "Objective title" },
                        description = new { type = "string", description = "Optional long-form description" },
                        status = new { type = "string", description = "Optional objective status: " + McpToolHelpers.EnumNames<ObjectiveStatusEnum>() },
                        kind = new { type = "string", description = "Optional backlog kind: " + McpToolHelpers.EnumNames<ObjectiveKindEnum>() },
                        category = new { type = "string", description = "Optional category such as Frontend, Backend, DevEx, or Ops" },
                        priority = new { type = "string", description = "Optional priority: " + McpToolHelpers.EnumNames<ObjectivePriorityEnum>() },
                        rank = new { type = "integer", description = "Optional deterministic backlog rank" },
                        backlogState = new { type = "string", description = "Optional backlog state: " + McpToolHelpers.EnumNames<ObjectiveBacklogStateEnum>() },
                        effort = new { type = "string", description = "Optional effort: " + McpToolHelpers.EnumNames<ObjectiveEffortEnum>() },
                        owner = new { type = "string", description = "Optional owner display label" },
                        targetVersion = new { type = "string", description = "Optional target release version" },
                        dueUtc = new { type = "string", description = "Optional due timestamp in UTC" },
                        parentObjectiveId = new { type = "string", description = "Optional parent objective identifier" },
                        blockedByObjectiveIds = new { type = "array", items = new { type = "string" }, description = "Blocking objective identifiers" },
                        refinementSummary = new { type = "string", description = "Optional captain-generated refinement summary" },
                        suggestedPipelineId = new { type = "string", description = "Optional suggested pipeline identifier" },
                        tags = new { type = "array", items = new { type = "string" }, description = "Optional tags" },
                        acceptanceCriteria = new { type = "array", items = new { type = "string" }, description = "Acceptance criteria" },
                        nonGoals = new { type = "array", items = new { type = "string" }, description = "Explicit non-goals" },
                        rolloutConstraints = new { type = "array", items = new { type = "string" }, description = "Rollout constraints" },
                        evidenceLinks = new { type = "array", items = new { type = "string" }, description = "Evidence or source links" },
                        fleetIds = new { type = "array", items = new { type = "string" }, description = "Linked fleet IDs" },
                        vesselIds = new { type = "array", items = new { type = "string" }, description = "Linked vessel IDs" },
                        conversationIds = new { type = "array", items = new { type = "string" }, description = "Linked conversation IDs" },
                        voyageIds = new { type = "array", items = new { type = "string" }, description = "Linked voyage IDs" },
                        missionIds = new { type = "array", items = new { type = "string" }, description = "Linked mission IDs" },
                        checkRunIds = new { type = "array", items = new { type = "string" }, description = "Linked check-run IDs" },
                        releaseIds = new { type = "array", items = new { type = "string" }, description = "Linked release IDs" },
                        deploymentIds = new { type = "array", items = new { type = "string" }, description = "Linked deployment IDs" },
                        incidentIds = new { type = "array", items = new { type = "string" }, description = "Linked incident IDs" }
                    },
                    required = new[] { "title" }
                },
                async (args) =>
                {
                    ObjectiveUpsertRequest request = JsonSerializer.Deserialize<ObjectiveUpsertRequest>(args!.Value, _JsonOptions)
                        ?? throw new InvalidOperationException("Could not deserialize ObjectiveUpsertRequest.");
                    AuthContext auth = McpToolHelpers.ResolveCallerContext();
                    return (object)await objectiveService.CreateAsync(auth, request).ConfigureAwait(false);
                });

            register(
                "update_objective",
                "Update one objective/backlog entry, including prioritization, category, linked entities, and refinement metadata.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        objectiveId = new { type = "string", description = "Objective ID (obj_ prefix)" },
                        title = new { type = "string", description = "Optional title override" },
                        description = new { type = "string", description = "Optional long-form description" },
                        status = new { type = "string", description = "Optional lifecycle status: " + McpToolHelpers.EnumNames<ObjectiveStatusEnum>() },
                        kind = new { type = "string", description = "Optional backlog kind: " + McpToolHelpers.EnumNames<ObjectiveKindEnum>() },
                        category = new { type = "string", description = "Optional category" },
                        priority = new { type = "string", description = "Optional priority: " + McpToolHelpers.EnumNames<ObjectivePriorityEnum>() },
                        rank = new { type = "integer", description = "Optional deterministic backlog rank" },
                        backlogState = new { type = "string", description = "Optional backlog state: " + McpToolHelpers.EnumNames<ObjectiveBacklogStateEnum>() },
                        effort = new { type = "string", description = "Optional effort: " + McpToolHelpers.EnumNames<ObjectiveEffortEnum>() },
                        owner = new { type = "string", description = "Optional owner display label" },
                        targetVersion = new { type = "string", description = "Optional target release version" },
                        dueUtc = new { type = "string", description = "Optional due timestamp in UTC" },
                        parentObjectiveId = new { type = "string", description = "Optional parent objective identifier" },
                        blockedByObjectiveIds = new { type = "array", items = new { type = "string" }, description = "Blocking objective identifiers" },
                        refinementSummary = new { type = "string", description = "Optional captain-generated refinement summary" },
                        suggestedPipelineId = new { type = "string", description = "Optional suggested pipeline identifier" },
                        tags = new { type = "array", items = new { type = "string" }, description = "Optional tags" },
                        acceptanceCriteria = new { type = "array", items = new { type = "string" }, description = "Acceptance criteria" },
                        nonGoals = new { type = "array", items = new { type = "string" }, description = "Explicit non-goals" },
                        rolloutConstraints = new { type = "array", items = new { type = "string" }, description = "Rollout constraints" },
                        evidenceLinks = new { type = "array", items = new { type = "string" }, description = "Evidence or source links" },
                        fleetIds = new { type = "array", items = new { type = "string" }, description = "Linked fleet IDs" },
                        vesselIds = new { type = "array", items = new { type = "string" }, description = "Linked vessel IDs" },
                        conversationIds = new { type = "array", items = new { type = "string" }, description = "Linked conversation IDs" },
                        voyageIds = new { type = "array", items = new { type = "string" }, description = "Linked voyage IDs" },
                        missionIds = new { type = "array", items = new { type = "string" }, description = "Linked mission IDs" },
                        checkRunIds = new { type = "array", items = new { type = "string" }, description = "Linked check-run IDs" },
                        releaseIds = new { type = "array", items = new { type = "string" }, description = "Linked release IDs" },
                        deploymentIds = new { type = "array", items = new { type = "string" }, description = "Linked deployment IDs" },
                        incidentIds = new { type = "array", items = new { type = "string" }, description = "Linked incident IDs" }
                    },
                    required = new[] { "objectiveId" }
                },
                async (args) =>
                {
                    UpdateObjectiveArgs request = JsonSerializer.Deserialize<UpdateObjectiveArgs>(args!.Value, _JsonOptions)
                        ?? throw new InvalidOperationException("Could not deserialize UpdateObjectiveArgs.");
                    AuthContext auth = McpToolHelpers.ResolveCallerContext();
                    return (object)await objectiveService.UpdateAsync(auth, request.ObjectiveId, request.ToUpsertRequest()).ConfigureAwait(false);
                });

            register(
                "reorder_objectives",
                "Apply one or more explicit backlog rank updates using objective-compatible tool naming.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        items = new
                        {
                            type = "array",
                            description = "Ordered list of explicit objective rank updates",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    objectiveId = new { type = "string", description = "Objective ID (obj_ prefix)" },
                                    rank = new { type = "integer", description = "New deterministic rank" }
                                },
                                required = new[] { "objectiveId", "rank" }
                            }
                        }
                    },
                    required = new[] { "items" }
                },
                async (args) =>
                {
                    ObjectiveReorderRequest request = JsonSerializer.Deserialize<ObjectiveReorderRequest>(args!.Value, _JsonOptions)
                        ?? throw new InvalidOperationException("Could not deserialize ObjectiveReorderRequest.");
                    AuthContext auth = McpToolHelpers.ResolveCallerContext();
                    return (object)await objectiveService.ReorderAsync(auth, request).ConfigureAwait(false);
                });

            register(
                "delete_objective",
                "Delete one objective/backlog entry and its snapshot history.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        objectiveId = new { type = "string", description = "Objective ID (obj_ prefix)" }
                    },
                    required = new[] { "objectiveId" }
                },
                async (args) =>
                {
                    ObjectiveIdArgs request = JsonSerializer.Deserialize<ObjectiveIdArgs>(args!.Value, _JsonOptions)
                        ?? throw new InvalidOperationException("Could not deserialize ObjectiveIdArgs.");
                    AuthContext auth = McpToolHelpers.ResolveCallerContext();
                    await objectiveService.DeleteAsync(auth, request.ObjectiveId).ConfigureAwait(false);
                    return (object)new { Success = true, ObjectiveId = request.ObjectiveId };
                });
        }

        private sealed class UpdateObjectiveArgs : ObjectiveUpsertRequest
        {
            public string ObjectiveId { get; set; } = String.Empty;

            public ObjectiveUpsertRequest ToUpsertRequest()
            {
                return new ObjectiveUpsertRequest
                {
                    // An agent that edits an imported item sends back the marks it read.
                    Title = UntrustedContent.Unwrap(Title),
                    Description = UntrustedContent.Unwrap(Description),
                    Status = Status,
                    Kind = Kind,
                    Category = Category,
                    Priority = Priority,
                    Rank = Rank,
                    BacklogState = BacklogState,
                    Effort = Effort,
                    Owner = Owner,
                    TargetVersion = TargetVersion,
                    DueUtc = DueUtc,
                    ParentObjectiveId = ParentObjectiveId,
                    BlockedByObjectiveIds = BlockedByObjectiveIds,
                    RefinementSummary = RefinementSummary,
                    SuggestedPipelineId = SuggestedPipelineId,
                    SuggestedPlaybooks = SuggestedPlaybooks,
                    Tags = Tags,
                    AcceptanceCriteria = AcceptanceCriteria,
                    NonGoals = NonGoals,
                    RolloutConstraints = RolloutConstraints,
                    EvidenceLinks = EvidenceLinks,
                    FleetIds = FleetIds,
                    VesselIds = VesselIds,
                    ConversationIds = ConversationIds,
                    VoyageIds = VoyageIds,
                    MissionIds = MissionIds,
                    CheckRunIds = CheckRunIds,
                    ReleaseIds = ReleaseIds,
                    DeploymentIds = DeploymentIds,
                    IncidentIds = IncidentIds
                };
            }
        }
    }
}
