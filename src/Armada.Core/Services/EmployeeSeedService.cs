namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Gives each tenant its built-in organization (AG-1.8): one executive named Ask Armada, the built-in employees below
    /// it, and below it as well whatever the upgrade made from employees. It only adds what is missing, so it runs at every
    /// start and after a tenant is created. Where a person put an employee, and what they changed on it, stays.
    /// Thread-safe.
    /// </summary>
    public class EmployeeSeedService
    {
        #region Public-Members

        /// <summary>
        /// Name of the built-in executive.
        /// </summary>
        public const string ExecutiveName = "Ask Armada";

        /// <summary>
        /// Prompt template of the built-in executive, and the text every executive's turns start with.
        /// </summary>
        public const string ExecutiveTemplateName = "executive.system";

        /// <summary>
        /// The built-in employees that report to the executive, in the order they are created.
        /// </summary>
        public static IReadOnlyList<BuiltInEmployee> Staff { get; } = new List<BuiltInEmployee>
        {
            new BuiltInEmployee(DutyEnum.Build, "Standard mission executor -- writes code, makes changes, commits work."),
            new BuiltInEmployee(DutyEnum.Plan, "Plans voyages and decomposes work into right-sized missions."),
            new BuiltInEmployee(DutyEnum.Specify, "Shapes the whole product picture, clarifies user outcomes, and turns dispatched work into durable requirements."),
            new BuiltInEmployee(DutyEnum.ReviewUsability, "Improves usability, edge-case experience, and consistency with the surrounding product."),
            new BuiltInEmployee(DutyEnum.Judge, "Reviews completed mission diffs for correctness and completeness."),
            new BuiltInEmployee(DutyEnum.Test, "Writes and updates tests for mission changes."),
            new BuiltInEmployee(DutyEnum.Lint, "Evaluates changed code and documentation for style and correctness, corrects clear in-scope violations, and reports findings."),
            new BuiltInEmployee(DutyEnum.Record, "Reviews the voyage conversation and distills durable memories (episodic/semantic/procedural) into the vessel model context, the Armada memory store, and external memory facilities.")
        }.AsReadOnly();

        #endregion

        #region Private-Members

        private const string _Reason = "Built in.";
        private const int _MaxNames = 100;
        private readonly string _Header = "[EmployeeSeedService] ";
        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _Gate = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service, which does every write.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeSeedService(DatabaseDriver database, EmployeeService employees, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Seed every tenant.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Employees created or placed.</returns>
        public async Task<int> SeedAsync(CancellationToken token = default)
        {
            int written = 0;
            foreach (TenantMetadata tenant in await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false))
                written += await SeedTenantAsync(tenant.Id, token).ConfigureAwait(false);
            return written;
        }

        /// <summary>
        /// Seed one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Employees created or placed; 0 when nothing was missing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the tenant id is missing.</exception>
        public async Task<int> SeedTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            await _Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await SeedLockedAsync(tenantId, token).ConfigureAwait(false);
            }
            finally
            {
                _Gate.Release();
            }
        }

        #endregion

        #region Private-Methods

        private async Task<int> SeedLockedAsync(string tenantId, CancellationToken token)
        {
            ScopedEnumerationFilter tenant = ScopedEnumerationFilter.ForTenant(tenantId);
            List<Employee> builtIn = await _Database.Employees.EnumerateAsync(tenant, new EmployeeCriteria { IsBuiltIn = true }, token).ConfigureAwait(false);
            int written = 0;

            Employee? executive = builtIn.Where(e => e.HasOffice).OrderBy(e => e.CreatedUtc).FirstOrDefault();
            if (executive == null)
            {
                executive = await CreateAsync(new Employee(ExecutiveName, ExecutiveTemplateName)
                {
                    TenantId = tenantId,
                    Description = "The built-in executive. The built-in employees report to it.",
                    HasOffice = true
                }, token).ConfigureAwait(false);
                if (executive == null) return written;
                written++;
            }

            await _Database.Conversations.AssignExecutiveAsync(tenantId, executive.Id, token).ConfigureAwait(false);

            foreach (BuiltInEmployee member in Staff)
            {
                // Found by name as well, because a person may have given a built-in employee other duties.
                if (builtIn.Any(e => !e.HasOffice && (e.Duties.Contains(member.Duty) || LegacyPersonaDuties.Matches(e.Name, member.Name)))) continue;
                Employee? created = await CreateAsync(new Employee(member.Name, member.PromptTemplateName)
                {
                    TenantId = tenantId,
                    Description = member.Description,
                    Duties = new List<DutyEnum> { member.Duty },
                    ParentEmployeeId = executive.Id,
                    Shared = true
                }, token).ConfigureAwait(false);
                if (created != null) written++;
            }

            List<Employee> roots = await _Database.Employees.EnumerateAsync(tenant, new EmployeeCriteria { RootsOnly = true }, token).ConfigureAwait(false);
            int refused = 0;
            string? why = null;
            foreach (Employee root in roots)
            {
                if (String.Equals(root.Id, executive.Id, StringComparison.Ordinal) || !await IsUnplacedAsync(root, token).ConfigureAwait(false)) continue;
                EmployeeWriteResult result = await _Employees.AdoptAsync(root.Id, executive.Id, token).ConfigureAwait(false);
                if (result.Status == EmployeeWriteStatusEnum.Ok)
                {
                    written++;
                    continue;
                }

                refused++;
                why = result.Message;
            }

            if (refused > 0) _Logging.Warn(_Header + refused + " employees of tenant " + tenantId + " keep no manager, because they could not be placed under " + executive.Name + ": " + why);
            if (written > 0) _Logging.Info(_Header + "created or placed " + written + " employees in tenant " + tenantId);
            return written;
        }

        // Built in, or made from an employee by the upgrade, and not made a root by a person since: that names an owner.
        private async Task<bool> IsUnplacedAsync(Employee root, CancellationToken token)
        {
            if (root.IsBuiltIn) return true;
            if (root.OwnerUserId != null && root.ChangeNumber > 0) return false;
            EmployeeRevision? first = await _Database.EmployeeRevisions.ReadByNumberAsync(root.TenantId!, root.Id, 1, token).ConfigureAwait(false);
            return first != null && first.Origin == EmployeeRevisionOriginEnum.Upgrade;
        }

        // Creates the employee under its name, or under "Name (built-in)" when someone else's employee has the name. Null
        // when another Admiral created it in the meantime or the write was refused.
        private async Task<Employee?> CreateAsync(Employee employee, CancellationToken token)
        {
            string name = employee.Name;
            for (int i = 0; i < _MaxNames; i++)
            {
                if (i > 0) employee.Name = name + (i == 1 ? " (built-in)" : " (built-in " + i + ")");
                try
                {
                    EmployeeWriteResult result = await _Employees.CreateBuiltInAsync(employee, _Reason, token).ConfigureAwait(false);
                    if (result.Status == EmployeeWriteStatusEnum.Ok) return result.Employee;
                    _Logging.Warn(_Header + "could not create built-in employee " + employee.Name + " in tenant " + employee.TenantId + ": " + result.Message);
                    return null;
                }
                catch (DuplicateEntityException)
                {
                    Employee? holder = await _Database.Employees.ReadByNameAsync(employee.TenantId!, employee.Name, token).ConfigureAwait(false);
                    if (holder != null && holder.IsBuiltIn && holder.HasOffice == employee.HasOffice) return employee.HasOffice ? holder : null;
                }
            }

            _Logging.Warn(_Header + "no free name for built-in employee " + name + " in tenant " + employee.TenantId);
            return null;
        }

        #endregion
    }
}
