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
    using Armada.Core.Services.Organization;

    /// <summary>
    /// Gives each tenant its built-in organization, the company structure of <see cref="CompanyStructure"/>: a CEO that people
    /// talk to, the VPs and the Engineering Manager, and the built-in employees below them. A new tenant, and one that comes
    /// from 1.x (its built-in personas are renamed and placed in place), gets the whole structure. A 2.0 tenant that has not
    /// adopted it keeps its shape and is asked once (<see cref="CompanyReorganizationService"/>). Whatever the upgrade made
    /// from other personas goes below the CEO. It only adds what is missing, so it runs at every start and after a tenant is
    /// created. Where a person put an employee, and what they changed on it, stays. Thread-safe.
    /// </summary>
    public class EmployeeSeedService
    {
        #region Public-Members

        /// <summary>
        /// Name of the built-in executive.
        /// </summary>
        public const string ExecutiveName = BuiltInEmployeeNames.Ceo;

        /// <summary>
        /// Prompt template of the built-in executive, and the text every executive's turns start with.
        /// </summary>
        public const string ExecutiveTemplateName = "executive.system";

        /// <summary>
        /// The built-in employees that hold a duty, in the order they are created.
        /// </summary>
        public static IReadOnlyList<BuiltInEmployee> Staff { get; } = CompanyStructure.Roles.Where(r => r.StaffDuty.HasValue)
            .Select(r => new BuiltInEmployee(r.StaffDuty!.Value, r.Description) { Title = r.Title }).ToList().AsReadOnly();

        #endregion

        #region Private-Members

        private const string _Reason = "Built in.";
        private const string _CompanyReason = "Placed in the company structure by the upgrade to 2.0.";
        private const string _DutyReason = "Given a duty that is new in this release.";
        private const int _MaxNames = 100;
        private const int _RevisionPageSize = 100;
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

            CompanyRole ceo = CompanyStructure.Find(CompanyStructure.CeoKey)!;
            Employee? executive = CompanyStructure.FindHolder(ceo, builtIn);
            // No executive yet: a new tenant, or one the upgrade from 1.x just made. Either gets the whole company structure.
            bool fresh = executive == null;
            if (executive == null)
            {
                executive = await CreateAsync(New(ceo, tenantId, null), token).ConfigureAwait(false);
                if (executive == null) return written;
                written++;
            }

            await _Database.Conversations.AssignExecutiveAsync(tenantId, executive.Id, token).ConfigureAwait(false);

            bool company = fresh || CompanyStructure.IsAdopted(builtIn) || await WasMadeForCompanyAsync(executive, token).ConfigureAwait(false);
            Dictionary<string, Employee> holders = new Dictionary<string, Employee>(StringComparer.Ordinal) { [ceo.Key] = executive };
            foreach (CompanyRole role in CompanyStructure.Roles.Where(r => !r.IsExecutive))
            {
                Employee? holder = CompanyStructure.FindHolder(role, builtIn);
                // Before a tenant adopts the company structure its built-in employees report to the executive, as in 2.0.
                string managerId = company && role.ManagerKey != null && holders.TryGetValue(role.ManagerKey, out Employee? manager) ? manager.Id : executive.Id;
                if (holder == null)
                {
                    if (role.AddedByCompanyStructure && !company) continue;
                    Employee? created = await CreateAsync(New(role, tenantId, managerId), token).ConfigureAwait(false);
                    if (created == null) continue;
                    holders[role.Key] = created;
                    written++;
                    continue;
                }

                holders[role.Key] = holder;
                // A manager whose description Armada wrote takes the present one; a description a person wrote stays.
                if (role.IsManager && role.WasDescribedAs(holder.Description)
                    && String.Equals(holder.Name, role.Name, StringComparison.Ordinal))
                {
                    EmployeeWriteResult described = await _Employees.ReshapeBuiltInAsync(holder.Id, role, null, null, _CompanyReason, token).ConfigureAwait(false);
                    if (described.Status == EmployeeWriteStatusEnum.Ok) written++;
                }

                foreach (DutyEnum duty in role.Duties)
                    if (await GiveDutyOnceAsync(holder, role, duty, token).ConfigureAwait(false)) written++;

                if (holder.ParentEmployeeId != null && !fresh) continue;
                // A built-in persona of 1.x takes its new name in place, unless someone else's employee has that name already.
                bool rename = fresh && !String.Equals(holder.Name, role.Name, StringComparison.Ordinal) && LegacyPersonaDuties.Matches(holder.Name, role.PreviousName ?? role.Name);
                if (rename && await _Database.Employees.ReadByNameAsync(tenantId, role.Name, token).ConfigureAwait(false) != null) rename = false;
                if (!rename && holder.ParentEmployeeId != null) continue;
                EmployeeWriteResult placed = await _Employees.ReshapeBuiltInAsync(holder.Id, rename ? role : null, holder.ParentEmployeeId == null ? managerId : null, null, _CompanyReason, token).ConfigureAwait(false);
                if (placed.Status == EmployeeWriteStatusEnum.Ok) written++;
                else _Logging.Warn(_Header + "could not place built-in employee " + holder.Name + " in tenant " + tenantId + ": " + placed.Message);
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

        // A duty a staff role got after its employee was made (Document for the Technical Writer) is given once: a revision that
        // ever held it means a person took it away since. The role's own duty is not given back, as before.
        private async Task<bool> GiveDutyOnceAsync(Employee holder, CompanyRole role, DutyEnum duty, CancellationToken token)
        {
            if (role.IsManager || duty == role.StaffDuty || holder.Status == EmployeeStatusEnum.Retired || holder.Duties.Contains(duty)) return false;
            EnumerationQuery query = new EnumerationQuery(_RevisionPageSize);
            EnumerationResult<EmployeeRevision> page;
            do
            {
                page = await _Database.EmployeeRevisions.EnumerateAsync(holder.TenantId!, holder.Id, query, token).ConfigureAwait(false);
                if (page.Objects.Any(r => r.Definition.Duties.Contains(duty))) return false;
            }
            while (query.MoveNext(page));

            EmployeeWriteResult given = await _Employees.AddBuiltInDutyAsync(holder.Id, role, duty, _DutyReason, token).ConfigureAwait(false);
            if (given.Status == EmployeeWriteStatusEnum.Ok) return given.Revision != null;
            _Logging.Warn(_Header + "could not give built-in employee " + holder.Name + " in tenant " + holder.TenantId + " the duty " + duty + ": " + given.Message);
            return false;
        }

        private static Employee New(CompanyRole role, string tenantId, string? managerId)
        {
            return new Employee(role.Name, role.PromptTemplateName)
            {
                TenantId = tenantId,
                Title = role.Title,
                Description = role.Description,
                Duties = role.Duties.ToList(),
                HasOffice = role.IsExecutive,
                ParentEmployeeId = managerId,
                Shared = !role.IsExecutive
            };
        }

        // An executive made with the company structure manages from its first revision, so a tenant that has no manager yet is
        // one whose seeding another Admiral has just started, or a crash cut short. The executive of an earlier 2.0 did not.
        private async Task<bool> WasMadeForCompanyAsync(Employee executive, CancellationToken token)
        {
            EmployeeRevision? first = await _Database.EmployeeRevisions.ReadByNumberAsync(executive.TenantId!, executive.Id, 1, token).ConfigureAwait(false);
            return first != null && first.Definition.Duties.Contains(DutyEnum.Manage);
        }

        // Built in, or made from an employee by the upgrade, and not made a root by a person since: that names an owner.
        private async Task<bool> IsUnplacedAsync(Employee root, CancellationToken token)
        {
            if (root.IsBuiltIn) return true;
            if (root.OwnerUserId != null && root.ChangeNumber > 0) return false;
            EmployeeRevision? first = await _Database.EmployeeRevisions.ReadByNumberAsync(root.TenantId!, root.Id, 1, token).ConfigureAwait(false);
            return first != null && first.Origin == EmployeeRevisionOriginEnum.Upgrade;
        }

        // Creates the employee under its name, or under "Name (built-in)" when someone else's employee has the name. The other
        // one when another Admiral created it in the meantime, since its reports go under it; null when the write was refused.
        private async Task<Employee?> CreateAsync(Employee employee, CancellationToken token)
        {
            string name = employee.Name;
            for (int i = 0; i < _MaxNames; i++)
            {
                if (i > 0) employee.Name = name + CompanyStructure.BuiltInNameSuffix + (i == 1 ? ")" : " " + i + ")");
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
                    if (holder != null && holder.IsBuiltIn && holder.HasOffice == employee.HasOffice) return holder;
                }
            }

            _Logging.Warn(_Header + "no free name for built-in employee " + name + " in tenant " + employee.TenantId);
            return null;
        }

        #endregion
    }
}
