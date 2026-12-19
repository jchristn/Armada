namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Settings;

    /// <summary>
    /// Settings for the reset command.
    /// </summary>
    public class ResetSettings : OutputSettings
    {
        /// <summary>
        /// Skip confirmation prompt.
        /// </summary>
        [Description("The same as --yes")]
        [CommandOption("--force|-f")]
        public bool Force { get; set; } = false;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
