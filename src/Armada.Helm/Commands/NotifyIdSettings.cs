namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a command that names one notification endpoint.
    /// </summary>
    public class NotifyIdSettings : OutputSettings
    {
        /// <summary>
        /// Endpoint id.
        /// </summary>
        [Description("Endpoint ID (nep_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;
    }
}
