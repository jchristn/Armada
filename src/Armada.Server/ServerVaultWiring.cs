namespace Armada.Server
{
    using System;
    using Armada.Core.Services;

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
            components.SecretStore = new SecretStore(components.Database, components.Secrets);
            components.RevealScopes = new RevealScopeService(components.Database, components.Settings) { AccountChanges = components.AccountChanges };
            components.SecretReveals = new SecretRevealService(components.Database, components.SecretStore, components.Elevation, components.RevealScopes, components.Settings, components.Logging)
            {
                AccountChanges = components.AccountChanges,
                OnRevealed = reveal => components.WebSocketHub?.BroadcastSecretRevealed(reveal)
            };
            components.OutboundPolicy = new OutboundAddressPolicy(components.Database, components.Settings);
            // Tool servers (AG-6.10) name vault secrets and reach HTTP servers through the outbound policy.
            components.ToolServers = new ToolServerService(components.Database, components.Settings, components.SecretStore, components.OutboundPolicy,
                new ToolServers.AdmiralToolServerProbe(components.OutboundPolicy));
        }
    }
}
