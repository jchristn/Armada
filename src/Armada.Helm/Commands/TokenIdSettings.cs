namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada token revoke</c>.
    /// </summary>
    public class TokenIdSettings : OutputSettings
    {
        /// <summary>
        /// Credential id (crd_ prefix).
        /// </summary>
        [Description("Credential id (crd_ prefix)")]
        [CommandArgument(0, "<ID>")]
        public string Id { get; set; } = "";
    }
}
