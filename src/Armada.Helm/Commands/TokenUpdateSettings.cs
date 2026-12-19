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

        /// <summary>
        /// Approvals a harness token holds.
        /// </summary>
        [Description("The approvals this harness token holds, comma separated: Proposal, Deployment, MissionReview, CommandRequest; \"\" takes them all back. One it keeps keeps its vessel and expiry. Only its owner; asks for your password")]
        [CommandOption("--approve <KINDS>")]
        public string? Approve { get; set; }
    }
}
