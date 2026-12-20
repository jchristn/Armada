namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Server.Ask;

    /// <summary>
    /// MCP tools for the authority of employees. Granting one is a person's act on REST, so no tool does it.
    /// </summary>
    public static class McpAuthorityTools
    {
        private const int _MaxRequests = 25;
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Registration delegate.</param>
        /// <param name="grants">Authority grants.</param>
        /// <param name="executives">Previews an executive that does not exist yet.</param>
        /// <param name="decisions">Proposals, or null when this connection has none.</param>
        /// <param name="standing">Standing approvals, which the tools only read.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, AuthorityGrantService grants, ExecutiveCreationService executives, ProposalDecisions? decisions, StandingApprovalService standing)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(grants);
            ArgumentNullException.ThrowIfNull(executives);
            ArgumentNullException.ThrowIfNull(standing);
            object employeeId = new { type = "string", description = "Employee ID (emp_ prefix)" };
            string[] kinds = AuthorityKindCatalog.Rows.Where(r => r.ArrivesWith == null && r.HeldThrough == null).Select(r => r.Kind.ToString()).ToArray();

            object scopes = new { type = "array", items = new { type = "object", properties = new { kind = new { type = "string", @enum = Enum.GetNames<AuthorityScopeKindEnum>() }, value = new { type = "string", description = "Id or name, or * for any" } } } };

            register("preview_authority",
                "Say in plain words what an employee may do without asking and what it would ask for. Name a tool to judge one call, and drafts to judge authority it does not hold yet. Without employeeId it judges a new executive with these drafts or a startingPoint; a person creates it in Armada. Changes nothing.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId,
                        startingPoint = new { type = "string", @enum = Enum.GetNames<ExecutiveStartingPointEnum>(), description = "Named set of authority for a new executive (without employeeId)" },
                        reach = new { type = "array", description = "Fleets and vessels a new executive may work on", items = new { type = "object", properties = new { kind = new { type = "string", @enum = new[] { "Fleet", "Vessel" } }, value = new { type = "string", description = "Id, or * for any" } } } },
                        tool = new { type = "string", description = "MCP tool to judge as if the employee called it" },
                        arguments = new { type = "object", description = "Arguments of that call" },
                        drafts = new
                        {
                            type = "array",
                            description = "Authority to judge as if it were granted",
                            items = new
                            {
                                type = "object",
                                properties = new
                                {
                                    kind = new { type = "string", @enum = kinds },
                                    scopes,
                                    parallelLimit = new { type = "integer" },
                                    headcountLimit = new { type = "integer" },
                                    depthLimit = new { type = "integer" },
                                    expiresUtc = new { type = "string" }
                                },
                                required = new[] { "kind" }
                            }
                        }
                    }
                },
                async args =>
                {
                    AuthorityToolArgs request = Read(args);
                    if (String.IsNullOrWhiteSpace(request.EmployeeId))
                    {
                        if (!String.IsNullOrWhiteSpace(request.Tool)) return McpToolError.InvalidArgument("tool needs the employeeId of the employee that would call it.");
                        ExecutiveCreateRequest draft = new ExecutiveCreateRequest { StartingPoint = request.StartingPoint, Reach = request.Reach, Authority = request.Drafts };
                        return Result(await executives.PreviewAsync(McpToolHelpers.ResolveCallerContext(), draft, McpToolHelpers.CallToken).ConfigureAwait(false));
                    }

                    if (request.StartingPoint.HasValue || request.Reach?.Count > 0) return McpToolError.InvalidArgument("startingPoint and reach describe a new executive. Leave employeeId out, or name the authority in drafts.");
                    AuthorityPreviewRequest preview = new AuthorityPreviewRequest { Tool = request.Tool, Arguments = request.Arguments?.GetRawText(), Drafts = request.Drafts };
                    return Result(await grants.PreviewAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId ?? "", preview, McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("revoke_authority",
                "Take an authority item away from an employee. What was passed down from it stops too.",
                new { type = "object", properties = new { employeeId, itemId = new { type = "string", description = "Authority item ID (aui_ prefix)" } }, required = new[] { "employeeId", "itemId" } },
                async args =>
                {
                    AuthorityToolArgs request = Read(args);
                    return Result(await grants.RevokeAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId ?? "", request.ItemId ?? "", McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("list_standing_approvals",
                "List the standing approvals of your tenant, newest first, revoked ones included. A standing approval that is on approves at once, in the name of the person who turned it on, an employee's proposal to store a command, to run a check with a command of its own, or to run a fleet action that runs a command. Only a signed-in person turns one on, in Armada; no tool does. Changes nothing.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        maxResults = new { type = "integer", description = "Page size (default 25)" },
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async args =>
                {
                    EnumerationQuery query = args.HasValue ? JsonSerializer.Deserialize<EnumerationQuery>(args.Value, _JsonOptions) ?? new EnumerationQuery() : new EnumerationQuery();
                    return await standing.EnumerateAsync(McpToolHelpers.ResolveCallerContext(), query, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("whoami",
                "Say who you are in Armada: your definition as an employee, your place in the organization (your managers and direct reports, each with how to reach it), your skills, what you may do without asking with its limits, and the work this run belongs to. Needs no authority. To find anyone else, use find_employees.",
                new { type = "object", properties = new { } },
                async args => decisions == null ? Offline() : Result(await decisions.Delegation.WhoAmIAsync(McpToolHelpers.ResolveCallerContext(), McpToolHelpers.CallToken).ConfigureAwait(false)));

            register("grant_authority",
                "Pass an authority you hold down to an employee below you. Needs an item of that kind that a person marked as delegable; what you give reaches no further than yours and ends with it. Ask for more with request_authority.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId,
                        kind = new { type = "string", @enum = kinds },
                        scopes,
                        delegable = new { type = "boolean", description = "Whether the employee may pass it down in turn" },
                        parallelLimit = new { type = "integer" },
                        headcountLimit = new { type = "integer" },
                        depthLimit = new { type = "integer" },
                        expiresUtc = new { type = "string" },
                        reason = new { type = "string", description = "Why" }
                    },
                    required = new[] { "employeeId", "kind" }
                },
                async args =>
                {
                    if (decisions == null) return Offline();
                    AuthorityToolArgs request = Read(args);
                    return Result(await decisions.Delegation.PassDownAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId ?? "", request, McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("request_authority",
                "Ask a person to let you do something from now on without asking each time. It files a request in their inbox and grants nothing. Needs no authority. Use it for work that will come back; a single call you may not make becomes a proposal by itself.",
                new { type = "object", properties = new { kind = new { type = "string", @enum = kinds }, scopes, reason = new { type = "string", description = "Why, for the person who decides" } }, required = new[] { "kind", "reason" } },
                async args =>
                {
                    if (decisions == null) return Offline();
                    return Result(await decisions.RequestAuthorityAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("act_for_team",
                "Take on a request of an employee below you, so that the act runs under your authority. Needs ActForTeam for that employee, and authority you may pass down that covers the act. Without proposalId it lists the open requests of your team and says which you may take on.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        proposalId = new { type = "string", description = "Proposal ID (aap_ prefix)" },
                        reason = new { type = "string", description = "Why, for the employee that asked" },
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken,
                        maxResults = McpPagingSchema.MaxResults(_MaxRequests, _MaxRequests)
                    }
                },
                async args =>
                {
                    if (decisions == null) return Offline();
                    AuthorityToolArgs request = Read(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (String.IsNullOrWhiteSpace(request.ProposalId))
                    {
                        int size = Math.Clamp(request.MaxResults ?? _MaxRequests, 1, _MaxRequests);
                        ProposalQuery page = new ProposalQuery { MaxResults = size, Skip = request.Skip, ContinuationToken = request.ContinuationToken };
                        return Result(await decisions.Delegation.EnumerateTeamRequestsAsync(caller, page, McpToolHelpers.CallToken).ConfigureAwait(false));
                    }

                    AskProposalDecision decision = await decisions.TakeOnAsync(caller, request.ProposalId, request.Reason, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (decision.StatusCode == 200) return decision.Proposal!;
                    AgentActScope.Refused(decision.Code);
                    return new InboxAnswerResult<Proposal> { StatusCode = decision.StatusCode, Message = decision.Message, Code = decision.Code }.ToToolError();
                });
        }

        private static object Offline()
        {
            return McpToolError.Unavailable("This connection has no proposals.");
        }

        private static AuthorityToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<AuthorityToolArgs>(args.Value, _JsonOptions) ?? new AuthorityToolArgs() : new AuthorityToolArgs();
        }

        private static object Result<T>(AuthorityResult<T> result) where T : class
        {
            if (result.Code != null) AgentActScope.Refused(result.Code);
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok: return result.Value!;
                case EmployeeWriteStatusEnum.NotFound: return McpToolError.NotFound(result.Message);
                case EmployeeWriteStatusEnum.Forbidden: return McpToolError.Forbidden(result.Message, result.Code);
                default: return McpToolError.InvalidArgument(result.Message);
            }
        }
    }
}
