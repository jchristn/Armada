namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada token reveal</c>.
    /// </summary>
    public class TokenRevealSettings : OutputSettings
    {
        /// <summary>
        /// Credential id (crd_ prefix).
        /// </summary>
        [Description("Credential id (crd_ prefix)")]
        [CommandArgument(0, "<ID>")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Why the value is needed. It is recorded, and the owner of the token is told.
        /// </summary>
        [Description("Why the value is needed. It is recorded, and the owner of the token is told")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
