namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada guard show</c>.
    /// </summary>
    public class GuardShowSettings : OutputSettings
    {
        /// <summary>
        /// Employee ID or name.
        /// </summary>
        [Description("What applies to this employee (ID or name)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }
    }
}
