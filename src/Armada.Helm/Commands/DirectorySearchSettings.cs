namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the directory search command.
    /// </summary>
    public class DirectorySearchSettings : BaseSettings
    {
        /// <summary>
        /// Words to find.
        /// </summary>
        [Description("Words that must all appear in the name, handle, title or description")]
        [CommandArgument(0, "[text]")]
        public string? Text { get; set; }

        /// <summary>
        /// Duty to find.
        /// </summary>
        [Description("A duty, such as Build or Judge")]
        [CommandOption("--duty <DUTY>")]
        public string? Duty { get; set; }

        /// <summary>
        /// Skill to find.
        /// </summary>
        [Description("A skill, by ID or name")]
        [CommandOption("--skill <SKILL>")]
        public string? Skill { get; set; }

        /// <summary>
        /// Tag to find.
        /// </summary>
        [Description("A tag: a duty or a skill category")]
        [CommandOption("--tag <TAG>")]
        public string? Tag { get; set; }

        /// <summary>
        /// Employee to measure reach from.
        /// </summary>
        [Description("Show how this employee (ID or name) reaches each match")]
        [CommandOption("--from <EMPLOYEE>")]
        public string? From { get; set; }
    }
}
