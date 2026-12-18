namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A suggestion about the organization for a person or a manager. It changes nothing by itself.
    /// </summary>
    public class OrganizationAdvice
    {
        /// <summary>
        /// What it points out.
        /// </summary>
        public OrganizationAdviceKindEnum Kind { get; set; } = OrganizationAdviceKindEnum.Idle;

        /// <summary>
        /// Employee it concerns.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Name of that employee.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// A second employee it concerns, such as the one with the same definition, or null.
        /// </summary>
        public string? RelatedEmployeeId { get; set; } = null;

        /// <summary>
        /// Name of the second employee, or null.
        /// </summary>
        public string? RelatedEmployeeName { get; set; } = null;

        /// <summary>
        /// What was found, in plain words.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// What a person or a manager could do about it.
        /// </summary>
        public string Suggestion { get; set; } = "";
    }
}
