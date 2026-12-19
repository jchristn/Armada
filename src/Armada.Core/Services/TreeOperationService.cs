namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Moves, retirements and restorations of employees (AG-3.3), each with a preview that changes nothing. A person may move
    /// any employee it may edit; an agent only within its own subtree, never itself or above itself. A move recomputes the
    /// authority of everyone who moves: an item passed down by a manager that is no longer above its holder is revoked, so
    /// authority can shrink and never grow. Retiring stops new work, closes the inbox, withdraws the Agent Card, moves the
    /// direct reports to the successor and keeps every record. Restoring is a person's act.
    /// </summary>
    public class TreeOperationService
    {
        #region Public-Members

        /// <summary>
        /// Withdraws the Agent Card of a retired employee: the directory's <see cref="AgentCardService"/> unless set. Null
        /// withdraws nothing.
        /// </summary>
        public IAgentCardWithdrawal? Cards { get; set; } = null;

        #endregion

        #region Private-Members

        private const int OpenItemLimit = 200;
        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service, which writes the tree.</param>
        /// <param name="settings">The Admiral's settings. A move checks the same Span and TreeDepth guards
        /// (<see cref="ArmadaSettings.Guards"/>) as a hire. Null uses the defaults.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or employees is null.</exception>
        public TreeOperationService(DatabaseDriver database, EmployeeService employees, ArmadaSettings? settings = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Settings = settings ?? new ArmadaSettings();
            Cards = new AgentCardService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What a move would do, without doing it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Move.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview, with its refusals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        public async Task<MovePreview> PreviewMoveAsync(AuthContext caller, string id, MoveRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            Employee employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            string tenantId = employee.TenantId!;
            MovePreview preview = new MovePreview { EmployeeId = employee.Id, EmployeeName = employee.Name, FromManagerId = employee.ParentEmployeeId };
            if (employee.ParentEmployeeId != null) preview.FromManagerName = (await _Database.Employees.ReadAsync(tenantId, employee.ParentEmployeeId, token).ConfigureAwait(false))?.Name;
            string? managerId = String.IsNullOrWhiteSpace(request.ManagerId) ? null : request.ManagerId.Trim();
            preview.ToManagerId = managerId;
            List<Employee> subtree = (await _Database.Employees.EnumerateSubtreeAsync(tenantId, employee.Id, token).ConfigureAwait(false)).Where(e => e.Status != EmployeeStatusEnum.Retired).ToList();
            preview.Moving = Math.Max(1, subtree.Count);
            Employee? manager = null;
            if (managerId != null)
            {
                manager = await _Database.Employees.ReadAsync(tenantId, managerId, token).ConfigureAwait(false);
                if (manager == null) preview.Refusals.Add(OrganizationWriteResults.Refusal("ManagerNotFound", "Employee " + managerId + " was not found in this tenant."));
                else
                {
                    preview.ToManagerName = manager.Name;
                    if (manager.Status == EmployeeStatusEnum.Retired) preview.Refusals.Add(OrganizationWriteResults.Refusal("ManagerRetired", manager.Name + " is retired. Name an active manager."));
                    if (subtree.Any(e => e.Id == manager.Id) || manager.Id == employee.Id) preview.Refusals.Add(OrganizationWriteResults.Refusal("Cycle", "The move would put " + employee.Name + " below itself. Choose a manager outside its own team."));
                    List<Employee> reports = await DirectReportsAsync(tenantId, manager.Id, token).ConfigureAwait(false);
                    GuardSettings limits = await new GuardPolicy(_Database, _Settings).EffectiveAsync(tenantId, manager.Id, null, token).ConfigureAwait(false);
                    GuardLimitSettings span = limits.Span;
                    if (span.Enabled && !String.Equals(employee.ParentEmployeeId, manager.Id, StringComparison.Ordinal) && reports.Count >= span.Limit)
                        preview.Refusals.Add(OrganizationWriteResults.Refusal("TooManyReports", manager.Name + " has " + reports.Count + " direct reports and the limit is " + span.Limit + " (the Span guard). Choose another manager."));
                    GuardLimitSettings depth = limits.TreeDepth;
                    if (depth.Enabled)
                    {
                        int deepest = (await _Database.Employees.EnumerateChainAsync(tenantId, manager.Id, token).ConfigureAwait(false)).Count + Height(employee.Id, subtree);
                        if (deepest > depth.Limit)
                            preview.Refusals.Add(OrganizationWriteResults.Refusal("TooDeep", "The move would put an employee " + deepest + " levels below the root executive and the limit is " + depth.Limit + " (the TreeDepth guard). Choose a manager higher up."));
                    }
                }
            }
            else if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                preview.Refusals.Add(OrganizationWriteResults.Refusal("PersonOnly", "Only a person may make an employee a root."));
            }

            if (String.Equals(employee.ParentEmployeeId, managerId, StringComparison.Ordinal) && request.OwnerUserId == null)
                preview.Refusals.Add(OrganizationWriteResults.Refusal("InvalidRequest", employee.Name + " already answers to " + (preview.ToManagerName ?? "its owner") + "."));
            await CheckAgentReachAsync(caller, employee, manager, preview.Refusals, token).ConfigureAwait(false);
            if (manager != null && preview.Refusals.Count == 0)
                preview.AuthorityLost = await AuthorityLostAsync(tenantId, employee, subtree, manager, token).ConfigureAwait(false);
            else if (managerId == null && preview.Refusals.Count == 0)
                preview.AuthorityLost = await AuthorityLostAsync(tenantId, employee, subtree, null, token).ConfigureAwait(false);
            return preview;
        }

        /// <summary>
        /// Move an employee, with everyone below it, and revoke the authority the move takes away.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Move.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What it did.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when the move is refused; Code names why.</exception>
        /// <exception cref="PersonOnlyException">Thrown when an executive would move and the caller is no person.</exception>
        public async Task<TreeOperationResult> MoveAsync(AuthContext caller, string id, MoveRequest request, CancellationToken token = default)
        {
            MovePreview preview = await PreviewMoveAsync(caller, id, request, token).ConfigureAwait(false);
            if (preview.Refusals.Count > 0) throw OrganizationWriteResults.Refused(preview.Refusals);
            EmployeeUpdateRequest update = new EmployeeUpdateRequest
            {
                ParentEmployeeId = preview.ToManagerId,
                ParentEmployeeIdPresent = true,
                OwnerUserId = preview.ToManagerId == null ? request.OwnerUserId : null,
                Reason = request.Reason
            };
            Employee moved = OrganizationWriteResults.Require(await _Employees.UpdateAsync(caller, id, update, null, token).ConfigureAwait(false));
            TreeOperationResult result = new TreeOperationResult { Kind = TreeOperationKindEnum.Move, Employee = moved };
            foreach (AuthorityChange change in preview.AuthorityLost)
            {
                if (await _Database.AuthorityItems.RevokeAsync(moved.TenantId!, change.ItemId, caller.UserId, DateTime.UtcNow, token).ConfigureAwait(false)) result.AuthorityRevoked.Add(change);
            }

            return result;
        }

        /// <summary>
        /// What retiring an employee would do, without doing it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Retirement, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview, with its refusals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        public async Task<RetirePreview> PreviewRetireAsync(AuthContext caller, string id, RetireRequest? request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Employee employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            string tenantId = employee.TenantId!;
            RetirePreview preview = new RetirePreview { EmployeeId = employee.Id, EmployeeName = employee.Name };
            if (employee.Status == EmployeeStatusEnum.Retired) preview.Refusals.Add(OrganizationWriteResults.Refusal("InvalidRequest", employee.Name + " is retired already."));
            if (employee.IsBuiltIn) preview.Refusals.Add(OrganizationWriteResults.Refusal("InvalidRequest", "A built-in employee cannot be retired. To stop using it, name another employee in your pipelines."));
            List<Employee> reports = await DirectReportsAsync(tenantId, employee.Id, token).ConfigureAwait(false);
            preview.DirectReports = reports.Select(Member).ToList();
            string? successorId = String.IsNullOrWhiteSpace(request?.SuccessorId) ? employee.ParentEmployeeId : request!.SuccessorId!.Trim();
            preview.SuccessorId = successorId;
            if (successorId != null)
            {
                Employee? successor = await _Database.Employees.ReadAsync(tenantId, successorId, token).ConfigureAwait(false);
                if (successor == null) preview.Refusals.Add(OrganizationWriteResults.Refusal("ManagerNotFound", "Employee " + successorId + " was not found in this tenant."));
                else
                {
                    preview.SuccessorName = successor.Name;
                    if (successor.Status == EmployeeStatusEnum.Retired) preview.Refusals.Add(OrganizationWriteResults.Refusal("ManagerRetired", successor.Name + " is retired. Name an active successor."));
                    if (successor.Id == employee.Id) preview.Refusals.Add(OrganizationWriteResults.Refusal("Cycle", "An employee cannot succeed itself."));
                }
            }
            else if (reports.Count > 0)
            {
                preview.Refusals.Add(OrganizationWriteResults.Refusal("SuccessorRequired", employee.Name + " has direct reports and nobody to take them. Name a successor."));
            }

            await CheckAgentReachAsync(caller, employee, null, preview.Refusals, token).ConfigureAwait(false);
            EnumerationResult<Mission> missions = await _Database.Missions.EnumerateAsync(tenantId, new EnumerationQuery { Employee = employee.Id, MaxResults = 1000 }, token).ConfigureAwait(false);
            foreach (Mission mission in missions.Objects.Where(m => m.EmployeeId == employee.Id && !MissionStateMachine.IsTerminal(m.Status)))
                preview.OpenWork.Add(new OpenWorkItem { Kind = "mission", Id = mission.Id, Title = mission.Title, Status = mission.Status.ToString() });
            foreach (EmployeeInboxItem item in await _Database.EmployeeInbox.EnumerateOpenByEmployeeAsync(tenantId, employee.Id, OpenItemLimit, token).ConfigureAwait(false))
                preview.OpenWork.Add(new OpenWorkItem { Kind = "inbox", Id = item.Id, Title = item.Kind.ToString(), Status = item.State.ToString() });
            EnumerationResult<StandingOrder> orders = await _Database.StandingOrders.EnumeratePageAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxLinkedIds }, new ScopedEnumerationFilter { RestrictTenant = true, TenantId = tenantId },
                new StandingOrderCriteria { EmployeeId = employee.Id }, token).ConfigureAwait(false);
            preview.StandingOrders = orders.Objects.Select(o => o.Id).ToList();
            foreach (AuthorityItem item in (await _Database.AuthorityItems.EnumerateHeldAsync(tenantId, employee.Id, token).ConfigureAwait(false)).Where(i => i.RevokedUtc == null))
                preview.Authority.Add(Change(item, employee, "It stops with " + employee.Name + "."));
            preview.SecretGrants = (await _Database.SecretGrants.ListByEmployeeAsync(tenantId, employee.Id, token).ConfigureAwait(false)).Select(g => g.Id).Take(CollectionLimits.MaxLinkedIds).ToList();
            return preview;
        }

        /// <summary>
        /// Retire an employee: no new work, its open inbox items closed with a notice, its Agent Card withdrawn, its direct
        /// reports moved to the successor, its authority revoked. Every record stays.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Retirement, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What it did.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee is not found.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when it is refused; Code names why.</exception>
        public async Task<TreeOperationResult> RetireAsync(AuthContext caller, string id, RetireRequest? request, CancellationToken token = default)
        {
            RetirePreview preview = await PreviewRetireAsync(caller, id, request, token).ConfigureAwait(false);
            if (preview.Refusals.Count > 0) throw OrganizationWriteResults.Refused(preview.Refusals);
            Employee retired = OrganizationWriteResults.Require(await _Employees.RetireAsync(caller, id, preview.SuccessorId, token).ConfigureAwait(false));
            TreeOperationResult result = new TreeOperationResult { Kind = TreeOperationKindEnum.Retire, Employee = retired, ReportsMoved = preview.DirectReports.Select(r => r.Id).ToList() };
            string tenantId = retired.TenantId!;

            // An open inbox item ends as Cancelled; its sender reads the outcome on the item, with the reason of the retirement.
            foreach (EmployeeInboxItem item in await _Database.EmployeeInbox.EnumerateOpenByEmployeeAsync(tenantId, retired.Id, OpenItemLimit, token).ConfigureAwait(false))
            {
                if (await _Database.EmployeeInbox.CompleteAsync(item.Id, InboxItemOutcomeEnum.Cancelled, token).ConfigureAwait(false)) result.InboxItemsClosed++;
            }

            foreach (AuthorityChange change in preview.Authority)
            {
                if (await _Database.AuthorityItems.RevokeAsync(tenantId, change.ItemId, caller.UserId, DateTime.UtcNow, token).ConfigureAwait(false)) result.AuthorityRevoked.Add(change);
            }

            // Bringing the employee back does not bring its secrets back: a person grants them again.
            foreach (SecretGrant grant in await _Database.SecretGrants.ListByEmployeeAsync(tenantId, retired.Id, token).ConfigureAwait(false))
                await _Database.SecretGrants.RevokeAsync(tenantId, grant.Id, caller.UserId, null, DateTime.UtcNow, token).ConfigureAwait(false);

            if (Cards != null) await Cards.WithdrawAsync(tenantId, retired.Id, request?.Reason, token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Bring a retired employee back. A signed-in person's act; counts against MaxEmployees like a hire.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="request">Restoration, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What it did.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant is at MaxEmployees.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when it is refused; Code names why.</exception>
        public async Task<TreeOperationResult> RestoreAsync(AuthContext caller, string id, RestoreRequest? request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            PersonProof.Require(caller, "restore a retired employee");
            Employee employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (employee.Status != EmployeeStatusEnum.Retired) throw new OrganizationRefusedException("NotRetired", employee.Name + " is not retired. Only a retired employee can be restored.");
            EmployeeWriteResult written = await _Employees.RestoreAsync(caller, id, request?.ManagerId, request?.OwnerUserId, token).ConfigureAwait(false);
            return new TreeOperationResult { Kind = TreeOperationKindEnum.Restore, Employee = OrganizationWriteResults.Require(written) };
        }

        #endregion

        #region Private-Methods

        private async Task<Employee> ReadAsync(AuthContext caller, string id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("An employee id is required.");
            return await _Employees.ReadAsync(caller, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Employee not found: " + id + ". List the employees to see their names and ids.");
        }

        // Levels from the employee down to the deepest of its active reports: 0 for an employee with none.
        private static int Height(string id, List<Employee> subtree)
        {
            int height = 0;
            foreach (Employee report in subtree.Where(e => String.Equals(e.ParentEmployeeId, id, StringComparison.Ordinal)))
                height = Math.Max(height, 1 + Height(report.Id, subtree));
            return height;
        }

        private async Task<List<Employee>> DirectReportsAsync(string tenantId, string managerId, CancellationToken token)
        {
            List<Employee> subtree = await _Database.Employees.EnumerateSubtreeAsync(tenantId, managerId, token).ConfigureAwait(false);
            return subtree.Where(e => e.ParentEmployeeId == managerId && e.Status != EmployeeStatusEnum.Retired).ToList();
        }

        // An agent acts only below itself: the employee, and the manager it moves to, must stand in its subtree.
        private async Task CheckAgentReachAsync(AuthContext caller, Employee employee, Employee? manager, List<OrganizationRefusal> refusals, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return;
            string self = caller.EmployeeId!;
            if (employee.Id == self)
            {
                refusals.Add(OrganizationWriteResults.Refusal("Forbidden", "An employee cannot move or retire itself."));
                return;
            }

            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            if (!chain.Any(e => e.Id == self)) refusals.Add(OrganizationWriteResults.Refusal("Forbidden", employee.Name + " is not below you. Ask your manager."));
            if (manager == null || manager.Id == self) return;
            List<Employee> managerChain = await _Database.Employees.EnumerateChainAsync(employee.TenantId!, manager.Id, token).ConfigureAwait(false);
            if (!managerChain.Any(e => e.Id == self)) refusals.Add(OrganizationWriteResults.Refusal("Forbidden", manager.Name + " is not in your team. You may move employees only within it."));
        }

        // An item passed down by a manager survives a move only while that manager still stands above its holder.
        private async Task<List<AuthorityChange>> AuthorityLostAsync(string tenantId, Employee root, List<Employee> subtree, Employee? manager, CancellationToken token)
        {
            HashSet<string> newAbove = new HashSet<string>(StringComparer.Ordinal);
            if (manager != null)
            {
                foreach (Employee e in await _Database.Employees.EnumerateChainAsync(tenantId, manager.Id, token).ConfigureAwait(false)) newAbove.Add(e.Id);
                newAbove.Add(manager.Id);
            }

            Dictionary<string, Employee> moving = subtree.ToDictionary(e => e.Id, StringComparer.Ordinal);
            moving[root.Id] = root;
            List<AuthorityChange> lost = new List<AuthorityChange>();
            foreach (Employee holder in moving.Values)
            {
                HashSet<string> above = new HashSet<string>(newAbove, StringComparer.Ordinal);
                Employee at = holder;
                while (at.Id != root.Id && at.ParentEmployeeId != null && moving.TryGetValue(at.ParentEmployeeId, out Employee? parent))
                {
                    above.Add(parent.Id);
                    at = parent;
                }

                foreach (AuthorityItem item in await _Database.AuthorityItems.EnumerateHeldAsync(tenantId, holder.Id, token).ConfigureAwait(false))
                {
                    if (item.RevokedUtc != null || String.IsNullOrEmpty(item.GrantedByEmployeeId)) continue;
                    if (!above.Contains(item.GrantedByEmployeeId!)) lost.Add(Change(item, holder, "It was passed down by an employee that would no longer stand above " + holder.Name + "."));
                }
            }

            return lost;
        }

        private static AuthorityChange Change(AuthorityItem item, Employee holder, string reason)
        {
            return new AuthorityChange { ItemId = item.Id, EmployeeId = holder.Id, EmployeeName = holder.Name, Kind = item.Kind, Reason = reason };
        }

        private static OrganizationMember Member(Employee employee)
        {
            return new OrganizationMember { Id = employee.Id, Name = employee.Name, Title = employee.Title };
        }

        #endregion
    }
}
