namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada profile remove</c>.
    /// </summary>
    public class ProfileRemoveSettings : ProfileNameSettings
    {
        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
