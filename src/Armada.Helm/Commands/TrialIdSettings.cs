namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the trial commands that take a trial id.
    /// </summary>
    public class TrialIdSettings : OutputSettings
    {
        /// <summary>
        /// Trial ID (trl_ prefix)
        /// </summary>
        [Description("Trial ID (trl_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Why, kept on the record
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
