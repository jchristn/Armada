namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Hiring;

    /// <summary>
    /// The hiring tools (AG-3.1): hire_employee and preview_hire.
    /// </summary>
    public static class McpHiringTools
    {
        #region Private-Members

        // An unknown field in an authority item is refused: ignoring a misspelled limit would grant more than was asked.
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RefuseUnknownAuthorityFields } }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="hiring">Hiring service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, HiringService hiring)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(hiring);

            object properties = new
            {
                name = new { type = "string", description = "Unique in the tenant" },
                title = new { type = "string" },
                description = new { type = "string" },
                templateId = new { type = "string", description = "Employee template ID (etp_ prefix) or name; it fills what the hire leaves out. List them with enumerate entityType employee_templates" },
                duties = new { type = "array", items = new { type = "string", @enum = Enum.GetNames<DutyEnum>() } },
                instructions = new { type = "string", description = "The role, written out; stored as the employee's own prompt template after the duty's" },
                promptTemplateName = new { type = "string", description = "A prompt template in place of instructions (default: the template's, or that of the first duty)" },
                parentEmployeeId = new { type = "string", description = "Manager: you or an employee below you (default you)" },
                defaultCaptainId = new { type = "string", description = "Preferred captain, inside the captains your Hire authority reaches" },
                captainPriorities = new { type = "array", items = new { type = "object" }, description = "Ordered captain matchers, as on an employee" },
                authority = new
                {
                    type = "array",
                    description = "Authority to give the hire: items with kind, scopes, delegable and limits. It is cut down to what you may pass on",
                    items = new
                    {
                        type = "object",
                        additionalProperties = false,
                        properties = new
                        {
                            kind = new { type = "string", @enum = Enum.GetNames<AuthorityKindEnum>() },
                            scopes = new
                            {
                                type = "array",
                                description = "Where it holds: {kind, value} pairs, value * for any. Hire needs a Duty scope, ChooseCaptain one of Captain, Login, Runtime, Model or Tier, Dispatch a Fleet or Vessel",
                                items = new { type = "object", properties = new { kind = new { type = "string", @enum = Enum.GetNames<AuthorityScopeKindEnum>() }, value = new { type = "string" } }, required = new[] { "kind", "value" } }
                            },
                            delegable = new { type = "boolean" },
                            parallelLimit = new { type = "integer" },
                            headcountLimit = new { type = "integer", description = "Hire: how many employees it may have below it" },
                            depthLimit = new { type = "integer", description = "Hire: how many levels below it" },
                            retuneLimit = new { type = "integer" },
                            retunePeriodHours = new { type = "integer" },
                            trialRequired = new { type = "boolean" },
                            reason = new { type = "string" }
                        },
                        required = new[] { "kind" }
                    }
                },
                reason = new { type = "string", description = "Why; kept on revision 1 and on a hire request" }
            };

            register("hire_employee",
                "Hire an employee under you or an employee below you, inside your Hire authority; naming a captain, login, runtime or model also needs ChooseCaptain. Its authority is what you ask for cut down to what you may pass on. Too deep or too many direct reports is refused (GuardTripped); past the headcount or the day's hire limit the hire becomes a hire request that a person decides on. Without Hire authority, in a conversation, the hire becomes a proposal. Try preview_hire first.",
                new { type = "object", properties, required = new[] { "name" } },
                async args => Result(await hiring.HireAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false)));

            register("preview_hire",
                "Show what hire_employee would do without doing it: the employee, the authority asked and what it is cut down to, each guard with its limit and count, and whether it would be hired, requested or refused.",
                new { type = "object", properties, required = new[] { "name" } },
                async args => Result(await hiring.PreviewAsync(McpToolHelpers.ResolveCallerContext(), Read(args), McpToolHelpers.CallToken).ConfigureAwait(false)));
        }

        #endregion

        #region Private-Methods

        private static void RefuseUnknownAuthorityFields(JsonTypeInfo info)
        {
            if (info.Type == typeof(AuthorityGrantRequest)) info.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        }

        private static HireRequest Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<HireRequest>(args.Value, _JsonOptions) ?? new HireRequest() : new HireRequest();
        }

        private static object Result<T>(AuthorityResult<T> result) where T : class
        {
            if (result.Code != null) AgentActScope.Refused(result.Code);
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok: return result.Value!;
                case EmployeeWriteStatusEnum.NotFound: return McpToolError.NotFound(result.Message);
                case EmployeeWriteStatusEnum.Forbidden: return McpToolError.Forbidden(result.Message, result.Code);
                case EmployeeWriteStatusEnum.Conflict:
                case EmployeeWriteStatusEnum.TreeRefused: return McpToolError.Conflict(result.Message, result.Code);
                default: return McpToolError.InvalidArgument(result.Message);
            }
        }

        #endregion
    }
}
