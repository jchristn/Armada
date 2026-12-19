namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada consult show</c>.
    /// </summary>
    public class ConsultShowSettings : OutputSettings
    {
        /// <summary>
        /// Consult ID (cns_...).
        /// </summary>
        [Description("Consult ID (cns_...)")]
        [CommandArgument(0, "<consult>")]
        public string Id { get; set; } = "";
    }
}
