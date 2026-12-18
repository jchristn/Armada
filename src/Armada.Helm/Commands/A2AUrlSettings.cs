namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of the <c>armada a2a</c> commands that read one address.
    /// </summary>
    public class A2AUrlSettings : A2ASettings
    {
        /// <summary>
        /// The address.
        /// </summary>
        [Description("Address: an agent's URL (or its card's), a tenant's directory URL, or an employee's ID or name")]
        [CommandArgument(0, "<url>")]
        public string Url { get; set; } = string.Empty;

        /// <summary>
        /// Key set that verifies the card.
        /// </summary>
        [Description("Key set (JWKS) to verify the card's signature with; by default an Admiral's /a2a/{tenant}/.well-known/jwks.json")]
        [CommandOption("--jwks <URL>")]
        public string? KeySetUrl { get; set; }
    }
}
