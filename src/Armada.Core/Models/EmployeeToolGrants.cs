namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// The tool servers an employee holds (AG-6.10).
    /// </summary>
    public class EmployeeToolGrants
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Its grants, by server name.
        /// </summary>
        public List<EmployeeToolGrant> Grants { get; set; } = new List<EmployeeToolGrant>();
    }
}
