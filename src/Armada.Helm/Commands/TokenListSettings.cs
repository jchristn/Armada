namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada token list</c>.
    /// </summary>
    public class TokenListSettings : OutputSettings
    {
        /// <summary>
        /// Show sessions too.
        /// </summary>
        [Description("Show sessions too")]
        [CommandOption("--sessions")]
        public bool Sessions { get; set; } = false;
    }
}
