namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Settings for mission create command.
    /// </summary>
    public class MissionCreateSettings : CaptainTargetSettings
    {
        /// <summary>
        /// Mission title.
        /// </summary>
        [Description("Mission title")]
        [CommandArgument(0, "<title>")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Target vessel identifier or name.
        /// </summary>
        [Description("Target vessel (name or ID)")]
        [CommandOption("--vessel|-v <VESSEL>")]
        public string? Vessel { get; set; }

        /// <summary>
        /// Optional voyage identifier to attach to.
        /// </summary>
        [Description("Voyage ID or title")]
        [CommandOption("--voyage <VOYAGE>")]
        public string? Voyage { get; set; }

        /// <summary>
        /// Optional mission description.
        /// </summary>
        [Description("Mission description")]
        [CommandOption("--description|-d <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// Optional priority (lower is higher).
        /// </summary>
        [Description("Priority (lower is higher)")]
        [CommandOption("--priority|-p <N>")]
        public int? Priority { get; set; }

        /// <summary>
        /// Optional Worker envelope: most files one Worker mission should change.
        /// </summary>
        [Description("Build envelope: most files the mission should change (1-1000; may only tighten the vessel default)")]
        [CommandOption("--max-files <N>")]
        public int? MaxFiles { get; set; }

        /// <summary>
        /// Optional Worker envelope: most steps one Worker mission should take.
        /// </summary>
        [Description("Build envelope: most steps the mission should take (1-1000; may only tighten the vessel default)")]
        [CommandOption("--max-steps <N>")]
        public int? MaxSteps { get; set; }

        /// <summary>
        /// Optional Worker envelope: smallest served context a Worker captain's model profile must record.
        /// </summary>
        [Description("Build envelope: smallest served context in tokens the captain's model profile must record")]
        [CommandOption("--min-context-tokens <TOKENS>")]
        public int? MinServedContextTokens { get; set; }

        /// <summary>
        /// Optional Worker envelope: capabilities the Worker captain's model profile must record (tools, mcp).
        /// </summary>
        [Description("Build envelope: required capability (tools or mcp); repeat for more")]
        [CommandOption("--require-tool <CAPABILITY>")]
        public string[]? RequiredTools { get; set; }

        /// <summary>
        /// Optional parent logical mission ID (msn_ prefix); the new mission starts after the parent's last stage finishes.
        /// </summary>
        [Description("Parent mission ID (msn_): start after the parent finishes; a failed parent cancels this mission")]
        [CommandOption("--parent <MISSION>")]
        public string? Parent { get; set; }

        /// <summary>
        /// Optional branch relationship to the parent: New, ContinueParent or ForkFromParent.
        /// </summary>
        [Description("Branch relationship to the parent: New (default), ContinueParent or ForkFromParent")]
        [CommandOption("--branch-strategy <STRATEGY>")]
        public string? BranchStrategy { get; set; }

        /// <summary>
        /// Optional employee for the mission (for example Worker, Architect, Judge).
        /// </summary>
        [Description("Employee for the mission, by name or ID (for example Software Engineer, Principal Architect, Code Reviewer). With neither this nor --duty, the mission is build work that names no employee")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? EmployeeName { get; set; }

        /// <summary>
        /// Optional duty of the mission. Without one the employee's first duty counts; with no employee, the built-in employee of the duty does the work.
        /// </summary>
        [Description("Kind of work the mission is: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Research, Triage, Release, Operate, SecurityReview or Document. Alone, the built-in employee of the duty does it; with --employee, the employee must have the duty")]
        [CommandOption("--duty <DUTY>")]
        public string? Duty { get; set; }

        /// <summary>
        /// Optional mission mode: Implementation, Audit or Research.
        /// </summary>
        [Description("Mission mode: Implementation (default), Audit or Research")]
        [CommandOption("--mode <MODE>")]
        public string? Mode { get; set; }
    }
}
