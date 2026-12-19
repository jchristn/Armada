namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools for employees and the organization tree. Lists are the enumerate types employees and employee_revisions.
    /// <see cref="EmployeeService"/> decides what a caller may see and change.
    /// </summary>
    public static class McpEmployeeTools
    {
        #region Private-Members

        private static readonly object _PrioritySchema = new
        {
            type = "array",
            description = "Ordered captain classes (at most 256); at least one field per entry. Empty clears the hierarchy.",
            items = new
            {
                type = "object",
                properties = new
                {
                    captainId = new { type = "string", minLength = 1, maxLength = 1024, description = "Exact captain id (cpt_ prefix)" },
                    loginId = new { type = "string", minLength = 1, maxLength = 1024, description = "Exact runtime login id (rlg_ prefix); AND with the other fields" },
                    runtime = new { type = "string", @enum = Enum.GetNames<AgentRuntimeEnum>() },
                    model = new { type = "string", minLength = 1, maxLength = 1024 },
                    endpoint = new { type = "string", minLength = 1, maxLength = 1024, description = "Mux endpoint name (runtime Mux) or exact managed inference endpoint ID (runtime ApiEndpoint; matches captain ModelEndpointId)" },
                    minimumTier = new { type = "string", @enum = Enum.GetNames<CaptainTierEnum>() }
                }
            }
        };

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private static readonly object _EmployeeId = new { type = "string", description = "Employee ID (emp_ prefix)" };
        private static readonly object _Reason = new { type = "string", description = "Why; kept on the revision" };
        private static readonly object _Evidence = new { type = "array", items = new { type = "string" }, description = "IDs of the records that support the change" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="employees">Employee service.</param>
        /// <param name="tree">Retirements that also close the inbox and revoke authority; null retires through the employee service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, EmployeeService employees, TreeOperationService? tree = null)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(employees);

            register("create_employee",
                "Create an employee in your tenant. With no manager it is a root that answers to a person. A person's act: a run of an employee hires with hire_employee.",
                new { type = "object", properties = Fields(false), required = new[] { "name" } },
                async args =>
                {
                    EmployeeCreateRequest request = Read<EmployeeCreateRequest>(args);
                    return Result(await employees.CreateAsync(McpToolHelpers.ResolveCallerContext(), request.ToEmployee(), request, McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("get_employee",
                "Get one employee by ID or by name. List them with enumerate entityType employees.",
                new { type = "object", properties = new { employeeId = _EmployeeId, name = new { type = "string", description = "Employee name, when you have no ID" } } },
                async args =>
                {
                    EmployeeToolArgs request = Read<EmployeeToolArgs>(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (String.IsNullOrWhiteSpace(request.EmployeeId) && String.IsNullOrWhiteSpace(request.Name)) return McpToolError.InvalidArgument("employeeId or name is required");
                    Employee? employee = !String.IsNullOrWhiteSpace(request.EmployeeId)
                        ? await employees.ReadAsync(caller, request.EmployeeId, McpToolHelpers.CallToken).ConfigureAwait(false)
                        : await employees.ReadByNameAsync(caller, request.Name!, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return employee != null ? employee : McpToolError.NotFound("Employee not found: " + (request.EmployeeId ?? request.Name) + ". List the employees to see their names and ids.");
                });

            register("get_employee_track_record",
                "Get the track record of one employee: its work per duty, captain, model and revision; the findings it raised and how many were upheld; and for an employee that verifies, its detection rate and false positive rate on seeded changes, each with its counts and its 95 percent interval. Detection is empty until run_reviewer_battery has measured the employee.",
                new { type = "object", properties = new { employeeId = _EmployeeId }, required = new[] { "employeeId" } },
                async args =>
                {
                    string id = RequireId(Read<EmployeeToolArgs>(args));
                    EmployeeTrackRecordReport? report = await employees.ReadTrackRecordAsync(McpToolHelpers.ResolveCallerContext(), id, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return report != null ? report : McpToolError.NotFound("Employee not found: " + id + ". List the employees to see their names and ids.");
                });

            register("update_employee",
                "Change an employee. Omitted fields stay. A change to the definition writes a revision; a new name, title, scope or manager does not. A run of an employee changes a definition with retune_employee instead.",
                new { type = "object", properties = Fields(true), required = new[] { "employeeId" } },
                async args =>
                {
                    string id = RequireId(Read<EmployeeToolArgs>(args));
                    EmployeeUpdateRequest request = EmployeeUpdateFieldPresence.Read(JsonSerializer.Serialize(args!.Value), _JsonOptions);
                    return Result(await employees.UpdateAsync(McpToolHelpers.ResolveCallerContext(), id, request, request, McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("retire_employee",
                "Retire an employee. Its record, history and name stay, its direct reports move to the successor, or to its manager, its open inbox items close and its authority is revoked. preview_retire shows what it would do.",
                new
                {
                    type = "object",
                    properties = new { employeeId = _EmployeeId, successorId = new { type = "string", description = "Employee that takes over the direct reports" }, reason = _Reason },
                    required = new[] { "employeeId" }
                },
                async args =>
                {
                    EmployeeToolArgs request = Read<EmployeeToolArgs>(args);
                    if (tree != null)
                    {
                        RetireRequest retire = new RetireRequest { SuccessorId = request.SuccessorId, Reason = request.Reason };
                        return (await tree.RetireAsync(McpToolHelpers.ResolveCallerContext(), RequireId(request), retire, McpToolHelpers.CallToken).ConfigureAwait(false)).Employee!;
                    }

                    return Result(await employees.RetireAsync(McpToolHelpers.ResolveCallerContext(), RequireId(request), request.SuccessorId, McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("rollback_employee",
                "Make the definition of an earlier revision active again, as a new revision. List revisions with enumerate entityType employee_revisions. A run of an employee may do it once; going back and forth, or undoing a locked field, takes a person.",
                new
                {
                    type = "object",
                    properties = new { employeeId = _EmployeeId, number = new { type = "integer", minimum = 1, description = "Revision number to restore" }, reason = _Reason, evidence = _Evidence },
                    required = new[] { "employeeId", "number" }
                },
                async args =>
                {
                    EmployeeToolArgs request = Read<EmployeeToolArgs>(args);
                    if (!request.Number.HasValue) return McpToolError.InvalidArgument("number is required");
                    return Result(await employees.RollbackAsync(McpToolHelpers.ResolveCallerContext(), RequireId(request), request.Number.Value, request, McpToolHelpers.CallToken).ConfigureAwait(false));
                });

            register("get_organization_tree",
                "Read who reports to whom: the tree below one employee, or a page of whole trees by the name of the root.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = new { type = "string", description = "Employee at the top; omit for every tree" },
                        includeRetired = new { type = "boolean", description = "Default false" },
                        maxResults = McpPagingSchema.MaxResults(100),
                        skip = McpPagingSchema.Skip,
                        continuationToken = McpPagingSchema.ContinuationToken
                    }
                },
                async args =>
                {
                    OrganizationTreeArgs request = Read<OrganizationTreeArgs>(args);
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    if (String.IsNullOrWhiteSpace(request.EmployeeId))
                    {
                        EnumerationQuery page = request.ApplyTo(new EnumerationQuery(OrganizationTreeService.DefaultPageSize));
                        EnumerationResult<OrganizationTreeNode> trees = await employees.Tree.ReadTreesAsync(caller, request.IncludeRetired, page, McpToolHelpers.CallToken).ConfigureAwait(false);
                        await employees.Health.StampAsync(trees.Objects, DateTime.UtcNow, McpToolHelpers.CallToken).ConfigureAwait(false);
                        return trees;
                    }

                    OrganizationTreeNode? tree = await employees.Tree.ReadSubtreeAsync(caller, request.EmployeeId, request.IncludeRetired, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (tree == null) return McpToolError.NotFound("Employee not found: " + request.EmployeeId + ". List the employees to see their names and ids.");
                    await employees.Health.StampAsync(new List<OrganizationTreeNode> { tree }, DateTime.UtcNow, McpToolHelpers.CallToken).ConfigureAwait(false);
                    return tree;
                });
        }

        #endregion

        #region Private-Methods

        private static Dictionary<string, object> Fields(bool update)
        {
            string clears = update ? "; null clears it" : "";
            Dictionary<string, object> fields = new Dictionary<string, object>();
            if (update) fields["employeeId"] = _EmployeeId;
            fields["name"] = new { type = "string", description = "Unique in the tenant" };
            fields["title"] = new { type = "string" };
            fields["description"] = new { type = "string" };
            fields["parentEmployeeId"] = new { type = new[] { "string", "null" }, description = "Manager" + (update ? "; null makes it a root" : "") };
            fields["ownerUserId"] = new { type = "string", description = "Person a root answers to (default you)" };
            fields["duties"] = new { type = "array", items = new { type = "string", @enum = Enum.GetNames<DutyEnum>() } };
            fields["promptTemplateName"] = new { type = "string", description = update ? "Prompt template" : "Prompt template (default: that of the first duty)" };
            fields["scope"] = new { type = "string", @enum = Enum.GetNames<ScopeEnum>(), description = "Only an admin makes or keeps one TenantWide" };
            fields["shared"] = new { type = "boolean", description = "Every manager may give it work (admin only)" };
            fields["defaultCaptainId"] = new { type = new[] { "string", "null" }, description = "Preferred captain" + clears };
            fields["captainPriorities"] = _PrioritySchema;
            fields["ladder"] = new { type = "array", items = new { type = "object" }, description = "Captains to move up through when one cannot finish, lowest first; entries as in captainPriorities" };
            fields["priorityAvailability"] = new { type = "string", @enum = Enum.GetNames<EmployeePriorityAvailabilityEnum>() };
            fields["priorityExhaustion"] = new { type = "string", @enum = Enum.GetNames<EmployeePriorityExhaustionEnum>() };
            fields["selectionStrategy"] = Nullable(Enum.GetNames<CaptainSelectionStrategyEnum>(), "Null for the server setting");
            fields["firstResponseTimeoutMs"] = new { type = new[] { "integer", "null" }, description = "1000 to 1800000; null inherits" };
            fields["stageBudgetMinutes"] = new { type = new[] { "integer", "null" }, description = "1 to 1440; null inherits" };
            fields["overrunAction"] = Nullable(Enum.GetNames<StageOverrunActionEnum>(), "Null inherits");
            fields["turnSettings"] = new { type = new[] { "object", "null" }, description = "Executive only: historyTurns, turnTimeoutMinutes, narrateMilestones, narrationTimeoutSeconds, reportResultsOnCompletion; a null value inherits" };
            fields["reason"] = _Reason;
            fields["evidence"] = _Evidence;
            return fields;
        }

        private static object Nullable(string[] names, string description)
        {
            return new { type = new[] { "string", "null" }, @enum = names.Cast<object?>().Append(null).ToArray(), description };
        }

        private static T Read<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }

        private static string RequireId(EmployeeToolArgs request)
        {
            return String.IsNullOrWhiteSpace(request.EmployeeId) ? throw new ArgumentException("employeeId is required.") : request.EmployeeId;
        }

        private static object Result(EmployeeWriteResult result)
        {
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok: return result.Employee!;
                case EmployeeWriteStatusEnum.NotFound: return McpToolError.NotFound(result.Message);
                case EmployeeWriteStatusEnum.Forbidden: return McpToolError.Forbidden(result.Message);
                case EmployeeWriteStatusEnum.Conflict: return McpToolError.Conflict(result.Message);
                case EmployeeWriteStatusEnum.TreeRefused:
                    string? code = result.TreeRefusal?.ToString();
                    return result.TreeRefusal == OrganizationTreeRefusalEnum.ManagerNotFound ? McpToolError.InvalidArgument(result.Message, code) : McpToolError.Conflict(result.Message, code);
                default: return McpToolError.InvalidArgument(result.Message);
            }
        }

        #endregion
    }
}
