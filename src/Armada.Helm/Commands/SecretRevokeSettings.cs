namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for taking a secret grant back.
    /// </summary>
    public class SecretRevokeSettings : OutputSettings
    {
        /// <summary>
        /// Grant id (sgr_ prefix)
        /// </summary>
        [Description("Grant id (sgr_ prefix), as `armada secret grants` shows it")]
        [CommandArgument(0, "<GRANT>")]
        public string Grant { get; set; } = "";

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
