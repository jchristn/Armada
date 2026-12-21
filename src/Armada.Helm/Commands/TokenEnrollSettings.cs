namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada token enroll</c>.
    /// </summary>
    public class TokenEnrollSettings : OutputSettings
    {
        /// <summary>
        /// Name of the token.
        /// </summary>
        [Description("Name of the token")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; }

        /// <summary>
        /// Harbor the credential belongs to.
        /// </summary>
        [Description("Harbor ID (hbr_...): the code then yields a Harbor token for it")]
        [CommandOption("--harbor <ID>")]
        public string? Harbor { get; set; }

        /// <summary>
        /// Owner, when an administrator creates it for somebody else (usr_ prefix).
        /// </summary>
        [Description("Owner, when an administrator creates it for somebody else (usr_ prefix)")]
        [CommandOption("--user <ID>")]
        public string? User { get; set; }

        /// <summary>
        /// Hours the code works (default: 24).
        /// </summary>
        [Description("Hours the code works (default: 24)")]
        [CommandOption("--hours <HOURS>")]
        public int? Hours { get; set; }

        /// <summary>
        /// Exchange a code on this machine, read from the terminal or from stdin, and keep the token.
        /// </summary>
        [Description("Exchange a code on this machine, read from the terminal or from stdin, and keep the token")]
        [CommandOption("--redeem")]
        public bool Redeem { get; set; } = false;
    }
}
