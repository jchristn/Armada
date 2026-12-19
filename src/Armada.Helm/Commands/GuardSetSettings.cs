namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada guard set</c>.
    /// </summary>
    public class GuardSetSettings : OutputSettings
    {
        /// <summary>
        /// Name of the limit.
        /// </summary>
        [Description("Limit to change, for example lineageWork; armada guard show lists them")]
        [CommandArgument(0, "<setting>")]
        public string Setting { get; set; } = string.Empty;

        /// <summary>
        /// The new limit.
        /// </summary>
        [Description("The new limit")]
        [CommandArgument(1, "[limit]")]
        public long? Limit { get; set; }

        /// <summary>
        /// Switch the guard off.
        /// </summary>
        [Description("Switch the guard off")]
        [CommandOption("--off")]
        public bool Off { get; set; }

        /// <summary>
        /// Switch the guard on.
        /// </summary>
        [Description("Switch the guard on")]
        [CommandOption("--on")]
        public bool On { get; set; }

        /// <summary>
        /// Remove the limit.
        /// </summary>
        [Description("Remove this limit, so that the one above it applies")]
        [CommandOption("--default")]
        public bool Default { get; set; }

        /// <summary>
        /// Employee ID or name.
        /// </summary>
        [Description("For the team of this executive (ID or name)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }
    }
}
