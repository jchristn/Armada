namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada registry remove</c>.
    /// </summary>
    public class RegistryRemoveSettings : RegistryIdSettings
    {
        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
