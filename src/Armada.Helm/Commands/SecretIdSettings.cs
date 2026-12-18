namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a command that names one secret.
    /// </summary>
    public class SecretIdSettings : OutputSettings
    {
        /// <summary>
        /// Secret name or id.
        /// </summary>
        [Description("Secret name or id (sec_ prefix)")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";
    }
}
