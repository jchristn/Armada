namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada notify add</c>.
    /// </summary>
    public class NotifyAddSettings : NotifyWriteSettings
    {
        /// <summary>
        /// Name.
        /// </summary>
        [Description("Endpoint name")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Address.
        /// </summary>
        [Description("http or https address Armada posts to")]
        [CommandArgument(1, "<url>")]
        public string Url { get; set; } = string.Empty;
    }
}
