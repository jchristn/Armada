namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A persona of 1.x and the employee it became.
    /// </summary>
    public class UpgradeMovedEmployee
    {
        /// <summary>
        /// Id of the persona.
        /// </summary>
        public string PersonaId { get; set; } = "";

        /// <summary>
        /// Name of the persona.
        /// </summary>
        public string PersonaName { get; set; } = "";

        /// <summary>
        /// Id of the employee.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Name of the employee. The persona's name unless that was taken.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Tenant of the employee.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Duty of the employee.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.General;

        /// <summary>
        /// Status of the employee. A persona that was not active is retired.
        /// </summary>
        public EmployeeStatusEnum Status { get; set; } = EmployeeStatusEnum.Active;
    }
}
