namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee retune command.
    /// </summary>
    public class EmployeeRetuneSettings : EmployeeNameSettings
    {
        /// <summary>
        /// The whole text of new instructions
        /// </summary>
        [Description("The whole text of new instructions")]
        [CommandOption("--instructions <TEXT>")]
        public string? Instructions { get; set; }

        /// <summary>
        /// Read the new instructions from a file
        /// </summary>
        [Description("Read the new instructions from a file")]
        [CommandOption("--instructions-file <PATH>")]
        public string? InstructionsFile { get; set; }

        /// <summary>
        /// Use another prompt template
        /// </summary>
        [Description("Use another prompt template")]
        [CommandOption("--template <NAME>")]
        public string? Template { get; set; }

        /// <summary>
        /// Duty after the change; repeat for more
        /// </summary>
        [Description("Duty after the change; repeat for more")]
        [CommandOption("--duty <DUTY>")]
        public string[]? Duty { get; set; }

        /// <summary>
        /// Write the instructions as an override on one vessel
        /// </summary>
        [Description("Write the instructions as an override on one vessel")]
        [CommandOption("--vessel <ID>")]
        public string? Vessel { get; set; }

        /// <summary>
        /// Write the instructions as an override on one fleet
        /// </summary>
        [Description("Write the instructions as an override on one fleet")]
        [CommandOption("--fleet <ID>")]
        public string? Fleet { get; set; }

        /// <summary>
        /// ID of a mission, stage outcome or memory that supports it; repeat for more
        /// </summary>
        [Description("ID of a mission, stage outcome or memory that supports it; repeat for more")]
        [CommandOption("--evidence <ID>")]
        public string[]? Evidence { get; set; }

        /// <summary>
        /// Try it on a share of real missions first
        /// </summary>
        [Description("Try it on a share of real missions first")]
        [CommandOption("--trial")]
        public bool Trial { get; set; }

        /// <summary>
        /// Try it first by replaying finished missions read only
        /// </summary>
        [Description("Try it first by replaying finished missions read only")]
        [CommandOption("--shadow")]
        public bool Shadow { get; set; }

        /// <summary>
        /// Why, kept on the record
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Show what it would do, and change nothing
        /// </summary>
        [Description("Show what it would do, and change nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; }
    }
}
