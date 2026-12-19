namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Says whether an input that a workflow profile declares exists on the host that runs the profile's commands (AG-8.6).
    /// Variables, files and directories are looked up there; a secret is asked of the provider that holds it, whose answer never
    /// carries the value. Thread safe.
    /// </summary>
    public sealed class WorkflowInputCheck
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretProvider? _Provider;
        private readonly SecretGrantChain _Chain;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="provider">Reads the references of the Admiral's host, or null when there is no vault.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public WorkflowInputCheck(DatabaseDriver database, ISecretProvider? provider)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Provider = provider;
            _Chain = new SecretGrantChain(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Look for an input.
        /// </summary>
        /// <param name="tenantId">Tenant of the vessel.</param>
        /// <param name="input">Input.</param>
        /// <param name="harbor">The Harbor that runs the commands, or null for the Admiral's host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when it is there, else what is missing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when input is null.</exception>
        public async Task<string?> FindProblemAsync(string tenantId, WorkflowInputReference input, VesselHost? harbor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(input);
            string where = harbor == null ? "" : " on Harbor " + harbor.HarborName;
            switch (input.Provider)
            {
                case WorkflowInputReferenceProviderEnum.EnvironmentVariable:
                    if (LaunchEnvironment.IsArmadas(input.Key)) return "Environment variable '" + input.Key + "' is one of Armada's own, which no check inherits. Give it another name.";
                    bool set = harbor == null
                        ? !String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(input.Key))
                        : await ProbeAsync(harbor, "printenv \"$1\" >/dev/null", input.Key, token).ConfigureAwait(false);
                    return set ? null : "Environment variable '" + input.Key + "' is not set for the Armada process" + where + ".";
                case WorkflowInputReferenceProviderEnum.FilePath:
                    bool file = harbor == null ? File.Exists(input.Key) : await ProbeAsync(harbor, "test -f \"$1\"", input.Key, token).ConfigureAwait(false);
                    return file ? null : "File path '" + input.Key + "' does not exist" + where + ".";
                case WorkflowInputReferenceProviderEnum.DirectoryPath:
                    bool directory = harbor == null ? Directory.Exists(input.Key) : await ProbeAsync(harbor, "test -d \"$1\"", input.Key, token).ConfigureAwait(false);
                    return directory ? null : "Directory path '" + input.Key + "' does not exist" + where + ".";
                default:
                    return await FindSecretProblemAsync(tenantId, input, harbor, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Whether a check of a profile is handed a secret that the profile declares.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="workflowProfileId">Profile.</param>
        /// <param name="input">Input.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the profile holds an active grant of it. Also true for an input that is not a secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when input is null.</exception>
        public async Task<bool> IsGrantedAsync(string tenantId, string workflowProfileId, WorkflowInputReference input, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(input);
            SecretReference? reference = IsSecret(input) ? SecretReference.FromWorkflowInput(input) : null;
            if (reference == null) return true;
            List<SecretGrant> grants = await _Database.SecretGrants.ListByWorkflowProfileAsync(tenantId, workflowProfileId, token).ConfigureAwait(false);
            foreach (SecretGrant grant in grants)
            {
                Secret? secret = await _Database.VaultSecrets.ReadAsync(tenantId, grant.SecretId, token).ConfigureAwait(false);
                if (secret != null && SecretGrantChain.Names(reference, secret) && await _Chain.ReadStateAsync(grant, DateTime.UtcNow, token).ConfigureAwait(false) == SecretGrantStateEnum.Active) return true;
            }

            return false;
        }

        /// <summary>
        /// Whether an input names a secret, rather than a variable or a path that the host has anyway.
        /// </summary>
        /// <param name="input">Input.</param>
        /// <returns>True for a secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when input is null.</exception>
        public static bool IsSecret(WorkflowInputReference input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return input.Provider != WorkflowInputReferenceProviderEnum.EnvironmentVariable && input.Provider != WorkflowInputReferenceProviderEnum.FilePath && input.Provider != WorkflowInputReferenceProviderEnum.DirectoryPath;
        }

        #endregion

        #region Private-Methods

        private async Task<string?> FindSecretProblemAsync(string tenantId, WorkflowInputReference input, VesselHost? harbor, CancellationToken token)
        {
            SecretReference? reference = SecretReference.FromWorkflowInput(input);
            if (reference == null) return "Required input '" + input.Key + "' uses an unknown provider.";
            if (input.Provider == WorkflowInputReferenceProviderEnum.VaultSecret)
            {
                Secret? secret = await _Database.VaultSecrets.ReadByNameAsync(tenantId, input.Key, token).ConfigureAwait(false) ?? await _Database.VaultSecrets.ReadAsync(tenantId, input.Key, token).ConfigureAwait(false);
                if (secret == null) return "The vault holds no secret '" + input.Key + "'.";
                if (secret.ExpiresUtc.HasValue && secret.ExpiresUtc.Value <= DateTime.UtcNow) return "The secret '" + secret.Name + "' has expired.";
                if (secret.HarborId != null)
                    return secret.HarborId == harbor?.HarborId ? null : "The secret '" + secret.Name + "' lives on Harbor " + secret.HarborId + ", and this check runs on " + (harbor == null ? "the Admiral's host" : "Harbor " + harbor.HarborId) + ".";
                reference = secret.ToReference();
            }
            else if (harbor != null)
            {
                // Its tool and its sign-in are on that computer, and only a delivery asks for it there.
                return null;
            }

            if (_Provider == null) return "This Admiral has no vault, so '" + input.Key + "' cannot be read.";
            SecretResolution found = await _Provider.CheckAsync(reference, new SecretResolutionContext { TenantId = tenantId }, token).ConfigureAwait(false);
            return found.IsAvailable ? null : found.Message ?? "'" + input.Key + "' could not be read.";
        }

        private static async Task<bool> ProbeAsync(VesselHost host, string script, string argument, CancellationToken token)
        {
            try
            {
                HostCommandRequest request;
                if (host.IsWindows())
                {
                    bool variable = script.StartsWith("printenv", StringComparison.Ordinal);
                    request = new HostCommandRequest { Executable = "cmd.exe", Arguments = variable ? new List<string> { "/c", "if", "defined", argument, "(exit 0)", "else", "(exit 1)" } : new List<string> { "/c", "if", "exist", argument, "(exit 0)", "else", "(exit 1)" } };
                }
                else
                {
                    request = new HostCommandRequest { Executable = "/bin/sh", Arguments = new List<string> { "-lc", script, "sh", argument } };
                }

                request.WorkingDirectory = host.WorkingDirectory;
                request.TimeoutMs = 15000;
                request.ExpectedExitCodes = new List<int> { 1 };
                return (await host.Commands.RunAsync(request, token).ConfigureAwait(false)).Success;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException || ex is IOException)
            {
                return false;
            }
        }

        #endregion
    }
}
