namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada token create</c>.
    /// </summary>
    public class TokenCreateSettings : OutputSettings
    {
        /// <summary>
        /// Kind: personal (default), harbor, harness or provisioning.
        /// </summary>
        [Description("Kind: personal (default), harbor (a Harbor token), harness or provisioning")]
        [CommandOption("--kind <KIND>")]
        public string? Kind { get; set; }

        /// <summary>
        /// Name of the token.
        /// </summary>
        [Description("Name of the token")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; }

        /// <summary>
        /// Harbor the credential belongs to.
        /// </summary>
        [Description("Harbor ID (hbr_...) the Harbor token belongs to; required with --kind harbor")]
        [CommandOption("--harbor <ID>")]
        public string? Harbor { get; set; }

        /// <summary>
        /// Owner, when an administrator creates it for somebody else (usr_ prefix).
        /// </summary>
        [Description("Owner, when an administrator creates it for somebody else (usr_ prefix)")]
        [CommandOption("--user <ID>")]
        public string? User { get; set; }

        /// <summary>
        /// Days until the token stops working (default: it does not).
        /// </summary>
        [Description("Days until the token stops working (default: it does not)")]
        [CommandOption("--days <DAYS>")]
        public int? Days { get; set; }

        /// <summary>
        /// Approvals the owner lends a harness token.
        /// </summary>
        [Description("Lend a harness token of yours these approvals, comma separated: Proposal, Deployment, MissionReview, CommandRequest. Asks for your password")]
        [CommandOption("--approve <KINDS>")]
        public string? Approve { get; set; }

        /// <summary>
        /// Secrets a personal token may reveal.
        /// </summary>
        [Description("Let a personal token reveal these secrets, comma separated names or ids. Tenant admins; asks for your password")]
        [CommandOption("--reveal <SECRETS>")]
        public string? Reveal { get; set; }
    }
}
