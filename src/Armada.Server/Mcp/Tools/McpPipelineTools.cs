namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Registers MCP tools for pipeline CRUD operations.
    /// </summary>
    public static class McpPipelineTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers pipeline MCP tools with the server.
        /// </summary>
        /// <param name="register">Delegate to register each tool.</param>
        /// <param name="database">Database driver for pipeline data access.</param>
        public static void Register(RegisterToolDelegate register, DatabaseDriver database)
        {
            register(
                "create_pipeline",
                "Create a new pipeline with an ordered sequence of employee stages",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Pipeline name (e.g. 'WorkerOnly', 'FullPipeline', 'Reviewed')" },
                        description = new { type = "string", description = "Human-readable description of the pipeline workflow" },
                        judgeStrength = new { type = "string", @enum = Enum.GetNames<JudgeStrengthPolicyEnum>(), description = "Judge strength rule: a Judge must be at least the highest tier among the stages it reviews. Wait (default for new pipelines) holds the Judge with a judge_strength blocker until such a captain is free; ProceedAndFlag runs the best available Judge and records a judge strength exception; Off disables the rule" },
                        maxArchitectSlices = new { type = new[] { "integer", "null" }, description = "Most slices this pipeline's plan may have: 0 is unlimited (the 1.6.0 behavior), 1 to 50 caps it; null or omitted on create uses the size probe's recommendation (server defaults 1, 2 and 4 for Small, Medium and Large); on update an explicit null clears it and an omitted value keeps it" },
                        maxParallelSlices = new { type = new[] { "integer", "null" }, description = "Most slices of this pipeline's plan that run at once: 0 is no slice limit, 1 to 20 limits it; null or omitted on create uses the server's MaxParallelSlices (default 2). Slices run together only when disjoint." },
                        scope = new { type = "string", @enum = Enum.GetNames<ScopeEnum>(), description = "Ownership: UserSpecific (only you) or TenantWide (default for administrators); a regular user can create only UserSpecific pipelines" },
                        stages = new
                        {
                            type = "array",
                            description = "Ordered list of pipeline stages",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    employeeName = new { type = "string", description = "Employee name for this stage" },
                                    isOptional = new { type = "boolean", description = "Whether this stage is optional (default false)" },
                                    description = new { type = "string", description = "Description of what this stage does" },
                                    requiresReview = new { type = "boolean", description = "Whether the stage's mission waits for human review (approve or deny) before the pipeline advances (default false)" },
                                    reviewDenyAction = new { type = "string", description = "What a review denial does: " + McpToolHelpers.EnumNames<ReviewDenyActionEnum>() + " (default RetryStage)" },
                                    firstResponseTimeoutMs = new { type = "integer", description = "First-response timeout for this stage in milliseconds, 1000 to 1800000; omit to inherit from the employee, captain, endpoint or server" },
                                    stageBudgetMinutes = new { type = "integer", description = "Run-time budget for this stage in minutes, 1 to 1440, counted across relaunches and not while waiting; omit to inherit" },
                                    overrunAction = new { type = "string", description = "What happens when the stage overruns: " + McpToolHelpers.EnumNames<StageOverrunActionEnum>() + "; omit to inherit (server default RerouteThenTierUp)" },
                                    captainTarget = McpCaptainTargetSchema.Build("Optional captain target for this stage, for example kind Runtime, runtime Codex, strategy MostRemainingAllowance for lowest usage Codex. A mission target or voyage assignment wins over it")
                                },
                                required = new[] { "employeeName" }
                            }
                        }
                    },
                    required = new[] { "name", "stages" }
                },
                async (args) =>
                {
                    PipelineArgs request = JsonSerializer.Deserialize<PipelineArgs>(args!.Value, _JsonOptions)!;
                    if (String.IsNullOrEmpty(request.Name)) return (object)McpToolError.InvalidArgument("name is required");
                    if (request.Stages == null || request.Stages.Count == 0) return (object)McpToolError.InvalidArgument("stages is required and must not be empty");
                    CollectionBounds.Validate(request);

                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Pipeline pipeline = new Pipeline(request.Name);
                    pipeline.TenantId = String.IsNullOrEmpty(caller.TenantId) ? ArmadaConstants.DefaultTenantId : caller.TenantId;
                    pipeline.UserId = caller.UserId;
                    pipeline.Scope = ScopedVisibility.ResolveCreateScope(caller, request.Scope);
                    pipeline.JudgeStrength = request.JudgeStrength ?? JudgeStrengthPolicyEnum.Wait;
                    try { pipeline.MaxArchitectSlices = request.MaxArchitectSlices; }
                    catch (ArgumentOutOfRangeException) { return (object)McpToolError.InvalidArgument("maxArchitectSlices must be 0 (unlimited) or between 1 and 50"); }
                    try { pipeline.MaxParallelSlices = request.MaxParallelSlices; }
                    catch (ArgumentOutOfRangeException) { return (object)McpToolError.InvalidArgument("maxParallelSlices must be 0 (no slice limit) or between 1 and 20"); }
                    if (request.Description != null)
                        pipeline.Description = request.Description;

                    List<PipelineStage> stages = new List<PipelineStage>();
                    for (int i = 0; i < request.Stages.Count; i++)
                    {
                        PipelineStageArgs stageArgs = request.Stages[i];
                        if (String.IsNullOrEmpty(stageArgs.EmployeeName)) return (object)McpToolError.InvalidArgument("employeeName is required for stage " + (i + 1));

                        PipelineStage stage = new PipelineStage(i + 1, stageArgs.EmployeeName);
                        string? stageError = ApplyStageArgs(stage, stageArgs, i + 1);
                        if (stageError != null) return (object)McpToolError.InvalidArgument(stageError);
                        stages.Add(stage);
                    }
                    pipeline.Stages = stages;
                    CollectionBounds.Validate(pipeline);
                    string? createReferenceError = await new CaptainReferenceValidator(database).CheckStagesAsync(caller.IsAdmin ? null : pipeline.TenantId, pipeline.Stages).ConfigureAwait(false);
                    if (createReferenceError != null) return (object)McpToolError.InvalidArgument(createReferenceError);

                    await PipelineStageEmployees.BindAsync(database, pipeline, pipeline.Stages).ConfigureAwait(false);
                    await DuplicateEntityGuard.EnsurePipelineNameAvailableAsync(database, pipeline).ConfigureAwait(false);
                    pipeline = await database.Pipelines.CreateAsync(pipeline).ConfigureAwait(false);
                    return (object)pipeline;
                });

            register(
                "get_pipeline",
                "Get a pipeline by name, including its stages",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Pipeline name" }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    PipelineArgs request = JsonSerializer.Deserialize<PipelineArgs>(args!.Value, _JsonOptions)!;
                    string name = request.Name;
                    if (String.IsNullOrEmpty(name)) return (object)McpToolError.InvalidArgument("name is required");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Pipeline? pipeline = await McpCallerScope.ReadPipelineAsync(database, caller, name).ConfigureAwait(false);
                    if (pipeline == null) return (object)McpToolError.NotFound("Pipeline not found: " + name);
                    return (object)pipeline;
                });

            register(
                "update_pipeline",
                "Update an existing pipeline's properties and stages",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Pipeline name (used to look up the pipeline)" },
                        judgeStrength = new { type = "string", @enum = Enum.GetNames<JudgeStrengthPolicyEnum>(), description = "Judge strength rule: Wait holds the review until a captain at least as strong as the stages it reviews is free, ProceedAndFlag runs the best available one and flags the review, Off does not compare. Omitted keeps the stored value" },
                        maxArchitectSlices = new { type = new[] { "integer", "null" }, description = "Most slices this pipeline's plan may have: 0 is unlimited, 1 to 50 caps it, an explicit null clears it so the size probe decides (server defaults 1, 2 and 4 for Small, Medium and Large); omitted keeps the stored value" },
                        maxParallelSlices = new { type = new[] { "integer", "null" }, description = "Most slices of this pipeline's plan that run at once: 0 is no slice limit, 1 to 20 limits it, an explicit null clears it so the server's MaxParallelSlices applies; omitted keeps the stored value. Slices run together only when disjoint." },
                        description = new { type = "string", description = "New description" },
                        stages = new
                        {
                            type = "array",
                            description = "New ordered list of pipeline stages (replaces existing stages)",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    employeeName = new { type = "string", description = "Employee name for this stage" },
                                    isOptional = new { type = "boolean", description = "Whether this stage is optional (default false)" },
                                    description = new { type = "string", description = "Description of what this stage does" },
                                    requiresReview = new { type = "boolean", description = "Whether the stage's mission waits for human review (approve or deny) before the pipeline advances (default false)" },
                                    reviewDenyAction = new { type = "string", description = "What a review denial does: " + McpToolHelpers.EnumNames<ReviewDenyActionEnum>() + " (default RetryStage)" },
                                    firstResponseTimeoutMs = new { type = "integer", description = "First-response timeout for this stage in milliseconds, 1000 to 1800000; omit to inherit from the employee, captain, endpoint or server" },
                                    stageBudgetMinutes = new { type = "integer", description = "Run-time budget for this stage in minutes, 1 to 1440, counted across relaunches and not while waiting; omit to inherit" },
                                    overrunAction = new { type = "string", description = "What happens when the stage overruns: " + McpToolHelpers.EnumNames<StageOverrunActionEnum>() + "; omit to inherit (server default RerouteThenTierUp)" },
                                    captainTarget = McpCaptainTargetSchema.Build("Optional captain target for this stage, for example kind Runtime, runtime Codex, strategy MostRemainingAllowance for lowest usage Codex. A mission target or voyage assignment wins over it")
                                },
                                required = new[] { "employeeName" }
                            }
                        }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    PipelineArgs request = JsonSerializer.Deserialize<PipelineArgs>(args!.Value, _JsonOptions)!;
                    string name = request.Name;
                    if (String.IsNullOrEmpty(name)) return (object)McpToolError.InvalidArgument("name is required");

                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Pipeline? pipeline = await McpCallerScope.ReadPipelineAsync(database, caller, name).ConfigureAwait(false);
                    if (pipeline == null) return (object)McpToolError.NotFound("Pipeline not found: " + name);
                    if (!ScopedVisibility.CanEdit(caller, pipeline.Scope, pipeline.TenantId, pipeline.UserId))
                        return (object)McpToolError.Forbidden("You may only modify your own pipelines; a tenant-wide pipeline requires a tenant admin.");

                    if (request.Description != null)
                        pipeline.Description = request.Description;
                    if (request.JudgeStrength.HasValue)
                        pipeline.JudgeStrength = request.JudgeStrength;
                    if (request.MaxArchitectSlicesSent)
                    {
                        try { pipeline.MaxArchitectSlices = request.MaxArchitectSlices; }
                        catch (ArgumentOutOfRangeException) { return (object)McpToolError.InvalidArgument("maxArchitectSlices must be 0 (unlimited) or between 1 and 50"); }
                    }
                    if (request.MaxParallelSlicesSent)
                    {
                        try { pipeline.MaxParallelSlices = request.MaxParallelSlices; }
                        catch (ArgumentOutOfRangeException) { return (object)McpToolError.InvalidArgument("maxParallelSlices must be 0 (no slice limit) or between 1 and 20"); }
                    }

                    if (request.Stages != null)
                    {
                        CollectionBounds.Validate(request);
                        List<PipelineStage> stages = new List<PipelineStage>();
                        for (int i = 0; i < request.Stages.Count; i++)
                        {
                            PipelineStageArgs stageArgs = request.Stages[i];
                            if (String.IsNullOrEmpty(stageArgs.EmployeeName)) return (object)McpToolError.InvalidArgument("employeeName is required for stage " + (i + 1));

                            PipelineStage stage = new PipelineStage(i + 1, stageArgs.EmployeeName);
                            stage.PipelineId = pipeline.Id;
                            string? stageError = ApplyStageArgs(stage, stageArgs, i + 1);
                            if (stageError != null) return (object)McpToolError.InvalidArgument(stageError);
                            stages.Add(stage);
                        }
                        string? updateReferenceError = await new CaptainReferenceValidator(database).CheckStagesAsync(caller.IsAdmin ? null : caller.TenantId, stages).ConfigureAwait(false);
                        if (updateReferenceError != null) return (object)McpToolError.InvalidArgument(updateReferenceError);
                        // MCP stage arguments are optional: an omitted one keeps the stored stage's value.
                        PipelineStageMerge.PreserveOmitted(pipeline.Stages, stages, request.Stages.Select(StagePresence).ToList());
                        await PipelineStageEmployees.BindAsync(database, pipeline, stages).ConfigureAwait(false);
                        pipeline.Stages = stages;
                    }

                    Armada.Core.Services.Routing.PipelineComposer.SaveIntoCatalog(caller, pipeline);
                    pipeline.LastUpdateUtc = DateTime.UtcNow;
                    CollectionBounds.Validate(pipeline);
                    pipeline = await database.Pipelines.UpdateAsync(pipeline).ConfigureAwait(false);
                    return (object)pipeline;
                });

            register(
                "delete_pipeline",
                "Delete a pipeline by name. Built-in pipelines cannot be deleted.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Pipeline name" }
                    },
                    required = new[] { "name" }
                },
                async (args) =>
                {
                    PipelineArgs request = JsonSerializer.Deserialize<PipelineArgs>(args!.Value, _JsonOptions)!;
                    string name = request.Name;
                    if (String.IsNullOrEmpty(name)) return (object)McpToolError.InvalidArgument("name is required");

                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    Pipeline? pipeline = await McpCallerScope.ReadPipelineAsync(database, caller, name).ConfigureAwait(false);
                    if (pipeline == null) return (object)McpToolError.NotFound("Pipeline not found: " + name);
                    if (!ScopedVisibility.CanEdit(caller, pipeline.Scope, pipeline.TenantId, pipeline.UserId))
                        return (object)McpToolError.Forbidden("You may only delete your own pipelines; a tenant-wide pipeline requires a tenant admin.");
                    if (pipeline.IsBuiltIn) return (object)McpToolError.Conflict("Cannot delete built-in pipeline: " + name);

                    ObjectiveService objectives = new ObjectiveService(database);
                    await objectives.ClearSuggestedPipelineAsync(pipeline.Id).ConfigureAwait(false);
                    await database.Pipelines.DeleteAsync(pipeline.Id).ConfigureAwait(false);
                    return (object)new { Status = "deleted", Name = name };
                });
        }

        /// <summary>
        /// Copy a stage argument's optional fields onto a stage.
        /// </summary>
        /// <returns>An error message for an invalid value, or null.</returns>
        private static PipelineStageFieldPresence StagePresence(PipelineStageArgs args)
        {
            PipelineStageFieldPresence presence = new PipelineStageFieldPresence();
            presence.DescriptionSent = args.Description != null;
            presence.CaptainTargetSent = args.CaptainTarget != null;
            presence.IsOptionalSent = args.IsOptional.HasValue;
            presence.RequiresReviewSent = args.RequiresReview.HasValue;
            presence.ReviewDenyActionSent = !String.IsNullOrWhiteSpace(args.ReviewDenyAction);
            presence.FirstResponseTimeoutMsSent = args.FirstResponseTimeoutMs.HasValue;
            presence.StageBudgetMinutesSent = args.StageBudgetMinutes.HasValue;
            presence.OverrunActionSent = !String.IsNullOrWhiteSpace(args.OverrunAction);
            return presence;
        }

        private static string? ApplyStageArgs(PipelineStage stage, PipelineStageArgs stageArgs, int stageNumber)
        {
            if (stageArgs.IsOptional.HasValue)
                stage.IsOptional = stageArgs.IsOptional.Value;
            if (stageArgs.Description != null)
                stage.Description = stageArgs.Description;
            if (stageArgs.RequiresReview.HasValue)
                stage.RequiresReview = stageArgs.RequiresReview.Value;
            if (!String.IsNullOrWhiteSpace(stageArgs.ReviewDenyAction))
            {
                if (!Enum.TryParse<ReviewDenyActionEnum>(stageArgs.ReviewDenyAction.Trim(), true, out ReviewDenyActionEnum denyAction)
                    || !Enum.IsDefined(typeof(ReviewDenyActionEnum), denyAction))
                    return "reviewDenyAction for stage " + stageNumber + " must be one of " + McpToolHelpers.EnumNames<ReviewDenyActionEnum>();
                stage.ReviewDenyAction = denyAction;
            }
            if (stageArgs.FirstResponseTimeoutMs.HasValue)
            {
                try { stage.FirstResponseTimeoutMs = stageArgs.FirstResponseTimeoutMs.Value; }
                catch (ArgumentOutOfRangeException) { return "firstResponseTimeoutMs for stage " + stageNumber + " must be between 1000 and 1800000"; }
            }
            if (stageArgs.StageBudgetMinutes.HasValue)
            {
                try { stage.StageBudgetMinutes = stageArgs.StageBudgetMinutes.Value; }
                catch (ArgumentOutOfRangeException) { return "stageBudgetMinutes for stage " + stageNumber + " must be between 1 and 1440"; }
            }
            if (!String.IsNullOrWhiteSpace(stageArgs.OverrunAction))
            {
                if (!Enum.TryParse<StageOverrunActionEnum>(stageArgs.OverrunAction.Trim(), true, out StageOverrunActionEnum overrun)
                    || !Enum.IsDefined(typeof(StageOverrunActionEnum), overrun))
                    return "overrunAction for stage " + stageNumber + " must be one of " + McpToolHelpers.EnumNames<StageOverrunActionEnum>();
                stage.OverrunAction = overrun;
            }
            if (stageArgs.CaptainTarget != null)
            {
                try { stageArgs.CaptainTarget.Validate(); }
                catch (ArgumentException ex) { return "captainTarget for stage " + stageNumber + " is invalid: " + UserFacingExceptionMessage.For(ex); }
                stage.CaptainTarget = stageArgs.CaptainTarget;
            }

            return null;
        }
    }
}
