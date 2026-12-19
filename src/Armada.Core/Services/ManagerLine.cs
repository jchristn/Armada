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
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Who answers for an employee, level by level, for escalations (AG-7.7) and disputes (AG-7.6). The levels are the managers
    /// above it in the tree that are active and run turns. An employee that stands in no tree, as the shared built-in ones do,
    /// belongs to the executive that started the lineage. Above the root stands a person. It moves only up.
    /// </summary>
    public sealed class ManagerLine
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly OrganizationTreeService _Tree;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ManagerLine(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Tree = new OrganizationTreeService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The first manager that can answer for an employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee, or null.</param>
        /// <param name="lineageId">Lineage of its work, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manager, or null when a person answers.</returns>
        public async Task<Employee?> FirstAsync(string? tenantId, string? employeeId, string? lineageId, CancellationToken token = default)
        {
            return (await ChainAsync(tenantId, employeeId, lineageId, token).ConfigureAwait(false)).FirstOrDefault(CanHold);
        }

        /// <summary>
        /// The next manager above the one that holds something.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="holderEmployeeId">The manager that holds it, or null for a person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manager, or null when a person is next.</returns>
        public async Task<Employee?> AboveAsync(string? tenantId, string? holderEmployeeId, CancellationToken token = default)
        {
            return (await ChainAsync(tenantId, holderEmployeeId, null, token).ConfigureAwait(false)).FirstOrDefault(CanHold);
        }

        /// <summary>
        /// The lowest manager of two employees that can decide between them. Neither of the two is the answer.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="firstEmployeeId">One employee.</param>
        /// <param name="secondEmployeeId">The other employee.</param>
        /// <param name="lineageId">Lineage of their work, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manager, or null when a person decides.</returns>
        public async Task<Employee?> CommonAsync(string? tenantId, string? firstEmployeeId, string? secondEmployeeId, string? lineageId, CancellationToken token = default)
        {
            List<Employee> first = await ChainAsync(tenantId, firstEmployeeId, lineageId, token).ConfigureAwait(false);
            List<Employee> second = await ChainAsync(tenantId, secondEmployeeId, lineageId, token).ConfigureAwait(false);
            HashSet<string> both = second.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
            return first.FirstOrDefault(e => both.Contains(e.Id) && CanHold(e) && e.Id != firstEmployeeId && e.Id != secondEmployeeId);
        }

        /// <summary>
        /// The executive an employee's work belongs to: the root of its tree, or the executive that started the lineage.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee, or null.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Id of the executive, or null.</returns>
        public async Task<string?> ExecutiveAsync(string? tenantId, string? employeeId, string? lineageId, CancellationToken token = default)
        {
            List<Employee> chain = await ChainAsync(tenantId, employeeId, lineageId, token).ConfigureAwait(false);
            if (chain.Count > 0) return chain[chain.Count - 1].Id;
            Employee? self = String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            return self != null && String.IsNullOrEmpty(self.ParentEmployeeId) && (self.HasOffice || self.Duties.Contains(DutyEnum.Manage)) ? self.Id : null;
        }

        /// <summary>
        /// Whether a person may see, or answer, what waits for a person: an administrator of the tenant, the one the work runs
        /// for, the people of its lineage, the owner of the executive, and the members of its office (of whom only those who may
        /// approve answer).
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="tenantId">Tenant of the work.</param>
        /// <param name="userId">The person the work runs for, or null.</param>
        /// <param name="lineageId">Lineage of the work, or null.</param>
        /// <param name="executiveId">Executive of the work, or null.</param>
        /// <param name="toAnswer">True to answer, false to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the caller may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<bool> CoversAsync(AuthContext caller, string? tenantId, string? userId, string? lineageId, string? executiveId, bool toAnswer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!caller.IsAuthenticated || CallerKinds.IsRun(caller)) return false;
            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId, tenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin) return true;
            if (String.IsNullOrEmpty(caller.UserId)) return false;
            if (String.Equals(caller.UserId, userId, StringComparison.Ordinal)) return true;
            Lineage? lineage = String.IsNullOrEmpty(lineageId) ? null : await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (lineage != null && lineage.People.Any(p => p.UserId == caller.UserId)) return true;
            if (String.IsNullOrEmpty(executiveId) || String.IsNullOrEmpty(tenantId)) return false;
            Employee? executive = await _Database.Employees.ReadAsync(executiveId, token).ConfigureAwait(false);
            if (executive != null && String.Equals(executive.OwnerUserId, caller.UserId, StringComparison.Ordinal)) return true;
            OfficeMember? member = await _Database.OfficeMembers.ReadAsync(tenantId, executiveId, caller.UserId, token).ConfigureAwait(false);
            return member != null && (!toAnswer || member.CanApprove);
        }

        /// <summary>
        /// The level of a holder.
        /// </summary>
        /// <param name="holder">Holder, or null for a person.</param>
        /// <returns>The level.</returns>
        public static EscalationLevelEnum LevelOf(Employee? holder)
        {
            if (holder == null) return EscalationLevelEnum.Person;
            return String.IsNullOrEmpty(holder.ParentEmployeeId) ? EscalationLevelEnum.Executive : EscalationLevelEnum.Manager;
        }

        /// <summary>
        /// Whether an employee can hold a question: it is active and runs turns.
        /// </summary>
        /// <param name="employee">Employee, or null.</param>
        /// <returns>True when it can.</returns>
        public static bool CanHold(Employee? employee)
        {
            return employee != null && employee.Status == EmployeeStatusEnum.Active && (employee.HasOffice || employee.Duties.Contains(DutyEnum.Manage));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The people a question that reached a person is announced to: the one the work runs for and the people of the lineage, or
        /// the owner of the executive; nobody named means the administrators.
        /// </summary>
        internal async Task<List<string>> PeopleAsync(string? userId, string? lineageId, string? executiveId, CancellationToken token)
        {
            HashSet<string> people = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(userId)) people.Add(userId);
            Lineage? lineage = String.IsNullOrEmpty(lineageId) ? null : await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (lineage != null) foreach (LineagePerson person in lineage.People) people.Add(person.UserId);
            if (people.Count == 0 && !String.IsNullOrEmpty(executiveId))
            {
                Employee? executive = await _Database.Employees.ReadAsync(executiveId, token).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(executive?.OwnerUserId)) people.Add(executive.OwnerUserId);
            }

            return people.ToList();
        }

        /// <summary>
        /// Refuse a text for a person that is not in the person's language (AG-2.29). Only the employee that writes can put it
        /// into that language, so it is asked to write it again.
        /// </summary>
        internal async Task CheckLanguageAsync(string? userId, string? lineageId, string? executiveId, string? language, CancellationToken token)
        {
            List<string> people = await PeopleAsync(userId, lineageId, executiveId, token).ConfigureAwait(false);
            if (people.Count == 0) return;
            UserMaster? reader = await _Database.Users.ReadByIdAsync(people[0], token).ConfigureAwait(false);
            string? locale = PersonLocale.Resolve(reader?.Locale);
            string written = PersonLocale.Resolve(language) ?? PersonLocale.Default;
            if (locale == null || String.Equals(locale, written, StringComparison.OrdinalIgnoreCase)) return;
            throw new ArgumentException("This goes to a person who reads " + PersonLocale.EnglishNames[locale] + ". Write the question, the context and the options in " + PersonLocale.EnglishNames[locale]
                + " and call again with language " + locale + ".");
        }

        #endregion

        #region Private-Methods

        private async Task<List<Employee>> ChainAsync(string? tenantId, string? employeeId, string? lineageId, CancellationToken token)
        {
            List<Employee> chain = new List<Employee>();
            if (String.IsNullOrEmpty(tenantId)) return chain;
            if (!String.IsNullOrEmpty(employeeId)) chain = await _Tree.ReadAncestorsAsync(tenantId, employeeId, token).ConfigureAwait(false);
            if (chain.Count > 0 || String.IsNullOrEmpty(lineageId)) return chain;
            Lineage? lineage = await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(lineage?.RootEmployeeId) || String.Equals(lineage.RootEmployeeId, employeeId, StringComparison.Ordinal)) return chain;
            Employee? self = String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            if (self != null && self.HasOffice) return chain;
            Employee? executive = await _Database.Employees.ReadAsync(lineage.RootEmployeeId, token).ConfigureAwait(false);
            if (executive == null) return chain;
            chain.Add(executive);
            chain.AddRange(await _Tree.ReadAncestorsAsync(tenantId, executive.Id, token).ConfigureAwait(false));
            return chain;
        }

        #endregion
    }
}
