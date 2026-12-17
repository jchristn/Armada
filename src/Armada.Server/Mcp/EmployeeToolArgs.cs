namespace Armada.Server.Mcp
{
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the employee tools that do not carry a whole employee.
    /// </summary>
    public class EmployeeToolArgs : EmployeeChangeNote
    {
        /// <summary>
        /// Employee id (emp_ prefix).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Employee name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Employee that takes over the direct reports of a retired one.
        /// </summary>
        public string? SuccessorId { get; set; } = null;

        /// <summary>
        /// Revision number.
        /// </summary>
        public int? Number { get; set; } = null;
    }
}
