namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the agent-card set command.
    /// </summary>
    public class AgentCardSetSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Description written over the card's.
        /// </summary>
        [Description("Description written over the card's; an empty value removes it")]
        [CommandOption("--description <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// Documentation URL.
        /// </summary>
        [Description("Documentation URL (http or https)")]
        [CommandOption("--documentation-url <URL>")]
        public string? DocumentationUrl { get; set; }

        /// <summary>
        /// Icon URL.
        /// </summary>
        [Description("Icon URL (http or https)")]
        [CommandOption("--icon-url <URL>")]
        public string? IconUrl { get; set; }

        /// <summary>
        /// Examples, as SKILL=TEXT.
        /// </summary>
        [Description("An example for a skill, as SKILL=TEXT where SKILL is a skill Id such as duty-build; repeat for more")]
        [CommandOption("--example <SKILL=TEXT>")]
        public string[]? Examples { get; set; }

        /// <summary>
        /// Skills to leave off the card.
        /// </summary>
        [Description("Leave a skill off the card, by its Id; repeat for more")]
        [CommandOption("--hide <SKILL>")]
        public string[]? Hide { get; set; }

        /// <summary>
        /// Whether to remove every override first.
        /// </summary>
        [Description("Remove every override, restoring the generated card, before applying the other options")]
        [CommandOption("--reset")]
        public bool Reset { get; set; } = false;
    }
}
