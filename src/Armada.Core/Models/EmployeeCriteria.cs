namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Which employees to list. A null member does not restrict.
    /// </summary>
    public class EmployeeCriteria
    {
        /// <summary>
        /// Direct reports of this employee.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Only employees with no manager.
        /// </summary>
        public bool RootsOnly { get; set; } = false;

        /// <summary>
        /// Employees qualified for this duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Employees with this status.
        /// </summary>
        public EmployeeStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Whether retired employees are left out.
        /// </summary>
        public bool ExcludeRetired { get; set; } = false;

        /// <summary>
        /// Shared or unshared employees.
        /// </summary>
        public bool? Shared { get; set; } = null;

        /// <summary>
        /// Executives, or everyone else.
        /// </summary>
        public bool? HasOffice { get; set; } = null;

        /// <summary>
        /// Built-in employees, or everyone else.
        /// </summary>
        public bool? IsBuiltIn { get; set; } = null;

        /// <summary>
        /// Only executives this person may talk to: those without an owner, those the person owns, and those whose office the
        /// person is a member of. Matches OfficeService.CanConverseAsync for a caller who is not an admin.
        /// </summary>
        public string? ConversableByUserId { get; set; } = null;
    }
}
