namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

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
        [CollectionBound(EmployeeToolGrant.MaxPerEmployee, Reason = "ToolServerService refuses more")]
        public List<EmployeeToolGrant> Grants { get; set; } = new List<EmployeeToolGrant>();
    }
}
