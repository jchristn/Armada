namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada secret add</c>.
    /// </summary>
    public class SecretAddSettings : OutputSettings
    {
        /// <summary>
        /// Name of the secret.
        /// </summary>
        [Description("Name: letters, digits, dot, dash and underscore")]
        [CommandArgument(0, "<NAME>")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Kind.
        /// </summary>
        [Description("Kind: Token (default), Password, SigningKey, WebhookSecret, PeerCredential or Other")]
        [CommandOption("--kind <KIND>")]
        public string? Kind { get; set; }

        /// <summary>
        /// Description.
        /// </summary>
        [Description("What the secret is for")]
        [CommandOption("--description <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// File to read the value from.
        /// </summary>
        [Description("Read the value from this file. Without it the value is read from standard input, or asked for without echo")]
        [CommandOption("--from-file <PATH>")]
        public string? FromFile { get; set; }

        /// <summary>
        /// Replace the value of an existing secret instead of creating one.
        /// </summary>
        [Description("Replace the value of the secret of that name instead of creating one")]
        [CommandOption("--replace")]
        public bool Replace { get; set; }
    }
}
