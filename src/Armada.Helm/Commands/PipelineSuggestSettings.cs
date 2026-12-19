namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada pipeline suggest</c>.
    /// </summary>
    public class PipelineSuggestSettings : OutputSettings
    {
        /// <summary>
        /// Title of the work.
        /// </summary>
        [Description("Title of the work")]
        [CommandArgument(0, "<title>")]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// What the work is.
        /// </summary>
        [Description("What the work is")]
        [CommandOption("--description <TEXT>")]
        public string? WorkDescription { get; set; } = null;

        /// <summary>
        /// How many to show, 1 to 50.
        /// </summary>
        [Description("How many to show, 1 to 50")]
        [CommandOption("--max <COUNT>")]
        public int Max { get; set; } = 5;
    }
}
