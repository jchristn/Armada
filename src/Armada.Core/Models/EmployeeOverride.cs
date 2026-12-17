namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A per-project customization of a pipeline employee. Points an employee (by name) at a different
    /// prompt template and/or layers additional instructions and context onto it, without mutating the
    /// shared built-in employee definitions.
    /// </summary>
    public class EmployeeOverride
    {
        /// <summary>
        /// The employee name this override applies to (e.g. "Architect", "Worker", "Test Engineer").
        /// Matches <see cref="Employee.Name"/>.
        /// </summary>
        public string EmployeeName
        {
            get => _EmployeeName;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(EmployeeName));
                _EmployeeName = value.Trim();
            }
        }

        /// <summary>
        /// Identifier of that employee (emp_), or null when the name matches none.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Duty the override applies to, or null for every duty of the employee.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Optional prompt-template name to use for this employee instead of its default. Matches
        /// <see cref="PromptTemplate.Name"/>. Null leaves the employee's default template in place.
        /// </summary>
        public string? PromptTemplateName { get; set; } = null;

        /// <summary>
        /// Optional additional instructions appended to the employee's resolved prompt for this project.
        /// </summary>
        public string? AdditionalInstructions { get; set; } = null;

        /// <summary>
        /// Whether this override is enabled. Disabled overrides are retained but not applied.
        /// </summary>
        public bool Enabled { get; set; } = true;

        private string _EmployeeName = String.Empty;
    }
}
