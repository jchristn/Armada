namespace Armada.Core.Database
{
    using System.Data.Common;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The columns that say which employee a row names and what duty it did: employee_name (the name at the time),
    /// employee_id and, where a row has one, duty.
    /// </summary>
    internal static class EmployeeColumns
    {
        /// <summary>
        /// Adds @employee_id.
        /// </summary>
        internal static void AddId(DbCommand command, string? employeeId)
        {
            CaptainTargetColumns.Add(command, "@employee_id", employeeId);
        }

        /// <summary>
        /// Adds @employee_id and @duty. A row that names an employee and has no duty of its own takes the duty the name
        /// stands for, so a duty filter finds it.
        /// </summary>
        internal static void Add(DbCommand command, string? employeeId, string? employeeName, DutyEnum? duty)
        {
            AddId(command, employeeId);
            CaptainTargetColumns.Add(command, "@duty", (duty ?? NamedDuty(employeeName))?.ToString());
        }

        /// <summary>
        /// Reads the employee id of a row.
        /// </summary>
        internal static string? ReadId(DbDataReader reader)
        {
            return CaptainTargetColumns.Text(reader, "employee_id");
        }

        /// <summary>
        /// Reads the duty of a row.
        /// </summary>
        internal static DutyEnum? ReadDuty(DbDataReader reader)
        {
            return CaptainTargetColumns.ParseEnum<DutyEnum>(CaptainTargetColumns.Text(reader, "duty"));
        }

        private static DutyEnum? NamedDuty(string? employeeName)
        {
            return string.IsNullOrWhiteSpace(employeeName) ? null : DutyResolver.OfName(employeeName);
        }
    }
}
