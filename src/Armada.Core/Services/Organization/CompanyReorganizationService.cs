namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Moves a 2.0 tenant that has the built-in organization of before (Ask Armada with the built-in employees below it) into
    /// the company structure, in place: the built-in employees keep their ids, prompts, captain priorities, ladders, limits
    /// and history and take their new names, the managers are added, and everyone moves under its manager. A person decides:
    /// once per tenant Armada asks in Needs You, approving applies it, declining is remembered and never asked again. A person
    /// can also preview and apply it from the CLI, the API or the Organization page. Thread-safe.
    /// </summary>
    public sealed class CompanyReorganizationService
    {
        #region Public-Members

        /// <summary>
        /// The tool that applies the reorganization, and that the Needs You item proposes.
        /// </summary>
        public const string AdoptTool = "adopt_company_structure";

        /// <summary>
        /// What the Needs You item is called.
        /// </summary>
        public const string ProposalSummary = "Reorganize into the company structure";

        #endregion

        #region Private-Members

        private const string _Act = "reorganize into the company structure";
        private const string _DefaultReason = "Reorganized into the company structure.";
        private readonly string _Header = "[CompanyReorganizationService] ";
        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly IFreezeGate _Freezes;
        private readonly LoggingModule? _Logging;
        private static readonly SemaphoreSlim _Gate = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service, which does every write.</param>
        /// <param name="freezes">Freeze gate, or null to read the stored freezes.</param>
        /// <param name="logging">Logging module, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database or the employee service is null.</exception>
        public CompanyReorganizationService(DatabaseDriver database, EmployeeService employees, IFreezeGate? freezes = null, LoggingModule? logging = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Freezes = freezes ?? new FreezeGate(database);
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Say what reorganizing the caller's tenant would change. Changes nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan, with the Needs You item that asks about it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public Task<CompanyReorganizationPlan> PreviewAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return PlanAsync(TenantOf(caller), token);
        }

        /// <summary>
        /// Reorganize the caller's tenant into the company structure, or with DryRun say what that would change. A signed-in
        /// person's act: a run of an employee is refused. A freeze on the tenant or the server refuses it; an employee under a
        /// freeze of its own keeps its name and place, and its step says why. A built-in employee a person renamed keeps that
        /// name and is still placed. An open Needs You item about it is closed.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Request, or null for an apply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan, with what became of each step after an apply.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        /// <exception cref="InvalidOperationException">Thrown when a freeze holds the tenant or the server.</exception>
        public async Task<CompanyReorganizationPlan> AdoptAsync(AuthContext caller, CompanyReorganizationRequest? request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            request ??= new CompanyReorganizationRequest();
            string tenantId = TenantOf(caller);
            if (request.DryRun) return await PlanAsync(tenantId, token).ConfigureAwait(false);
            PersonProof.Require(caller, _Act);
            FreezeHold? hold = await _Freezes.FindHoldAsync(tenantId, null, null, token).ConfigureAwait(false);
            if (hold != null) throw new InvalidOperationException(FrozenText(hold));

            await _Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                CompanyReorganizationPlan plan = await PlanAsync(tenantId, token).ConfigureAwait(false);
                await ApplyAsync(caller, plan, String.IsNullOrWhiteSpace(request.Reason) ? _DefaultReason : request.Reason.Trim(), token).ConfigureAwait(false);
                plan.Applied = true;
                await CloseOpenProposalsAsync(tenantId, caller, token).ConfigureAwait(false);
                _Logging?.Info(_Header + "tenant " + tenantId + " reorganized into the company structure by " + (caller.UserId ?? "a person") + ": "
                    + plan.Steps.Count(s => s.Done) + " steps done, " + plan.Steps.Count(s => s.Error != null) + " not");
                return plan;
            }
            finally
            {
                _Gate.Release();
            }
        }

        /// <summary>
        /// Why a caller may not approve the Needs You item right now, decided before the answer is stored: an approval that
        /// could not be carried out would use up the one item. The item keeps waiting.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="caller">Who approves.</param>
        /// <param name="proposal">Proposal; one of another tool is never refused here.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal, or null when the approval may go ahead.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<ActRefusal?> CheckApprovalAsync(DatabaseDriver database, AuthContext caller, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(proposal);
            if (!String.Equals(proposal.ToolName, AdoptTool, StringComparison.Ordinal)) return null;
            try
            {
                PersonProof.Require(caller, _Act);
            }
            catch (PersonOnlyException ex)
            {
                return new ActRefusal(ex.Code, ex.Message);
            }

            FreezeHold? hold = await new FreezeGate(database).FindHoldAsync(proposal.TenantId ?? TenantOf(caller), null, null, token).ConfigureAwait(false);
            return hold == null ? null : new ActRefusal(ActRefusal.Frozen, FrozenText(hold));
        }

        /// <summary>
        /// Ask once in every tenant that has the built-in organization of before: one Needs You item, "Reorganize into the
        /// company structure", that lists what changes. A tenant that answered, whatever the answer, is not asked again.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Items raised.</returns>
        public async Task<int> ProposeAsync(CancellationToken token = default)
        {
            int raised = 0;
            foreach (TenantMetadata tenant in await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (await ProposeTenantAsync(tenant.Id, token).ConfigureAwait(false) != null) raised++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging?.Warn(_Header + "could not ask tenant " + tenant.Id + " about the company structure: " + ex.Message);
                }
            }

            return raised;
        }

        /// <summary>
        /// Ask one tenant, as <see cref="ProposeAsync"/> does.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item raised, or null when the tenant has the company structure or was asked before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the tenant id is missing.</exception>
        public async Task<Proposal?> ProposeTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            await _Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                CompanyReorganizationPlan plan = await PlanAsync(tenantId, token).ConfigureAwait(false);
                // An approval that failed, or an item that lapsed, is no answer: only those are raised again.
                bool answered = plan.ProposalId != null && plan.ProposalStatus != ProposalStatusEnum.Failed && plan.ProposalStatus != ProposalStatusEnum.Expired;
                if (plan.InPlace || answered) return null;
                List<Employee> builtIn = await BuiltInAsync(tenantId, token).ConfigureAwait(false);
                Employee? executive = CompanyStructure.FindHolder(CompanyStructure.Find(CompanyStructure.CeoKey)!, builtIn);
                if (executive == null) return null;
                Proposal proposal = new Proposal
                {
                    TenantId = tenantId,
                    ExecutiveId = executive.Id,
                    ToolName = AdoptTool,
                    ArgumentsText = "{}",
                    SummaryText = ProposalSummary,
                    ReasonText = "Armada 2.0 organizes the built-in employees as a company: a CEO, VP Engineering with an Engineering Manager, and VP Product. "
                        + "Approving changes this, in place (ids, prompts, captain priorities, ladders, limits and history stay):\n" + plan.Describe()
                        + "\nOld names keep working. Deny to keep the organization as it is; Armada will not ask again.",
                    Source = ProposalSourceEnum.Captain,
                    Status = ProposalStatusEnum.Pending,
                    Reason = AuthorityReasonEnum.NotGranted
                };
                Proposal stored = await _Database.Proposals.CreateAsync(proposal, token).ConfigureAwait(false);
                _Logging?.Info(_Header + "asked tenant " + tenantId + " to reorganize into the company structure (" + stored.Id + ")");
                return stored;
            }
            finally
            {
                _Gate.Release();
            }
        }

        /// <summary>
        /// The plan for a tenant, with the Needs You item that asked about it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan. No steps when the tenant has no executive yet (the seeding gives it the whole structure).</returns>
        /// <exception cref="ArgumentNullException">Thrown when the tenant id is missing.</exception>
        public async Task<CompanyReorganizationPlan> PlanAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<Employee> all = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false);
            CompanyReorganizationPlan plan = Plan(tenantId, all);
            Proposal? asked = (await _Database.Proposals.EnumerateAsync(new ProposalQuery { TenantId = tenantId, ToolName = AdoptTool, MaxResults = 10 }, token).ConfigureAwait(false))
                .Objects.OrderByDescending(p => p.Status == ProposalStatusEnum.Pending).ThenByDescending(p => p.CreatedUtc).FirstOrDefault();
            plan.ProposalId = asked?.Id;
            plan.ProposalStatus = asked?.Status;
            return plan;
        }

        /// <summary>
        /// The steps that move a tenant's employees into the company structure.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employees">Every employee of the tenant.</param>
        /// <returns>The plan, without its Needs You item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public static CompanyReorganizationPlan Plan(string tenantId, IReadOnlyCollection<Employee> employees)
        {
            ArgumentNullException.ThrowIfNull(employees);
            CompanyReorganizationPlan plan = new CompanyReorganizationPlan { TenantId = tenantId };
            List<Employee> builtIn = employees.Where(e => e.IsBuiltIn).ToList();
            CompanyRole ceo = CompanyStructure.Find(CompanyStructure.CeoKey)!;
            Employee? executive = CompanyStructure.FindHolder(ceo, builtIn);
            if (executive == null) return plan;

            // The name each role's holder has after the apply, and its id when it exists; a retired holder hands its reports up.
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string?> ids = new Dictionary<string, string?>(StringComparer.Ordinal);
            HashSet<string> retired = new HashSet<string>(StringComparer.Ordinal);
            foreach (CompanyRole role in CompanyStructure.Roles)
            {
                Employee? holder = role.IsExecutive ? executive : CompanyStructure.FindHolder(role, builtIn);
                string? managerKey = ManagerOf(role, retired);
                string? managerName = managerKey == null ? null : names[managerKey];
                if (holder == null)
                {
                    plan.Steps.Add(new CompanyReorganizationStep { Kind = CompanyReorganizationStepKindEnum.Hire, RoleKey = role.Key, EmployeeName = role.Name, ManagerName = managerName });
                    names[role.Key] = role.Name;
                    ids[role.Key] = null;
                    continue;
                }

                if (holder.Status == EmployeeStatusEnum.Retired)
                {
                    retired.Add(role.Key);
                    continue;
                }

                names[role.Key] = holder.Name;
                ids[role.Key] = holder.Id;
                bool moves = managerKey != null && (ids[managerKey] == null || !String.Equals(holder.ParentEmployeeId, ids[managerKey], StringComparison.Ordinal));
                CompanyReorganizationStep step = new CompanyReorganizationStep { RoleKey = role.Key, EmployeeId = holder.Id, EmployeeName = holder.Name, ManagerName = managerName };
                if (!String.Equals(holder.Name, role.Name, StringComparison.Ordinal))
                {
                    string? keep = !LegacyPersonaDuties.Matches(holder.Name, role.PreviousName ?? role.Name) && !String.Equals(holder.Name, role.PreviousName, StringComparison.OrdinalIgnoreCase)
                        ? "a person renamed it"
                        : employees.Any(e => e.Id != holder.Id && String.Equals(e.Name, role.Name, StringComparison.OrdinalIgnoreCase)) ? "another employee is called " + role.Name : null;
                    if (keep == null)
                    {
                        step.Kind = CompanyReorganizationStepKindEnum.Rename;
                        step.NewName = role.Name;
                        names[role.Key] = role.Name;
                    }
                    else
                    {
                        step.Kind = CompanyReorganizationStepKindEnum.KeepName;
                        step.Note = keep;
                    }
                }
                else if (!moves)
                {
                    continue;
                }

                if (!moves) step.ManagerName = null;
                plan.Steps.Add(step);
            }

            return plan;
        }

        #endregion

        #region Private-Methods

        private static string FrozenText(FreezeHold hold)
        {
            return "A freeze holds this tenant (" + hold.FreezeId + (String.IsNullOrWhiteSpace(hold.Reason) ? "" : ": " + hold.Reason) + "). Release it, then reorganize.";
        }

        private static string? ManagerOf(CompanyRole role, HashSet<string> retired)
        {
            string? key = role.ManagerKey;
            while (key != null && retired.Contains(key)) key = CompanyStructure.Find(key)?.ManagerKey;
            return key;
        }

        private async Task ApplyAsync(AuthContext caller, CompanyReorganizationPlan plan, string reason, CancellationToken token)
        {
            Dictionary<string, string> idsByName = (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(plan.TenantId), null, token).ConfigureAwait(false))
                .GroupBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);
            EmployeeChangeNote note = new EmployeeChangeNote { Reason = reason };
            foreach (CompanyReorganizationStep step in plan.Steps)
            {
                token.ThrowIfCancellationRequested();
                CompanyRole role = CompanyStructure.Find(step.RoleKey)!;
                string? managerId = step.ManagerName != null && idsByName.TryGetValue(step.ManagerName, out string? found) ? found : null;
                if (step.ManagerName != null && managerId == null)
                {
                    step.Error = "Its manager " + step.ManagerName + " is not there.";
                    continue;
                }

                if (step.Kind == CompanyReorganizationStepKindEnum.Hire)
                {
                    await HireAsync(plan.TenantId, role, step, managerId, reason, idsByName, token).ConfigureAwait(false);
                    continue;
                }

                FreezeHold? hold = await _Freezes.FindHoldAsync(plan.TenantId, step.EmployeeId, null, token).ConfigureAwait(false);
                if (hold != null)
                {
                    step.Error = "A freeze holds " + step.EmployeeName + " (" + hold.FreezeId + "), so it keeps its name and place.";
                    continue;
                }

                try
                {
                    // The name and the texts first, on the reorganization's own behalf: nothing else renames a built-in employee.
                    if (step.Kind != CompanyReorganizationStepKindEnum.KeepName)
                    {
                        EmployeeWriteResult renamed = await _Employees.ReshapeBuiltInAsync(step.EmployeeId!, role, null, caller, reason, token).ConfigureAwait(false);
                        if (renamed.Status != EmployeeWriteStatusEnum.Ok)
                        {
                            step.Error = renamed.Message;
                            continue;
                        }

                        idsByName[role.Name] = step.EmployeeId!;
                    }

                    if (managerId != null)
                    {
                        EmployeeUpdateRequest move = new EmployeeUpdateRequest { ParentEmployeeId = managerId, ParentEmployeeIdPresent = true };
                        EmployeeWriteResult moved = await _Employees.UpdateAsync(caller, step.EmployeeId!, move, note, token).ConfigureAwait(false);
                        if (moved.Status != EmployeeWriteStatusEnum.Ok)
                        {
                            step.Error = moved.Message;
                            continue;
                        }
                    }

                    step.Done = true;
                }
                catch (DuplicateEntityException)
                {
                    step.Error = "Another employee is called " + role.Name + " now.";
                }
            }
        }

        private async Task HireAsync(string tenantId, CompanyRole role, CompanyReorganizationStep step, string? managerId, string reason, Dictionary<string, string> idsByName, CancellationToken token)
        {
            Employee employee = new Employee(role.Name, role.PromptTemplateName)
            {
                TenantId = tenantId,
                Title = role.Title,
                Description = role.Description,
                Duties = role.Duties.ToList(),
                ParentEmployeeId = managerId,
                Shared = true
            };
            try
            {
                EmployeeWriteResult result = await _Employees.CreateBuiltInAsync(employee, reason, token).ConfigureAwait(false);
                if (result.Status != EmployeeWriteStatusEnum.Ok)
                {
                    step.Error = result.Message;
                    return;
                }

                step.Done = true;
                step.EmployeeId = result.Employee!.Id;
                idsByName[role.Name] = result.Employee.Id;
            }
            catch (DuplicateEntityException)
            {
                step.Error = "Another employee is called " + role.Name + ", so it was not added.";
            }
        }

        // An item still open when a person applied it by hand has nothing left to ask.
        private async Task CloseOpenProposalsAsync(string tenantId, AuthContext caller, CancellationToken token)
        {
            ProposalQuery open = new ProposalQuery { TenantId = tenantId, ToolName = AdoptTool, Status = ProposalStatusEnum.Pending, MaxResults = 10 };
            foreach (Proposal pending in (await _Database.Proposals.EnumerateAsync(open, token).ConfigureAwait(false)).Objects)
            {
                ProposalAnswer answer = new ProposalAnswer { UserId = caller.UserId, Reason = "Applied from outside Needs You." };
                await _Database.Proposals.TryAnswerAsync(tenantId, pending.Id, ProposalStatusEnum.Stale, answer, token).ConfigureAwait(false);
            }
        }

        private async Task<List<Employee>> BuiltInAsync(string tenantId, CancellationToken token)
        {
            return await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { IsBuiltIn = true }, token).ConfigureAwait(false);
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion
    }
}
