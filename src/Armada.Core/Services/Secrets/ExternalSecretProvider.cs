namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Asks AWS Secrets Manager, Azure Key Vault, HashiCorp Vault or 1Password through its command line, signed in as this host
    /// is (AG-8.2). Armada keeps no credential for them and no copy of the value. What the program printed as an error is never
    /// repeated, because it could hold part of a secret. Stateless and thread safe.
    /// </summary>
    public sealed class ExternalSecretProvider : ISecretProvider
    {
        #region Private-Members

        private static readonly string[] _MissingWords = new[] { "notfound", "not found", "no value found", "isn't an item", "isn't a vault", "does not exist", "not present" };
        private static readonly string[] _DeniedWords = new[] { "denied", "unauthorized", "forbidden", "expired", "login", "log in", "sign in", "signed in", "signin", "credentials", "not authorized", "permission" };
        private readonly SecretToolPaths _Tools;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="tools">Programs of this host. Null uses their usual names.</param>
        public ExternalSecretProvider(SecretToolPaths? tools = null)
        {
            _Tools = tools ?? new SecretToolPaths();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            return reference.Source == SecretSourceEnum.External;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            SecretResolution resolved = await ResolveAsync(reference, context, token).ConfigureAwait(false);
            return resolved.IsAvailable ? SecretResolution.Present(reference) : resolved;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            try
            {
                SecretRules.CheckReference(reference);
            }
            catch (ArgumentException ex)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, ex.Message);
            }

            string key = reference.Key!.Trim();
            string program;
            string signIn;
            List<string> arguments;
            bool json = false;
            switch (reference.Provider)
            {
                case SecretProviderEnum.AwsSecretsManager:
                    program = _Tools.Aws;
                    signIn = "aws sso login or aws configure";
                    arguments = new List<string> { "secretsmanager", "get-secret-value", "--secret-id", key, "--query", "SecretString", "--output", "json" };
                    json = true;
                    break;
                case SecretProviderEnum.AzureKeyVaultSecret:
                    program = _Tools.Azure;
                    signIn = "az login";
                    arguments = new List<string> { "keyvault", "secret", "show", "--id", key, "--query", "value", "--output", "json" };
                    json = true;
                    break;
                case SecretProviderEnum.HashiCorpVault:
                    program = _Tools.HashiCorpVault;
                    signIn = "vault login";
                    arguments = new List<string> { "kv", "get", "-field=" + (String.IsNullOrWhiteSpace(reference.Field) ? "value" : reference.Field.Trim()), key };
                    break;
                default:
                    program = _Tools.OnePassword;
                    signIn = "op signin";
                    arguments = new List<string> { "read", "--no-newline", key };
                    break;
            }

            string? found = SecretCommand.Find(program);
            if (found == null) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.ToolMissing, "The program " + program + " is not installed on this host.");
            ProcessResult result = await SecretCommand.RunAsync(found, arguments, null, _Tools.TimeoutMs, token).ConfigureAwait(false);
            if (result.ExitCode != 0) return Failed(reference, program, signIn, result);

            string? value = json ? FromJson(result.StdOut, reference.Field) : result.StdOut.TrimEnd('\r', '\n');
            if (String.IsNullOrEmpty(value))
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, reference + " has no text value" + (String.IsNullOrWhiteSpace(reference.Field) ? "." : " in the field " + reference.Field + "."));
            return value.Length > Secret.MaxValueLength
                ? SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, reference + " is larger than " + Secret.MaxValueLength + " characters.")
                : SecretResolution.Resolved(reference, value);
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            return Task.FromResult(true);
        }

        #endregion

        #region Private-Methods

        private static SecretResolution Failed(SecretReference reference, string program, string signIn, ProcessResult result)
        {
            string error = result.StdErr.ToLowerInvariant();
            if (_MissingWords.Any(word => error.Contains(word, StringComparison.Ordinal)))
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, program + " found no secret under " + reference.Key + ".");
            if (_DeniedWords.Any(word => error.Contains(word, StringComparison.Ordinal)))
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.AccessDenied, program + " may not read " + reference.Key + " on this host. Sign in there with " + signIn + ", or give its account access.");
            return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, program + " did not return " + reference.Key + " (exit code " + result.ExitCode + "). Run it on this host to see why.");
        }

        private static string? FromJson(string output, string? field)
        {
            try
            {
                string? value = JsonSerializer.Deserialize<string>(output);
                if (value == null || String.IsNullOrWhiteSpace(field)) return value;
                return (JsonNode.Parse(value) as JsonObject)?[field.Trim()]?.ToString();
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
