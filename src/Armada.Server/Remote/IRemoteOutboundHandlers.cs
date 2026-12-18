namespace Armada.Server.Remote
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Voltaic.A2A;

    /// <summary>
    /// The HTTP handlers remote employees are reached through, under the outbound address policy of their tenant, and the
    /// keys their signed Agent Cards are checked with. <see cref="VaultRemoteOutboundHandlers"/> implements it on the vault's
    /// policy (AG-4.3).
    /// </summary>
    public interface IRemoteOutboundHandlers
    {
        /// <summary>
        /// A handler that connects only to addresses the policy allows and follows no redirects.
        /// </summary>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The handler. The caller disposes it.</returns>
        Task<HttpMessageHandler> CreateHandlerAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// The keys a signed card under an endpoint is checked with, or null when none is trusted.
        /// </summary>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="endpoint">The agent's endpoint.</param>
        /// <param name="client">A client under the policy, to fetch a key set with.</param>
        /// <returns>The key resolver or null.</returns>
        IA2ACardKeyResolver? KeysFor(string? tenantId, Uri endpoint, HttpClient client);
    }
}
