namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Employees offered as tools on the Admiral's MCP server (AG-4.15), so a person's own Claude Code or Codex session can
    /// ask them. A person offers an employee under <c>employee_</c> and its handle, or a name of their own that never begins
    /// <c>armada_</c>. A caller is offered at most <see cref="MaxPerCaller"/> of them, and only a person's session is: a run
    /// has its own tools. A call creates the same task as any other caller's question.
    /// </summary>
    public sealed class EmployeeToolService
    {
        #region Public-Members

        /// <summary>
        /// Most employees offered to one caller as tools ([Tool list budgets] in AGENTS_PLAN.md).
        /// </summary>
        public const int MaxPerCaller = 20;

        /// <summary>
        /// Start of a default tool name.
        /// </summary>
        public const string Prefix = "employee_";

        /// <summary>
        /// The start no employee tool may have.
        /// </summary>
        public const string ReservedPrefix = "armada_";

        /// <summary>
        /// Whether a name is taken by one of the Admiral's own tools. Set by the server.
        /// </summary>
        public Func<string, bool>? IsServerTool { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly Regex _Name = new Regex("^[a-z][a-z0-9_]{0,63}$", RegexOptions.Compiled);
        private readonly DatabaseDriver _Database;
        private readonly AgentTaskService _Tasks;
        private readonly LineageContext _Lineages;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="tasks">Task service.</param>
        /// <param name="lineages">Lineages.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeToolService(DatabaseDriver database, AgentTaskService tasks, LineageContext lineages, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Offer an employee as a tool, or rename its tool. A null name gives employee_ and its handle.
        /// </summary>
        /// <param name="caller">A person who may change the employee.</param>
        /// <param name="employeeId">Employee id or name.</param>
        /// <param name="request">Name and description.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tool.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the name is not allowed.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such employee.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no person, or may not change the employee.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when another employee of the tenant has the name.</exception>
        public async Task<EmployeeTool> OfferAsync(AuthContext caller, string? employeeId, EmployeeToolRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Employee employee = await ReadOwnAsync(caller, employeeId, token).ConfigureAwait(false);
            string name = String.IsNullOrWhiteSpace(request.ToolName) ? DefaultName(employee) : request.ToolName.Trim();
            string? problem = CheckName(name);
            if (problem != null) throw new ArgumentException(problem, nameof(request));
            EmployeeTool? taken = await _Database.EmployeeTools.ReadByNameAsync(employee.TenantId!, name, token).ConfigureAwait(false);
            if (taken != null && taken.EmployeeId != employee.Id) throw new DuplicateEntityException("EmployeeTool", "ToolName", name, "Another employee is offered as tool " + name + ".");
            EmployeeTool? current = await _Database.EmployeeTools.ReadAsync(employee.Id, token).ConfigureAwait(false);
            EmployeeTool tool = new EmployeeTool
            {
                EmployeeId = employee.Id,
                TenantId = employee.TenantId,
                ToolName = name,
                Description = String.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                CreatedByUserId = current?.CreatedByUserId ?? caller.UserId,
                CreatedUtc = current?.CreatedUtc ?? DateTime.UtcNow
            };
            return await _Database.EmployeeTools.UpsertAsync(tool, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The tool an employee is offered as, or null.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tool or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such employee.</exception>
        public async Task<EmployeeTool?> ReadAsync(AuthContext caller, string? employeeId, CancellationToken token = default)
        {
            Employee employee = await ReadVisibleAsync(caller, employeeId, token).ConfigureAwait(false);
            return await _Database.EmployeeTools.ReadAsync(employee.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Stop offering an employee as a tool.
        /// </summary>
        /// <param name="caller">A person who may change the employee.</param>
        /// <param name="employeeId">Employee id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether it was offered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such employee.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no person, or may not change the employee.</exception>
        public async Task<bool> WithdrawAsync(AuthContext caller, string? employeeId, CancellationToken token = default)
        {
            Employee employee = await ReadOwnAsync(caller, employeeId, token).ConfigureAwait(false);
            return await _Database.EmployeeTools.DeleteAsync(employee.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The employees offered to a caller as tools: only to a person's session, only employees it can see that are active,
        /// by tool name, at most <see cref="MaxPerCaller"/>.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The offers.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<List<EmployeeToolOffer>> ListForAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            List<EmployeeToolOffer> offers = new List<EmployeeToolOffer>();
            if (!IsPerson(caller)) return offers;
            foreach (EmployeeTool tool in await _Database.EmployeeTools.EnumerateAsync(TenantOf(caller), token).ConfigureAwait(false))
            {
                if (offers.Count >= MaxPerCaller) break;
                Employee? employee = await _Database.Employees.ReadAsync(tool.EmployeeId, token).ConfigureAwait(false);
                if (employee == null || employee.Status != EmployeeStatusEnum.Active || !Visible(caller, employee)) continue;
                offers.Add(new EmployeeToolOffer { ToolName = tool.ToolName, EmployeeId = employee.Id, Description = DescriptionOf(tool, employee) });
            }

            return offers;
        }

        /// <summary>
        /// Ask an employee through its tool. The question becomes a task, as any caller's does: filed for an employee that runs
        /// turns, sent to the agent of a remote employee. The call waits a little for the answer and otherwise returns the
        /// task to follow with get_agent_task.
        /// </summary>
        /// <param name="caller">A person's session.</param>
        /// <param name="toolName">The tool called.</param>
        /// <param name="call">Its arguments.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, or null when no employee is offered to the caller under that name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the text is missing, or the employee takes no questions.</exception>
        public async Task<AgentTask?> CallAsync(AuthContext caller, string toolName, EmployeeToolCall call, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(call);
            if (String.IsNullOrEmpty(toolName) || !IsPerson(caller)) return null;
            List<EmployeeToolOffer> offers = await ListForAsync(caller, token).ConfigureAwait(false);
            EmployeeToolOffer? offer = offers.FirstOrDefault(o => String.Equals(o.ToolName, toolName, StringComparison.Ordinal));
            if (offer == null) return null;
            Employee employee = (await _Database.Employees.ReadAsync(offer.EmployeeId, token).ConfigureAwait(false))!;
            if (String.IsNullOrWhiteSpace(call.Text)) throw new ArgumentException("text is required: what you ask " + employee.Name + ".");
            bool remote = employee.RuntimeKind == EmployeeRuntimeKindEnum.Remote;
            if (!remote && !employee.HasOffice && !employee.Duties.Contains(DutyEnum.Manage))
                throw new ArgumentException(employee.Name + " runs no turns of its own, so it cannot answer a question. Dispatch a mission to it instead.");

            Lineage lineage = await _Lineages.OpenAsync(new LineageOpening
            {
                TenantId = employee.TenantId,
                RootKind = LineageRootKindEnum.Person,
                RootEmployeeId = employee.Id,
                UserIds = String.IsNullOrEmpty(caller.UserId) ? new List<string>() : new List<string> { caller.UserId }
            }, token).ConfigureAwait(false);
            string text = call.Text.Trim();
            string title = !String.IsNullOrWhiteSpace(call.Title) ? call.Title.Trim() : text.Split('\n')[0].Trim();
            AgentTask task = new AgentTask
            {
                TenantId = employee.TenantId,
                Kind = AgentTaskKindEnum.Question,
                CallerKind = AgentTaskCallerKindEnum.Person,
                CallerUserId = caller.UserId,
                ContextId = lineage.Id,
                Title = title.Length > 200 ? title.Substring(0, 200) : title,
                Instructions = text,
                Hop = 1,
                Depth = 1,
                EmployeeId = employee.Id,
                RevisionId = employee.CurrentRevisionId,
                LineageId = lineage.Id,
                Duty = remote ? employee.Duties.FirstOrDefault() : employee.Duties.Contains(DutyEnum.Manage) ? DutyEnum.Manage : DutyEnum.Converse,
                TriggerKind = WorkTriggerKindEnum.Person
            };
            await _Tasks.OpenAsync(task, employee, "Asked through tool " + toolName + ".", token).ConfigureAwait(false);

            DateTime until = DateTime.UtcNow.AddSeconds(_Settings.RemoteEmployees.ToolCallWaitSeconds);
            AgentTask current = task;
            while (!AgentTaskStates.IsFinal(current.State) && DateTime.UtcNow < until)
            {
                await Task.Delay(250, token).ConfigureAwait(false);
                current = await _Database.AgentTasks.ReadAsync(task.Id, token).ConfigureAwait(false) ?? current;
            }

            return current;
        }

        /// <summary>
        /// Why a tool name is not allowed, or null when it is.
        /// </summary>
        /// <param name="name">The name.</param>
        /// <returns>The problem or null.</returns>
        public string? CheckName(string? name)
        {
            if (String.IsNullOrEmpty(name) || !_Name.IsMatch(name)) return "A tool name is a lower case letter, then up to 63 lower case letters, digits and underscores.";
            if (name.StartsWith(ReservedPrefix, StringComparison.Ordinal)) return "A tool name never begins " + ReservedPrefix + ".";
            if (IsServerTool != null && IsServerTool(name)) return "The Admiral has a tool named " + name + ".";
            return null;
        }

        /// <summary>
        /// The default tool name of an employee: employee_ and its handle, in lower case with underscores.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static string DefaultName(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            string handle = (employee.Handle ?? EmployeeHandles.FromName(employee.Name)).ToLowerInvariant();
            string clean = Regex.Replace(handle, "[^a-z0-9]+", "_").Trim('_');
            string name = Prefix + (clean.Length == 0 ? employee.Id.ToLowerInvariant() : clean);
            return name.Length > 64 ? name.Substring(0, 64) : name;
        }

        #endregion

        #region Private-Methods

        private async Task<Employee> ReadVisibleAsync(AuthContext caller, string? employeeId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Employee? employee = String.IsNullOrWhiteSpace(employeeId) ? null
                : await EmployeeScopeLookup.ReadAsync(_Database, TenantOf(caller), employeeId.Trim(), caller.IsAdmin || caller.IsTenantAdmin ? null : caller.UserId, token).ConfigureAwait(false);
            if (employee == null) throw new KeyNotFoundException("Employee not found: " + employeeId + ".");
            return employee;
        }

        private async Task<Employee> ReadOwnAsync(AuthContext caller, string? employeeId, CancellationToken token)
        {
            Employee employee = await ReadVisibleAsync(caller, employeeId, token).ConfigureAwait(false);
            if (!IsPerson(caller)) throw new UnauthorizedAccessException("Offering an employee as a tool is a person's act.");
            if (!caller.IsAdmin && !caller.IsTenantAdmin && !String.Equals(employee.OwnerUserId, caller.UserId, StringComparison.Ordinal) && !String.Equals(employee.UserId, caller.UserId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("Only the owner of " + employee.Name + " or an admin may offer it as a tool.");
            if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired.");
            return employee;
        }

        private static bool Visible(AuthContext caller, Employee employee)
        {
            if (caller.IsAdmin || caller.IsTenantAdmin) return true;
            return EmployeeScopeLookup.Visible(employee, caller.UserId);
        }

        private static string DescriptionOf(EmployeeTool tool, Employee employee)
        {
            string what = tool.Description ?? employee.Description ?? ("Ask " + employee.Name + ", an employee with the duties " + String.Join(", ", employee.Duties) + ".");
            return what + " Give text: what you ask. The answer is the task's result; a long one returns the task to follow with get_agent_task.";
        }

        private static bool IsPerson(AuthContext caller)
        {
            return caller.IsAuthenticated && String.IsNullOrEmpty(caller.EmployeeId) && String.IsNullOrEmpty(caller.MissionId) && String.IsNullOrEmpty(caller.RunTokenId);
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion
    }
}
