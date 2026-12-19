namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Where a record sends the secrets it names: which secrets, and the address or the commands that receive them. Read by
    /// <see cref="SecretDestinationRule"/>, which compares the record before and after a change.
    /// </summary>
    public sealed class SecretDestination
    {
        /// <summary>
        /// Secrets, each with the name it is handed over under.
        /// </summary>
        public IReadOnlyList<string> Secrets { get; }

        /// <summary>
        /// The address or the commands, one value for each part.
        /// </summary>
        public IReadOnlyList<string> Address { get; }

        private SecretDestination(IEnumerable<string> secrets, params string?[] address)
        {
            Secrets = secrets.ToList().AsReadOnly();
            Address = address.Select(a => a ?? String.Empty).ToList().AsReadOnly();
        }

        /// <summary>
        /// Where a notification endpoint sends its credential. Its own signing secret never leaves the Admiral.
        /// </summary>
        /// <param name="endpoint">Endpoint, with its credential as an id.</param>
        /// <returns>The destination.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the endpoint is null.</exception>
        public static SecretDestination Of(NotificationEndpoint endpoint)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            return new SecretDestination(One(endpoint.CredentialSecretId), endpoint.Url);
        }

        /// <summary>
        /// Where a tool server receives the secrets of its environment or its headers.
        /// </summary>
        /// <param name="server">Server, with its secrets as ids.</param>
        /// <returns>The destination.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the server is null.</exception>
        public static SecretDestination Of(ToolServer server)
        {
            ArgumentNullException.ThrowIfNull(server);
            return new SecretDestination(server.Environment.Concat(server.Headers).Select(r => r.Name + "=" + r.Secret),
                server.Transport.ToString(), server.Url, server.Command, Join(server.Arguments), Join(server.Hosts.OrderBy(h => h, StringComparer.Ordinal)));
        }

        /// <summary>
        /// Where a registry receives its key. Whether Armada pushes itself counts too, because otherwise a captain holds the key.
        /// </summary>
        /// <param name="registry">Registry, with its key as an id.</param>
        /// <returns>The destination.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the registry is null.</exception>
        public static SecretDestination Of(PackageRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            return new SecretDestination(One(registry.SecretId), registry.Url, registry.PublishUrl?.Trim(), registry.Brokered.ToString());
        }

        /// <summary>
        /// The commands of a workflow profile that receive the secrets it declares or was granted.
        /// </summary>
        /// <param name="profile">Profile.</param>
        /// <param name="granted">Ids of the secrets granted to the stored profile.</param>
        /// <returns>The destination.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static SecretDestination Of(WorkflowProfile profile, IEnumerable<string> granted)
        {
            ArgumentNullException.ThrowIfNull(profile);
            ArgumentNullException.ThrowIfNull(granted);
            IEnumerable<string> declared = profile.RequiredInputs.Where(IsSecret).Select(i => i.Provider + ":" + i.Key + "@" + i.EnvironmentName);
            List<string?> commands = new List<string?>
            {
                profile.LintCommand, profile.BuildCommand, profile.UnitTestCommand, profile.AbbreviatedUnitTestCommand, profile.IntegrationTestCommand,
                profile.E2ETestCommand, profile.MigrationCommand, profile.SecurityScanCommand, profile.PerformanceCommand, profile.PackageCommand,
                profile.DeploymentVerificationCommand, profile.RollbackVerificationCommand, profile.PublishArtifactCommand, profile.ReleaseVersioningCommand,
                profile.ChangelogGenerationCommand
            };
            commands.AddRange(profile.Environments.OrderBy(e => e.EnvironmentName, StringComparer.Ordinal).Select(e => Join(new[]
            {
                e.EnvironmentName, e.DeployCommand, e.RollbackCommand, e.SmokeTestCommand, e.HealthCheckCommand, e.DeploymentVerificationCommand, e.RollbackVerificationCommand
            })));
            return new SecretDestination(declared.Concat(granted.Select(g => "grant:" + g)), commands.ToArray());
        }

        /// <summary>
        /// Where a remote employee's agent receives its credential: its endpoint and the addresses its Agent Card names.
        /// </summary>
        /// <param name="agent">Agent, with its credential as an id.</param>
        /// <param name="addresses">Addresses of the card.</param>
        /// <returns>The destination.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static SecretDestination Of(RemoteAgent agent, IEnumerable<string> addresses)
        {
            ArgumentNullException.ThrowIfNull(agent);
            ArgumentNullException.ThrowIfNull(addresses);
            return new SecretDestination(One(agent.CredentialSecretId), agent.Endpoint, Join(addresses));
        }

        /// <summary>
        /// Whether an input names a secret, rather than a variable or a path that the host has anyway.
        /// </summary>
        /// <param name="input">Input.</param>
        /// <returns>True for a secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the input is null.</exception>
        public static bool IsSecret(WorkflowInputReference input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return input.Provider != WorkflowInputReferenceProviderEnum.EnvironmentVariable && input.Provider != WorkflowInputReferenceProviderEnum.FilePath && input.Provider != WorkflowInputReferenceProviderEnum.DirectoryPath;
        }

        private static IEnumerable<string> One(string? secretId)
        {
            return String.IsNullOrWhiteSpace(secretId) ? Array.Empty<string>() : new[] { secretId.Trim() };
        }

        private static string Join(IEnumerable<string?> values)
        {
            return String.Join('\u001f', values.Select(v => v ?? String.Empty));
        }
    }
}
