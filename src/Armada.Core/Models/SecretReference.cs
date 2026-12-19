namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Says where the value of a secret is, and never what it is (AG-8.2). An <see cref="Services.Interfaces.ISecretProvider"/>
    /// on the host that will use the value resolves it.
    /// </summary>
    public class SecretReference
    {
        #region Public-Members

        /// <summary>
        /// Where the value comes from.
        /// </summary>
        public SecretProviderEnum Provider { get; set; } = SecretProviderEnum.Stored;

        /// <summary>
        /// The group <see cref="Provider"/> belongs to.
        /// </summary>
        [JsonIgnore]
        public SecretSourceEnum Source
        {
            get { return SourceOf(Provider); }
        }

        /// <summary>
        /// The vault secret this reference came from (sec_), or null for a reference written straight into a workflow profile.
        /// Required when <see cref="Provider"/> is <see cref="SecretProviderEnum.Stored"/>.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// Name of the secret, for messages, or null.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// The Harbor whose host holds the value or resolves the reference (hbr_), or null for the Admiral's own host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// What the provider looks up: a variable name, a path, an AWS secret id or ARN, an Azure secret identifier
        /// (https://vault.vault.azure.net/secrets/name), a Vault path, a 1Password reference (op://vault/item/field), the
        /// program of a lease command or the address of a token endpoint. Null for a stored secret.
        /// </summary>
        public string? Key { get; set; } = null;

        /// <summary>
        /// The field to take when the provider's answer is a JSON object or has several fields, or null for the whole value.
        /// </summary>
        public string? Field { get; set; } = null;

        /// <summary>
        /// How a lease is minted, or null when <see cref="Source"/> is not <see cref="SecretSourceEnum.Leased"/>.
        /// </summary>
        public SecretLeaseOptions? Lease { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The group a provider belongs to.
        /// </summary>
        /// <param name="provider">Provider.</param>
        /// <returns>The group.</returns>
        public static SecretSourceEnum SourceOf(SecretProviderEnum provider)
        {
            switch (provider)
            {
                case SecretProviderEnum.Stored: return SecretSourceEnum.Stored;
                case SecretProviderEnum.EnvironmentVariable:
                case SecretProviderEnum.FilePath: return SecretSourceEnum.Host;
                case SecretProviderEnum.LeaseCommand:
                case SecretProviderEnum.LeaseTokenExchange: return SecretSourceEnum.Leased;
                default: return SecretSourceEnum.External;
            }
        }

        /// <summary>
        /// The reference a workflow input stands for.
        /// </summary>
        /// <param name="input">Workflow input.</param>
        /// <returns>The reference, or null for a directory, which is a plain input and holds no value.</returns>
        /// <exception cref="ArgumentNullException">The input is null.</exception>
        public static SecretReference? FromWorkflowInput(WorkflowInputReference input)
        {
            ArgumentNullException.ThrowIfNull(input);
            SecretProviderEnum provider;
            switch (input.Provider)
            {
                case WorkflowInputReferenceProviderEnum.EnvironmentVariable: provider = SecretProviderEnum.EnvironmentVariable; break;
                case WorkflowInputReferenceProviderEnum.FilePath: provider = SecretProviderEnum.FilePath; break;
                case WorkflowInputReferenceProviderEnum.AwsSecretsManager: provider = SecretProviderEnum.AwsSecretsManager; break;
                case WorkflowInputReferenceProviderEnum.AzureKeyVaultSecret: provider = SecretProviderEnum.AzureKeyVaultSecret; break;
                case WorkflowInputReferenceProviderEnum.HashiCorpVault: provider = SecretProviderEnum.HashiCorpVault; break;
                case WorkflowInputReferenceProviderEnum.VaultSecret: return new SecretReference { Provider = SecretProviderEnum.Stored, Name = input.Key };
                case WorkflowInputReferenceProviderEnum.OnePassword: provider = SecretProviderEnum.OnePassword; break;
                default: return null;
            }

            return new SecretReference { Provider = provider, Key = input.Key };
        }

        /// <summary>
        /// The reference in words, for a message or a log.
        /// </summary>
        /// <returns>Text that says where the value is.</returns>
        public override string ToString()
        {
            string what = Provider == SecretProviderEnum.Stored ? (Name ?? SecretId ?? "secret") : Provider + " " + Key;
            return HarborId == null ? what : what + " on " + HarborId;
        }

        #endregion
    }
}
