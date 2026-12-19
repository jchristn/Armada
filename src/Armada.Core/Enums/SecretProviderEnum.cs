namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the value of a secret comes from (AG-8.1, AG-8.2). The names of the outside providers are those of
    /// <see cref="WorkflowInputReferenceProviderEnum"/>. <see cref="SecretSourceEnum"/> groups them.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretProviderEnum
    {
        /// <summary>
        /// Armada stores the value, encrypted: in the Admiral's database, or on one Harbor's host.
        /// </summary>
        Stored,

        /// <summary>
        /// An environment variable that already exists on the host.
        /// </summary>
        EnvironmentVariable,

        /// <summary>
        /// A file that already exists on the host; its text is the value.
        /// </summary>
        FilePath,

        /// <summary>
        /// AWS Secrets Manager, read with the host's own AWS sign-in.
        /// </summary>
        AwsSecretsManager,

        /// <summary>
        /// Azure Key Vault, read with the host's own Azure sign-in.
        /// </summary>
        AzureKeyVaultSecret,

        /// <summary>
        /// HashiCorp Vault, read with the host's own Vault sign-in.
        /// </summary>
        HashiCorpVault,

        /// <summary>
        /// 1Password, read with the host's own 1Password sign-in.
        /// </summary>
        OnePassword,

        /// <summary>
        /// A command on the host that mints a credential for one run.
        /// </summary>
        LeaseCommand,

        /// <summary>
        /// A token endpoint that mints a credential for one run.
        /// </summary>
        LeaseTokenExchange
    }
}
