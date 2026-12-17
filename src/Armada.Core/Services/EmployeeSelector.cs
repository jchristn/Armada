namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The work of one employee, of one duty, or of one employee with one duty. Matches recorded rows, which carry the name
    /// the employee had then and, since 2.0.0, its identifier.
    /// </summary>
    internal sealed class EmployeeSelector
    {
        #region Public-Members

        internal string? EmployeeId { get; }

        internal string? Name { get; }

        internal DutyEnum? Duty { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="employee">Employee id or name, or null for every employee.</param>
        /// <param name="duty">Duty, or null for every duty.</param>
        /// <param name="definition">The employee that reference names, or null when it was not looked up or not found.</param>
        internal EmployeeSelector(string? employee, DutyEnum? duty = null, Employee? definition = null)
        {
            string? wanted = String.IsNullOrWhiteSpace(employee) ? null : employee.Trim();
            EmployeeId = definition?.Id ?? (EmployeeScopeLookup.IsId(wanted) ? wanted : null);
            Name = definition?.Name ?? (EmployeeScopeLookup.IsId(wanted) ? null : wanted);
            Duty = duty;
        }

        #endregion

        #region Internal-Methods

        internal bool Matches(StageOutcome outcome)
        {
            return Matches(outcome.EmployeeId, outcome.EmployeeName, DutyResolver.Of(outcome));
        }

        internal bool Matches(string? employeeId, string? employeeName, DutyEnum? duty)
        {
            if (Duty.HasValue && duty != Duty.Value) return false;
            if (EmployeeId == null && Name == null) return true;
            return (EmployeeId != null && employeeId == EmployeeId) || (Name != null && LegacyPersonaDuties.Matches(employeeName, Name));
        }

        #endregion
    }
}
