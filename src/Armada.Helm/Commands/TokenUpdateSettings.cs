namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada token update</c>.
    /// </summary>
    public class TokenUpdateSettings : TokenIdSettings
    {
        /// <summary>
        /// Secrets the token may reveal.
        /// </summary>
        [Description("The secrets this personal token may reveal, comma separated names or ids; \"\" takes the right away. Tenant admins; asks for your password")]
        [CommandOption("--reveal <SECRETS>")]
        public string? Reveal { get; set; }
    }
}
