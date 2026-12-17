namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// How many employees share a status, an office flag, a runtime kind and whether they manage anyone.
    /// </summary>
    public class EmployeeCensusGroup
    {
        /// <summary>
        /// Status.
        /// </summary>
        public EmployeeStatusEnum Status { get; set; } = EmployeeStatusEnum.Active;

        /// <summary>
        /// Whether they have an office, which makes them executives.
        /// </summary>
        public bool HasOffice { get; set; } = false;

        /// <summary>
        /// Where they run.
        /// </summary>
        public EmployeeRuntimeKindEnum RuntimeKind { get; set; } = EmployeeRuntimeKindEnum.Local;

        /// <summary>
        /// Whether at least one employee that is not retired reports to them.
        /// </summary>
        public bool HasReports { get; set; } = false;

        /// <summary>
        /// Employees in the group.
        /// </summary>
        public long Employees { get; set; } = 0;
    }
}
