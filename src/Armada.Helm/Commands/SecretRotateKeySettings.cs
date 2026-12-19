namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada secret rotate-key</c>.
    /// </summary>
    public class SecretRotateKeySettings : OutputSettings
    {
        /// <summary>
        /// Confirm.
        /// </summary>
        [Description("Confirm. Older database backups cannot be read without the key this discards")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; }
    }
}
