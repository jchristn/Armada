namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// An outbound policy that sends nothing: each address answers the status a test sets, and an address a test refuses is
    /// refused.
    /// </summary>
    public sealed class StubOutboundPolicy : IOutboundAddressPolicy
    {
        /// <summary>
        /// Status by address. An address that is not listed answers 200.
        /// </summary>
        public Dictionary<string, HttpStatusCode> Statuses { get; } = new Dictionary<string, HttpStatusCode>(StringComparer.Ordinal);

        /// <summary>
        /// Addresses the policy refuses.
        /// </summary>
        public HashSet<string> Refused { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <inheritdoc />
        public void Invalidate(string tenantId)
        {
        }

        /// <inheritdoc />
        public Task<string?> CheckAsync(string? tenantId, string? url, CancellationToken token = default)
        {
            return Task.FromResult(url != null && Refused.Contains(url) ? "the address is private" : null);
        }

        /// <inheritdoc />
        public async Task EnsureAllowedAsync(string? tenantId, string? url, string? field = null, CancellationToken token = default)
        {
            string? refusal = await CheckAsync(tenantId, url, token).ConfigureAwait(false);
            if (refusal != null) throw new ArgumentException((field ?? "url") + ": " + refusal);
        }

        /// <inheritdoc />
        public Task<HttpMessageHandler> CreateHandlerAsync(string? tenantId, CancellationToken token = default)
        {
            throw new NotSupportedException("The stub policy sends nothing.");
        }

        /// <inheritdoc />
        public Task<Voltaic.Core.OutboundAddressPolicy> PolicyForAsync(string? tenantId, CancellationToken token = default)
        {
            throw new NotSupportedException("The stub policy sends nothing.");
        }

        /// <inheritdoc />
        public Task<HttpResponseMessage> SendAsync(string? tenantId, HttpRequestMessage request, CancellationToken token = default)
        {
            string url = request.RequestUri!.OriginalString;
            if (Refused.Contains(url)) throw new HttpRequestException("the address is private");
            return Task.FromResult(new HttpResponseMessage(Statuses.TryGetValue(url, out HttpStatusCode status) ? status : HttpStatusCode.OK));
        }
    }
}
