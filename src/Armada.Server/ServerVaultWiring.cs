namespace Armada.Server
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Builds the vault's services (AG-4.1 to AG-4.3): the secret store, reveal scopes, the secret reveal and the outbound
    /// address policy. Called once the master key and the elevation service exist.
    /// </summary>
    internal static class ServerVaultWiring
    {
        /// <summary>
        /// Build the services into the components.
        /// </summary>
        /// <param name="components">Server components, with Database, Secrets, Elevation and AccountChanges set.</param>
        /// <exception cref="ArgumentNullException">Thrown when components is null.</exception>
        internal static void Wire(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            SecretStore store = new SecretStore(components.Database, components.Secrets);
            components.SecretStore = store;
            components.OutboundPolicy = new OutboundAddressPolicy(components.Database, components.Settings);
            HostSecretProvider host = new HostSecretProvider(new[] { components.Settings.DataDirectory });
            components.SecretProviders = new SecretProviderSet(null, new ISecretProvider[]
            {
                new StoredSecretProvider(store),
                host,
                new ExternalSecretProvider(),
                new LeasedSecretProvider(host, components.OutboundPolicy.SendAsync)
            });
            components.SettingsSecrets = new SettingsSecretService(components.Settings, store, components.SecretProviders, components.Logging);
            components.SettingsSecrets.OnValueChanged = path => Apply(components, path);
            HeldSecretService held = new HeldSecretService(components.Database, store, components.Logging)
            {
                OnRevealed = reveal => components.WebSocketHub?.BroadcastSecretRevealed(reveal),
                Send = (harborId, list, token) => components.HarborConnectionManager?.SendHeldSecretListAsync(harborId, list, token) ?? Task.CompletedTask
            };
            components.HeldSecrets = held;
            store.OnChanged = async (secret, token) =>
            {
                await components.SettingsSecrets.OnSecretChangedAsync(secret, token).ConfigureAwait(false);
                await held.ChangedAsync(secret, token).ConfigureAwait(false);
            };
            components.MasterKeyChange = new MasterKeyChangeService(components.Database, ((SecretProtector)components.Secrets).Keys, components.Logging);
            components.RevealScopes = new RevealScopeService(components.Database, components.Settings) { AccountChanges = components.AccountChanges };
            components.SecretReveals = new SecretRevealService(components.Database, components.SecretStore, components.Elevation, components.RevealScopes, components.Settings, components.Logging)
            {
                AccountChanges = components.AccountChanges,
                OnRevealed = reveal => components.WebSocketHub?.BroadcastSecretRevealed(reveal)
            };
            // Tool servers (AG-6.10) name vault secrets and reach HTTP servers through the outbound policy.
            components.ToolServers = new ToolServerService(components.Database, components.Settings, components.SecretStore, components.OutboundPolicy,
                new ToolServers.AdmiralToolServerProbe(components.OutboundPolicy));
        }

        /// <summary>
        /// At start: finish a change of the master key that was interrupted, and take the secrets out of the settings file.
        /// </summary>
        /// <param name="components">Server components, wired.</param>
        /// <returns>Task.</returns>
        internal static async Task StartAsync(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            try
            {
                await components.MasterKeyChange.ResumeAsync().ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                // Both keys are kept and every value opens. The next start tries again.
                components.Logging.Warn("[ServerVaultWiring] " + ex.Message);
            }

            await components.SettingsSecrets.StartAsync().ConfigureAwait(false);
        }

        private static async Task Apply(ArmadaServerComponents components, string path)
        {
            if (path.StartsWith("remoteControl.", StringComparison.Ordinal) && components.RemoteTunnel != null) await components.RemoteTunnel.ReloadAsync().ConfigureAwait(false);
            if (path.StartsWith("blackBox.", StringComparison.Ordinal) && components.BlackBox != null) await components.BlackBox.ApplySettingsChanged(components.Settings.BlackBox.Retention.Clone()).ConfigureAwait(false);
        }
    }
}
