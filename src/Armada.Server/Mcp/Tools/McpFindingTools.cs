namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools for findings: file_finding, dispose_finding, verify_finding and armada_amend_plan. The list is entityType
    /// findings of enumerate.
    /// </summary>
    public static class McpFindingTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the finding tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="findings">Finding service.</param>
        /// <param name="plans">Plan amendments, or null on a server that dispatches nothing.</param>
        /// <exception cref="ArgumentNullException">Thrown when register or findings is null.</exception>
        public static void Register(RegisterToolDelegate register, FindingService findings, PlanAmendmentService? plans)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(findings);

            register("file_finding",
                "Raise a finding: something is wrong with what you work from. Say what it is about: Plan (the plan or a slice of it), Specification (the requirements), Instructions (your own), "
                + "Report, Change (another mission's work) or Release. It goes to whoever made it, who must answer. A Blocking finding about a plan holds the slices that build on it until the planner has answered. "
                + "Reviewers report defects in the work they review in their verdict or result instead. Returns the finding (fnd_).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        subjectKind = new { type = "string", @enum = Enum.GetNames<FindingSubjectKindEnum>(), description = "What it is about" },
                        severity = new { type = "string", @enum = new[] { nameof(HandoffFindingSeverityEnum.Blocking), nameof(HandoffFindingSeverityEnum.NonBlocking) }, description = "Blocking (default) when the work must not go on as it is" },
                        scenario = new { type = "string", description = "The situation, the requirement it breaks, and the expected and actual behavior" },
                        requiredFix = new { type = "string", description = "The correction you ask for" },
                        evidence = new { type = "string", description = "What shows it: output, a quote, a commit" },
                        missionId = new { type = "string", description = "Mission that made what it is about (msn_ prefix). Defaults to the plan, specification or work your mission builds on" },
                        slice = new { type = "integer", minimum = 1, description = "Slice of the plan, from 1 (Plan only). Defaults to the slice you build" },
                        artifactId = new { type = "string", description = "Artifact it is about; the release ID for Release" },
                        file = new { type = "string", description = "Affected file, relative to the repository" },
                        line = new { type = "integer", minimum = 1, description = "Affected line" }
                    },
                    required = new[] { "subjectKind", "scenario" }
                },
                async args => await findings.FileAsync(McpToolHelpers.ResolveCallerContext(), Read<FindingFileRequest>(args), McpToolHelpers.CallToken).ConfigureAwait(false));

            register("dispose_finding",
                "Answer a finding that is addressed to you: Fixed (with commitHash for a change), Rejected (with reason), Deferred (with reason; it goes to the backlog as an objective) or Duplicate (with reason and duplicateOfFindingId). "
                + "Its author checks the answer. You may defer a non-blocking finding alone; rejecting or deferring a blocking one stands only if its author agrees. A plan is fixed with armada_amend_plan.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        findingId = new { type = "string", description = "Finding ID (fnd_ prefix)" },
                        disposition = new { type = "string", @enum = Enum.GetNames<FindingDispositionEnum>(), description = "Your answer" },
                        reason = new { type = "string", description = "Why. Required unless it is fixed" },
                        commitHash = new { type = "string", description = "The commit that fixes it" },
                        objectiveId = new { type = "string", description = "For Deferred: the objective that holds it (obj_ prefix). Left out, one is created" },
                        duplicateOfFindingId = new { type = "string", description = "For Duplicate: the finding that says the same (fnd_ prefix)" }
                    },
                    required = new[] { "findingId", "disposition" }
                },
                async args =>
                {
                    FindingToolArgs request = Read<FindingToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(request.FindingId)) return McpToolError.InvalidArgument("findingId is required");
                    return await findings.DisposeAsync(McpToolHelpers.ResolveCallerContext(), request.FindingId, request, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("verify_finding",
                "Check the answer to a finding you raised: Verified when you agree, which closes it, or Reopened with evidence when you do not. Reopening a rejected finding, or a blocking one that was deferred, makes it a dispute that a manager decides.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        findingId = new { type = "string", description = "Finding ID (fnd_ prefix)" },
                        result = new { type = "string", @enum = Enum.GetNames<FindingVerificationEnum>(), description = "Whether the answer holds" },
                        evidence = new { type = "string", description = "What you checked. Required for Reopened" }
                    },
                    required = new[] { "findingId", "result" }
                },
                async args =>
                {
                    FindingToolArgs request = Read<FindingToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(request.FindingId)) return McpToolError.InvalidArgument("findingId is required");
                    if (request.Result == null) return McpToolError.InvalidArgument("result is required: " + String.Join(", ", Enum.GetNames<FindingVerificationEnum>()));
                    FindingVerifyRequest check = new FindingVerifyRequest { Evidence = request.Evidence };
                    return request.Result == FindingVerificationEnum.Verified
                        ? await findings.VerifyAsync(McpToolHelpers.ResolveCallerContext(), request.FindingId, check, McpToolHelpers.CallToken).ConfigureAwait(false)
                        : await findings.ReopenAsync(McpToolHelpers.ResolveCallerContext(), request.FindingId, check, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register(PlanAmendmentService.ToolName,
                "Change slices of your plan that have not started, to answer the finding this run was started for. Give only what changes. It answers the finding as Fixed, and the slices that waited go on. "
                + "When the plan is right as it is, reject the finding with dispose_finding instead. Only the planner's run for that finding may call it.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        findingId = new { type = "string", description = "The finding you answer (fnd_ prefix)" },
                        reason = new { type = "string", description = "What was wrong with the plan and what the change does about it" },
                        changes = new
                        {
                            type = "array",
                            description = "One entry for each slice you change",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    slice = new { type = "integer", minimum = 1, description = "Number of the slice, from 1" },
                                    title = new { type = "string", description = "New title" },
                                    description = new { type = "string", description = "New description of the whole work of the slice" },
                                    ownedPaths = new { type = "array", items = new { type = "string" }, description = "New list of the paths it owns" },
                                    readsPaths = new { type = "array", items = new { type = "string" }, description = "New list of the paths it reads" }
                                },
                                required = new[] { "slice" }
                            }
                        }
                    },
                    required = new[] { "findingId", "reason", "changes" }
                },
                async args =>
                {
                    if (plans == null) return McpToolError.Unavailable("Plans cannot be amended on this server.");
                    return await plans.AmendAsync(McpToolHelpers.ResolveCallerContext(), Read<PlanAmendmentRequest>(args), McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }
    }
}
