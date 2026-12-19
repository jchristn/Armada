namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the org disconnect command.
    /// </summary>
    public class OrgDisconnectSettings : OutputSettings
    {
        /// <summary>
        /// Team connection ID.
        /// </summary>
        [Description("Team connection ID (tcn_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;
    }
}
