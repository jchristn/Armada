namespace Armada.Core.Database
{
    /// <summary>
    /// The SQL of the employee filter of a mission list, the same on both databases. The value is an employee id or a
    /// name in any case. A name finds the missions that recorded it and those of the employee that has it now, so a
    /// rename loses none.
    /// </summary>
    internal static class MissionEmployeeFilter
    {
        #region Internal-Members

        /// <summary>Name of the parameter that holds the employee id or name.</summary>
        internal const string Parameter = "@employee";

        /// <summary>Condition on the missions table.</summary>
        internal const string Condition = "(missions.employee_id = @employee OR LOWER(missions.employee_name) = LOWER(@employee) OR missions.employee_id IN "
            + "(SELECT e.id FROM employees e WHERE LOWER(e.name) = LOWER(@employee)))";

        #endregion
    }
}
