namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One step of the reorganization into the company structure, as planned and, after an apply, as it went.
    /// </summary>
    public class CompanyReorganizationStep
    {
        /// <summary>
        /// What the step does.
        /// </summary>
        public CompanyReorganizationStepKindEnum Kind { get; set; } = CompanyReorganizationStepKindEnum.Move;

        /// <summary>
        /// Key of the role in the company structure, for example <c>software-engineer</c>.
        /// </summary>
        public string RoleKey { get; set; } = "";

        /// <summary>
        /// The employee (emp_ prefix), or null for a hire that has not run.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee's name now, or the name of the new employee for a hire.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// The name a rename gives, or null.
        /// </summary>
        public string? NewName { get; set; } = null;

        /// <summary>
        /// The manager it reports to afterwards, by name, or null for the executive.
        /// </summary>
        public string? ManagerName { get; set; } = null;

        /// <summary>
        /// Why a name is kept, or what else the step should say, or null.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// True once an apply ran the step.
        /// </summary>
        public bool Done { get; set; } = false;

        /// <summary>
        /// Why an apply could not run the step, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// One line that says what the step does, in English.
        /// </summary>
        /// <returns>The line.</returns>
        public string Describe()
        {
            string under = ManagerName == null ? "" : " under " + ManagerName;
            switch (Kind)
            {
                case CompanyReorganizationStepKindEnum.Rename: return "Rename " + EmployeeName + " to " + NewName + (ManagerName == null ? "" : ", reporting to " + ManagerName) + ".";
                case CompanyReorganizationStepKindEnum.KeepName: return EmployeeName + " keeps its name (" + Note + ")" + (ManagerName == null ? "." : " and reports to " + ManagerName + ".");
                case CompanyReorganizationStepKindEnum.Hire: return "Add " + EmployeeName + under + ".";
                default: return "Move " + EmployeeName + under + ".";
            }
        }
    }
}
