namespace Armada.Server.Remote
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;
    using Voltaic.A2A;

    /// <summary>
    /// Reaches remote employees under the vault's outbound address policy (AG-4.3): public addresses, and the private
    /// networks a tenant admin allowed for the tenant. A signed card under an https endpoint is checked with the key set its
    /// signature names, from that endpoint's own origin; extra keys can be trusted with <see cref="TrustedKeys"/>.
    /// </summary>
    public sealed class VaultRemoteOutboundHandlers : IRemoteOutboundHandlers
    {
        private readonly IOutboundAddressPolicy _Policy;

        /// <summary>
        /// Keys trusted for every endpoint besides the endpoint's own key set, or null.
        /// </summary>
        public IA2ACardKeyResolver? TrustedKeys { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="policy">The vault's outbound address policy.</param>
        /// <exception cref="ArgumentNullException">Thrown when policy is null.</exception>
        public VaultRemoteOutboundHandlers(IOutboundAddressPolicy policy)
        {
            _Policy = policy ?? throw new ArgumentNullException(nameof(policy));
        }

        /// <inheritdoc />
        public Task<HttpMessageHandler> CreateHandlerAsync(string? tenantId, CancellationToken token = default)
        {
            return _Policy.CreateHandlerAsync(tenantId, token);
        }

        /// <inheritdoc />
        public IA2ACardKeyResolver? KeysFor(string? tenantId, Uri endpoint, HttpClient client)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            if (TrustedKeys != null) return TrustedKeys;
            if (endpoint.Scheme != Uri.UriSchemeHttps) return null;
            return new A2AJwksCardKeyResolver(client, endpoint.GetLeftPart(UriPartial.Authority));
        }
    }
}
