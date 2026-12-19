namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada token rotate</c>.
    /// </summary>
    public class TokenRotateSettings : OutputSettings
    {
        /// <summary>
        /// Credential id (crd_ prefix).
        /// </summary>
        [Description("Credential id (crd_ prefix)")]
        [CommandArgument(0, "[ID]")]
        public string? Id { get; set; }

        /// <summary>
        /// Replace every token a 1.x release issued.
        /// </summary>
        [Description("Replace every token a 1.x release issued")]
        [CommandOption("--issued-before-upgrade")]
        public bool IssuedBeforeUpgrade { get; set; } = false;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
