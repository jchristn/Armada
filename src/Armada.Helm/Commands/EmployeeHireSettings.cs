namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada employee hire.
    /// </summary>
    public class EmployeeHireSettings : OutputSettings
    {
        /// <summary>
        /// Name of the new employee.
        /// </summary>
        [Description("Name of the new employee, unique in the tenant")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Template id or name.
        /// </summary>
        [Description("Employee template ID or name (see: armada employee-template list)")]
        [CommandOption("--template <TEMPLATE>")]
        public string? Template { get; set; }

        /// <summary>
        /// Title.
        /// </summary>
        [Description("Title, for example Engineering Director")]
        [CommandOption("--title <TITLE>")]
        public string? Title { get; set; }

        /// <summary>
        /// Duties.
        /// </summary>
        [Description("A duty: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Manage, Research, Triage, Release, Operate, SecurityReview or Document; repeat for more")]
        [CommandOption("--duty <DUTY>")]
        public string[]? Duties { get; set; }

        /// <summary>
        /// Manager id.
        /// </summary>
        [Description("Employee ID or name of the manager; with none the employee is at the top of the tree and answers to you")]
        [CommandOption("--manager <NAME>")]
        public string? Manager { get; set; }

        /// <summary>
        /// Instructions file.
        /// </summary>
        [Description("A file whose text is the role's instructions")]
        [CommandOption("--instructions-file <PATH>")]
        public string? InstructionsFile { get; set; }

        /// <summary>
        /// Default captain.
        /// </summary>
        [Description("Preferred captain ID")]
        [CommandOption("--captain <ID>")]
        public string? Captain { get; set; }

        /// <summary>
        /// Reason.
        /// </summary>
        [Description("Why, kept on revision 1")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Preview only.
        /// </summary>
        [Description("Print what the hire would do, and hire nobody")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;
    }
}
