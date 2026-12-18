namespace Armada.Core.Services.Interfaces
{
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The one policy for everything the Admiral fetches or posts on an agent's or a stranger's say (AG-4.3): an Agent Card
    /// fetch, an A2A push, a notification endpoint, a tool server URL, a registry probe. It refuses loopback, private and
    /// link-local addresses unless a tenant admin allowed the network, connects only to an address it checked, and follows no
    /// redirect to an address it would refuse. On a hosted Admiral no tenant can open a private address. A refusal is
    /// <c>OutboundUrlRefused</c>.
    /// </summary>
    public interface IOutboundAddressPolicy
    {
        /// <summary>
        /// Why a URL is refused for a tenant, resolving its host name, or null when it is allowed.
        /// </summary>
        /// <param name="tenantId">Tenant the request is made for, or null for none (nothing private is allowed then).</param>
        /// <param name="url">URL.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null.</returns>
        Task<string?> CheckAsync(string? tenantId, string? url, CancellationToken token = default);

        /// <summary>
        /// Refuse a URL that <see cref="CheckAsync"/> refuses.
        /// </summary>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="url">URL.</param>
        /// <param name="field">The field that held the URL, for the error, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="OutboundUrlRefusedException">The URL is refused.</exception>
        Task EnsureAllowedAsync(string? tenantId, string? url, string? field = null, CancellationToken token = default);

        /// <summary>
        /// A transport for a tenant's requests: it resolves each name itself, connects only to an address the policy allows,
        /// follows no redirect and uses no proxy. Hand it to an HTTP client, an MCP client or an A2A client. The caller owns it.
        /// </summary>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The handler.</returns>
        Task<HttpMessageHandler> CreateHandlerAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// The Voltaic policy for a tenant, for the places Voltaic takes one itself (A2A push notification addresses).
        /// Shared: do not change it.
        /// </summary>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The policy.</returns>
        Task<Voltaic.Core.OutboundAddressPolicy> PolicyForAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Send a request for a tenant, following at most five redirects of a GET or HEAD, each one checked before it is
        /// followed. The caller disposes the answer.
        /// </summary>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="request">Request; it is consumed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="OutboundUrlRefusedException">The URL, a redirect or the address reached is refused.</exception>
        Task<HttpResponseMessage> SendAsync(string? tenantId, HttpRequestMessage request, CancellationToken token = default);

        /// <summary>
        /// Forget what is cached for a tenant after its allowed networks changed.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        void Invalidate(string tenantId);
    }
}
