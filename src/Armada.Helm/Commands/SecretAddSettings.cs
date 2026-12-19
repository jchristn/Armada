namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada secret add</c>.
    /// </summary>
    public class SecretAddSettings : SecretValueSettings
    {
        /// <summary>
        /// Kind.
        /// </summary>
        [Description("Kind: Token (default), Password, RegistryKey, File, KeyPair, SigningKey, WebhookSecret, PeerCredential or Other")]
        [CommandOption("--kind <KIND>")]
        public string? Kind { get; set; }

        /// <summary>
        /// The Harbor that holds the value.
        /// </summary>
        [Description("Keep the value only on the computer of this Harbor (hbr_). You enter it there, not here")]
        [CommandOption("--harbor <ID>")]
        public string? Harbor { get; set; }

        /// <summary>
        /// Where the value comes from.
        /// </summary>
        [Description("Where the value comes from: Stored (default), EnvironmentVariable, FilePath, AwsSecretsManager, AzureKeyVaultSecret, HashiCorpVault, OnePassword, LeaseCommand or LeaseTokenExchange")]
        [CommandOption("--provider <PROVIDER>")]
        public string? Provider { get; set; }

        /// <summary>
        /// What the provider looks up.
        /// </summary>
        [Description("What the provider looks up: a variable, a path, the name at the secret manager, a program or a token endpoint")]
        [CommandOption("--key <KEY>")]
        public string? Key { get; set; }

        /// <summary>
        /// The field of the provider's answer.
        /// </summary>
        [Description("The field of the provider's answer that is the value")]
        [CommandOption("--field <FIELD>")]
        public string? Field { get; set; }

        /// <summary>
        /// Replace the value of an existing secret instead of creating one.
        /// </summary>
        [Description("Replace the value of the secret of that name instead of creating one. The same as armada secret replace")]
        [CommandOption("--replace")]
        public bool Replace { get; set; }
    }
}
