namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Routing;

    /// <summary>
    /// MCP tools that explain an assignment (AG-6.5) and compose or suggest a pipeline (AG-6.6).
    /// </summary>
    public static class McpRoutingTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="explainer">Assignment explainer.</param>
        /// <param name="composer">Pipeline composer.</param>
        /// <param name="suggester">Pipeline suggester.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, AssignmentExplainer explainer, PipelineComposer composer, PipelineSuggester suggester)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            if (explainer == null) throw new ArgumentNullException(nameof(explainer));
            if (composer == null) throw new ArgumentNullException(nameof(composer));
            if (suggester == null) throw new ArgumentNullException(nameof(suggester));

            register("explain_assignment",
                "Why this employee runs a mission on this captain: how the employee and the captain were chosen, who chose (Person, Executive, Planner, Default or Ladder), the reason code, the fit result, the captains passed over and the employee's first-pass rate on the captain.",
                new { type = "object", properties = new { missionId = new { type = "string", description = "Mission ID (msn_ prefix)" } }, required = new[] { "missionId" } },
                async args =>
                {
                    RoutingToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.MissionId)) return McpToolError.InvalidArgument("missionId is required");
                    try
                    {
                        return await explainer.ExplainAsync(McpToolHelpers.ResolveCallerContext(), request.MissionId, McpToolHelpers.CallToken).ConfigureAwait(false);
                    }
                    catch (KeyNotFoundException ex) { return McpToolError.NotFound(ex.Message); }
                });

            register("suggest_pipeline",
                "Rank pipelines for a piece of work by how their earlier voyages did on similar work. A run of an employee is offered only the pipelines its ChoosePipeline authority names.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        title = new { type = "string", description = "Title of the work" },
                        description = new { type = "string", description = "What the work is" },
                        limit = new { type = "integer", description = "How many of the best to return, 1 to 50 (default 5)" }
                    }
                },
                async args =>
                {
                    RoutingToolArgs request = Read(args);
                    try
                    {
                        return await suggester.SuggestAsync(McpToolHelpers.ResolveCallerContext(), new PipelineSuggestRequest
                        {
                            Title = request.Title, Description = request.Description, MaxResults = request.Limit ?? 5
                        }, McpToolHelpers.CallToken).ConfigureAwait(false);
                    }
                    catch (ArgumentException ex) { return McpToolError.InvalidArgument(ex.Message); }
                });

            register("compose_pipeline",
                "Compose a stage list for one voyage and store it as a composed pipeline, then dispatch with the returned pipeline id. The policy: at most 12 stages, a verifying duty held by an independent employee after the last work stage, no duty twice without a work stage between, and every stage an employee or duty that can be reached. preview checks without storing.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        description = new { type = "string", description = "What the pipeline is for" },
                        stages = new
                        {
                            type = "array",
                            description = "Stages in order; each names an employee or a duty",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    employeeName = new { type = "string", description = "Employee name; omit to let the duty choose" },
                                    duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Duty of the stage" },
                                    description = new { type = "string", description = "What the stage does" },
                                    requiresReview = new { type = "boolean", description = "Wait for a person's review before the next stage" },
                                    captainTarget = McpCaptainTargetSchema.Build("Optional captain target for this stage")
                                }
                            }
                        },
                        judgeStrength = new { type = "string", @enum = Enum.GetNames<JudgeStrengthPolicyEnum>(), description = "Judge strength rule (default Wait)" },
                        preview = new { type = "boolean", description = "Check without storing" }
                    },
                    required = new[] { "stages" }
                },
                async args =>
                {
                    RoutingToolArgs request = Read(args);
                    if (request.Stages == null || request.Stages.Count == 0) return McpToolError.InvalidArgument("stages is required");
                    PipelineComposeRequest compose = new PipelineComposeRequest { Description = request.Description, Stages = request.Stages, JudgeStrength = request.JudgeStrength };
                    try
                    {
                        AuthContext caller = McpToolHelpers.ResolveCallerContext();
                        return request.Preview
                            ? await composer.PreviewAsync(caller, compose, McpToolHelpers.CallToken).ConfigureAwait(false)
                            : await composer.ComposeAsync(caller, compose, McpToolHelpers.CallToken).ConfigureAwait(false);
                    }
                    catch (ArgumentException ex) { return McpToolError.InvalidArgument(ex.Message); }
                });
        }

        private static RoutingToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<RoutingToolArgs>(args.Value, _JsonOptions) ?? new RoutingToolArgs() : new RoutingToolArgs();
        }
    }
}
