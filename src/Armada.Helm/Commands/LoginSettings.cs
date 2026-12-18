namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of <c>armada login</c>.
    /// </summary>
    public class LoginSettings : OutputSettings
    {
        /// <summary>
        /// Email to sign in with.
        /// </summary>
        [Description("Email to sign in with (asked for when left out)")]
        [CommandOption("--email <EMAIL>")]
        public string? Email { get; set; }

        /// <summary>
        /// Tenant to sign in to.
        /// </summary>
        [Description("Tenant id, when the email exists in more than one")]
        [CommandOption("--tenant <ID>")]
        public string? Tenant { get; set; }

        /// <summary>
        /// Sign in with a one-time code instead of a password.
        /// </summary>
        [Description("Sign in with the one-time code the Admiral printed, and set a password")]
        [CommandOption("--code")]
        public bool Code { get; set; } = false;
    }
}
