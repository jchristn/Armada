namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The access matrix of employee memory (AG-5.1), computed from the organization tree alone. An employee reads and writes its
    /// own notes and reads the notes of everyone below it. A manager writes team notes that its whole subtree reads. The root
    /// executive writes organization notes that everyone under it reads. People are checked by what they can see, elsewhere.
    /// </summary>
    public static class MemoryAccess
    {
        #region Public-Methods

        /// <summary>
        /// What a run of an employee reads: its own notes and those of its subtree, the team notes of its managers, its own and
        /// its subtree's, and the organization notes of its root.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="tenant">Whether tenant memories are read too.</param>
        /// <returns>The reach.</returns>
        /// <exception cref="ArgumentNullException">Thrown when byId is null or employeeId is empty.</exception>
        public static MemoryReach ReachOf(IReadOnlyDictionary<string, Employee> byId, string employeeId, bool tenant)
        {
            ArgumentNullException.ThrowIfNull(byId);
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            List<string> subtree = Subtree(byId, employeeId);
            List<string> managers = OrganizationLines.Managers(byId, employeeId).Select(m => m.Id).ToList();
            MemoryReach reach = new MemoryReach { Tenant = tenant };
            reach.Employee.AddRange(subtree);
            reach.Team.AddRange(managers);
            reach.Team.AddRange(subtree);
            reach.Organization.Add(OrganizationLines.RootOf(byId, employeeId));
            return reach;
        }

        /// <summary>
        /// What a person reads on one employee's page: the notes that belong to it, and with <paramref name="reads"/> also what
        /// its runs read.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="reads">Whether to add what the employee's runs read.</param>
        /// <returns>The reach.</returns>
        /// <exception cref="ArgumentNullException">Thrown when byId is null or employeeId is empty.</exception>
        public static MemoryReach PageOf(IReadOnlyDictionary<string, Employee> byId, string employeeId, bool reads)
        {
            ArgumentNullException.ThrowIfNull(byId);
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (reads) return ReachOf(byId, employeeId, false);
            MemoryReach own = new MemoryReach();
            own.Employee.Add(employeeId);
            own.Team.Add(employeeId);
            own.Organization.Add(employeeId);
            return own;
        }

        /// <summary>
        /// Whether a note of a scope may belong to an employee at all: a team note to a manager with direct reports, an
        /// organization note to a root.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="scope">Scope.</param>
        /// <param name="owner">The employee the note would belong to.</param>
        /// <returns>Null when it may, else the reason in words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? ShapeProblem(IReadOnlyDictionary<string, Employee> byId, MemoryScopeEnum scope, Employee owner)
        {
            ArgumentNullException.ThrowIfNull(byId);
            ArgumentNullException.ThrowIfNull(owner);
            switch (scope)
            {
                case MemoryScopeEnum.Employee:
                    return null;
                case MemoryScopeEnum.Team:
                    return HasReports(byId, owner.Id) ? null : owner.Name + " has no direct reports, so it has no team to write notes for.";
                case MemoryScopeEnum.Organization:
                    return owner.ParentEmployeeId == null ? null : owner.Name + " is not the root of its organization; only the root executive writes organization notes.";
                default:
                    return "A tenant memory does not belong to an employee.";
            }
        }

        /// <summary>
        /// Whether a run of an employee may write a note that belongs to an owner. An employee writes only notes that belong to
        /// itself, of a scope its place in the tree allows.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="writerId">The employee of the run.</param>
        /// <param name="scope">Scope of the note.</param>
        /// <param name="owner">The employee the note belongs to.</param>
        /// <returns>Null when it may, else the reason in words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? RunWriteProblem(IReadOnlyDictionary<string, Employee> byId, string writerId, MemoryScopeEnum scope, Employee owner)
        {
            ArgumentNullException.ThrowIfNull(byId);
            ArgumentNullException.ThrowIfNull(owner);
            if (!String.Equals(writerId, owner.Id, StringComparison.Ordinal))
                return "An employee writes only its own notes; " + owner.Name + "'s notes are written by " + owner.Name + " or by a person.";
            return ShapeProblem(byId, scope, owner);
        }

        /// <summary>
        /// Whether a run of an employee may read a note.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="readerId">The employee of the run.</param>
        /// <param name="note">The note.</param>
        /// <returns>True when its reach holds the note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool RunCanRead(IReadOnlyDictionary<string, Employee> byId, string readerId, Memory note)
        {
            ArgumentNullException.ThrowIfNull(byId);
            ArgumentNullException.ThrowIfNull(note);
            if (note.MemoryScope == MemoryScopeEnum.Tenant || note.EmployeeId == null) return false;
            MemoryReach reach = ReachOf(byId, readerId, false);
            List<string> owners = note.MemoryScope == MemoryScopeEnum.Employee ? reach.Employee : note.MemoryScope == MemoryScopeEnum.Team ? reach.Team : reach.Organization;
            return owners.Contains(note.EmployeeId, StringComparer.Ordinal);
        }

        /// <summary>
        /// Whether a run of an employee may pin or unpin a note: the owner may pin its own trusted notes, and a manager above
        /// the owner may pin any of them, a note from untrusted content included.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="writerId">The employee of the run.</param>
        /// <param name="note">The note.</param>
        /// <returns>Null when it may, else the reason in words.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string? RunPinProblem(IReadOnlyDictionary<string, Employee> byId, string writerId, Memory note)
        {
            ArgumentNullException.ThrowIfNull(byId);
            ArgumentNullException.ThrowIfNull(note);
            if (note.EmployeeId == null) return "Only an employee's notes are pinned.";
            bool manager = OrganizationLines.Managers(byId, note.EmployeeId).Any(m => String.Equals(m.Id, writerId, StringComparison.Ordinal));
            if (manager) return null;
            if (!String.Equals(writerId, note.EmployeeId, StringComparison.Ordinal)) return "Only the note's owner, a manager above it or a person pins it.";
            return note.FromUntrusted ? "The note came from untrusted content; only a person or a manager above its owner may pin it." : null;
        }

        #endregion

        #region Private-Methods

        private static List<string> Subtree(IReadOnlyDictionary<string, Employee> byId, string top)
        {
            List<string> ids = new List<string> { top };
            foreach (Employee employee in byId.Values)
            {
                if (!String.Equals(employee.Id, top, StringComparison.Ordinal) && OrganizationLines.InSubtree(byId, employee.Id, top)) ids.Add(employee.Id);
            }

            return ids;
        }

        private static bool HasReports(IReadOnlyDictionary<string, Employee> byId, string managerId)
        {
            return byId.Values.Any(e => String.Equals(e.ParentEmployeeId, managerId, StringComparison.Ordinal) && e.Status != EmployeeStatusEnum.Retired);
        }

        #endregion
    }
}
