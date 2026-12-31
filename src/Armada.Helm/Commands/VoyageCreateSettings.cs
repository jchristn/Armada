namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Settings for voyage create command.
    /// </summary>
    public class VoyageCreateSettings : CaptainTargetSettings
    {
        /// <summary>
        /// Voyage title.
        /// </summary>
        [Description("Voyage title")]
        [CommandArgument(0, "<title>")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Target vessel name or ID.
        /// </summary>
        [Description("Target vessel (name or ID)")]
        [CommandOption("--vessel|-v <VESSEL>")]
        public string? VesselId { get; set; }

        /// <summary>
        /// Mission descriptions (repeatable).
        /// </summary>
        [Description("Mission description (repeatable)")]
        [CommandOption("--mission|-m <TEXT>")]
        public string[]? Missions { get; set; }

        /// <summary>
        /// Playbook selections in the form id-or-file-name[:DeliveryMode].
        /// </summary>
        [Description("Playbook selection (repeatable): id-or-file-name[[:InlineFullContent|InstructionWithReference|AttachIntoWorktree]] (default InstructionWithReference)")]
        [CommandOption("--playbook|-p <PLAYBOOK>")]
        public string[]? Playbooks { get; set; }

        /// <summary>
        /// Employee for every mission. With no pipeline, each mission runs as one stage with this employee.
        /// </summary>
        [Description("Employee for every mission, by name or ID (for example Code Reviewer). With no pipeline each mission runs as one step with it; a multi-step pipeline picks its own employees")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? EmployeeName { get; set; }

        /// <summary>
        /// Duty of every mission. With no employee, the built-in employee of the duty does the work.
        /// </summary>
        [Description("Kind of work every mission is: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Research, Triage, Release, Operate, SecurityReview or Document. Alone, the built-in employee of the duty does it; with --employee, the employee must have the duty")]
        [CommandOption("--duty <DUTY>")]
        public string? Duty { get; set; }

        /// <summary>
        /// Pipeline of the voyage. None means the default of the vessel or fleet.
        /// </summary>
        [Description("Pipeline the missions go through, by name or ID (default: the vessel's or fleet's). 'armada pipeline compose' makes one")]
        [CommandOption("--pipeline <PIPELINE>")]
        public string? Pipeline { get; set; }

        /// <summary>
        /// Mode for every mission.
        /// </summary>
        [Description("Mode for every mission: Implementation (default), Audit, or Research (read-only report modes)")]
        [CommandOption("--mode <MODE>")]
        public MissionModeEnum? Mode { get; set; }
    }
}
