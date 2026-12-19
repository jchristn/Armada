namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a secret may say (AG-8.1, AG-8.2): its name, description, value and the reference it carries. Every refusal is an
    /// <see cref="ArgumentException"/> whose message a person can act on and which never repeats a value. Stateless and thread safe.
    /// </summary>
    public static class SecretRules
    {
        #region Private-Members

        private static readonly Regex _Variable = new Regex("^[A-Za-z_][A-Za-z0-9_]{0,255}$", RegexOptions.CultureInvariant);
        private static readonly Regex _AzureSecret = new Regex("^https://[A-Za-z0-9-]+\\.vault\\.(azure\\.net|azure\\.cn|usgovcloudapi\\.net|microsoftazure\\.de)/secrets/[A-Za-z0-9-]+(/[A-Za-z0-9]+)?$", RegexOptions.CultureInvariant);
        private static readonly Regex _OnePassword = new Regex("^op://[^/\\r\\n]+/[^/\\r\\n]+/[^\\r\\n]+$", RegexOptions.CultureInvariant);
        private static readonly Regex _Plain = new Regex("^[A-Za-z0-9][A-Za-z0-9/_+=.@:-]*$", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check a name and trim it.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The name to store.</returns>
        /// <exception cref="ArgumentException">The name is not accepted.</exception>
        public static string CheckName(string? name)
        {
            string trimmed = (name ?? String.Empty).Trim();
            if (!Secret.IsValidName(trimmed))
                throw new ArgumentException("Name is required: at most " + Secret.MaxNameLength + " letters, digits, dots, dashes and underscores, not starting with " + Constants.SecretIdPrefix + ".", nameof(name));
            return trimmed;
        }

        /// <summary>
        /// Whether a name is one that Armada gives to the key of a model endpoint or the token of a vessel, so that no other
        /// secret may take it.
        /// </summary>
        /// <param name="name">Name, or null.</param>
        /// <returns>True for such a name.</returns>
        public static bool IsRecordName(string? name)
        {
            return Armada.Core.Database.EntitySecrets.IsRecordName(name);
        }

        /// <summary>
        /// Check a description and trim it.
        /// </summary>
        /// <param name="description">Description, or null.</param>
        /// <returns>The description to store, or null for none.</returns>
        /// <exception cref="ArgumentException">The description is too long.</exception>
        public static string? CheckDescription(string? description)
        {
            string? trimmed = String.IsNullOrWhiteSpace(description) ? null : description.Trim();
            if (trimmed != null && trimmed.Length > Secret.MaxDescriptionLength) throw new ArgumentException("Description has at most " + Secret.MaxDescriptionLength + " characters.", nameof(description));
            return trimmed;
        }

        /// <summary>
        /// Check that a value can be stored.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <exception cref="ArgumentException">The value is missing or too long.</exception>
        public static void CheckValue(string? value)
        {
            if (String.IsNullOrEmpty(value)) throw new ArgumentException("Value is required.", nameof(value));
            if (value.Length > Secret.MaxValueLength) throw new ArgumentException("Value has at most " + Secret.MaxValueLength + " characters.", nameof(value));
        }

        /// <summary>
        /// Check a value a person writes: it also has to be long enough to be taken out of logs.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <exception cref="ArgumentException">The value is not accepted.</exception>
        public static void CheckWrittenValue(string? value)
        {
            CheckValue(value);
            if (value!.Trim().Length < Secret.MinValueLength)
                throw new ArgumentException("Value has at least " + Secret.MinValueLength + " characters. A shorter one cannot be removed from logs and output safely.", nameof(value));
        }

        /// <summary>
        /// Check where a secret's value comes from.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        /// <exception cref="ArgumentException">The reference is not usable.</exception>
        public static void CheckReference(Secret secret)
        {
            ArgumentNullException.ThrowIfNull(secret);
            CheckReference(secret.ToReference());
        }

        /// <summary>
        /// Check a reference.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <exception cref="ArgumentNullException">The reference is missing.</exception>
        /// <exception cref="ArgumentException">The reference is not usable.</exception>
        public static void CheckReference(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            SecretSourceEnum source = reference.Source;
            if (source != SecretSourceEnum.Leased && reference.Lease != null) throw new ArgumentException("Lease is only for the providers LeaseCommand and LeaseTokenExchange.");
            if (source == SecretSourceEnum.Stored)
            {
                if (!String.IsNullOrWhiteSpace(reference.Key) || !String.IsNullOrWhiteSpace(reference.Field)) throw new ArgumentException("A stored secret has no ReferenceKey or ReferenceField. Choose a Provider, or leave them out.");
                return;
            }

            string key = (reference.Key ?? String.Empty).Trim();
            if (key.Length == 0) throw new ArgumentException("ReferenceKey is required for the provider " + reference.Provider + ".");
            CheckText(key, "ReferenceKey");
            CheckText(reference.Field, "ReferenceField");
            switch (reference.Provider)
            {
                case SecretProviderEnum.EnvironmentVariable:
                    if (!_Variable.IsMatch(key)) throw new ArgumentException("ReferenceKey is the name of an environment variable: letters, digits and underscores.");
                    if (key.StartsWith("ARMADA_", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Armada's own variables cannot be used as secrets.");
                    break;
                case SecretProviderEnum.FilePath:
                    if (!IsRooted(key)) throw new ArgumentException("ReferenceKey is the full path of a file on the host.");
                    break;
                case SecretProviderEnum.AzureKeyVaultSecret:
                    if (!_AzureSecret.IsMatch(key)) throw new ArgumentException("ReferenceKey is the identifier of an Azure Key Vault secret, for example https://my-vault.vault.azure.net/secrets/npm-token.");
                    break;
                case SecretProviderEnum.OnePassword:
                    if (!_OnePassword.IsMatch(key)) throw new ArgumentException("ReferenceKey is a 1Password reference: op://vault/item/field.");
                    break;
                case SecretProviderEnum.AwsSecretsManager:
                case SecretProviderEnum.HashiCorpVault:
                    if (!_Plain.IsMatch(key)) throw new ArgumentException("ReferenceKey is a name or path of letters, digits and / _ + = . @ : -, starting with a letter or digit.");
                    break;
                case SecretProviderEnum.LeaseCommand:
                    if (!IsRooted(key)) throw new ArgumentException("ReferenceKey is the full path of the program that mints the credential.");
                    break;
                case SecretProviderEnum.LeaseTokenExchange:
                    CheckUrl(key, "ReferenceKey");
                    if (reference.Lease == null || String.IsNullOrWhiteSpace(reference.Lease.SubjectKey)) throw new ArgumentException("Lease.SubjectKey is required: the variable or file on the host that holds the credential to trade in.");
                    break;
            }

            if (reference.Lease != null) CheckLease(reference.Lease);
        }

        #endregion

        #region Private-Methods

        private static void CheckLease(SecretLeaseOptions lease)
        {
            foreach (string argument in new List<string>(lease.Arguments ?? new List<string>()).ToArray()) CheckText(argument, "Lease.Arguments");
            foreach (string argument in new List<string>(lease.RevokeArguments ?? new List<string>()).ToArray()) CheckText(argument, "Lease.RevokeArguments");
            CheckText(lease.Audience, "Lease.Audience");
            CheckText(lease.Scope, "Lease.Scope");
            CheckText(lease.SubjectKey, "Lease.SubjectKey");
            if (!String.IsNullOrWhiteSpace(lease.RevokeCommand) && !IsRooted(lease.RevokeCommand)) throw new ArgumentException("Lease.RevokeCommand is the full path of a program.");
            if (!String.IsNullOrWhiteSpace(lease.RevocationUrl)) CheckUrl(lease.RevocationUrl, "Lease.RevocationUrl");
            if (String.IsNullOrWhiteSpace(lease.SubjectKey)) return;
            if (lease.SubjectProvider != SecretProviderEnum.EnvironmentVariable && lease.SubjectProvider != SecretProviderEnum.FilePath) throw new ArgumentException("Lease.SubjectProvider is EnvironmentVariable or FilePath.");
            CheckReference(new SecretReference { Provider = lease.SubjectProvider, Key = lease.SubjectKey });
        }

        private static void CheckText(string? text, string field)
        {
            if (text == null) return;
            if (text.Length > Secret.MaxReferenceLength) throw new ArgumentException(field + " has at most " + Secret.MaxReferenceLength + " characters.");
            foreach (char c in text)
                if (Char.IsControl(c)) throw new ArgumentException(field + " has no line breaks or control characters.");
        }

        private static void CheckUrl(string text, string field)
        {
            bool ok = Uri.TryCreate(text, UriKind.Absolute, out Uri? url) && String.IsNullOrEmpty(url.UserInfo)
                && (url.Scheme == Uri.UriSchemeHttps || (url.Scheme == Uri.UriSchemeHttp && url.IsLoopback));
            if (!ok) throw new ArgumentException(field + " is an https address without a user name.");
        }

        // The host may run another operating system than this process, so both forms are accepted.
        private static bool IsRooted(string path)
        {
            return path.StartsWith('/') || path.StartsWith("\\\\", StringComparison.Ordinal)
                || (path.Length > 2 && Char.IsAsciiLetter(path[0]) && path[1] == ':' && (path[2] == '\\' || path[2] == '/'));
        }

        #endregion
    }
}
