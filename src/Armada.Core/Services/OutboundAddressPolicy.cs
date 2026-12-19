namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Sockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using VoltaicPolicy = Voltaic.Core.OutboundAddressPolicy;

    /// <summary>
    /// The outbound address policy (AG-4.3), built on <c>Voltaic.Core.OutboundAddressPolicy</c>: public unicast addresses
    /// are allowed, and loopback, private, link-local, carrier-grade NAT, documentation and multicast ranges are refused (the
    /// table is Voltaic's, and IPv6 addresses that carry an IPv4 address are judged by it). A tenant admin may allow
    /// addresses or CIDR ranges for the tenant; on a hosted Admiral that list is kept and never applied, which is the
    /// <c>OutboundUrlRefused</c> rule of hosted mode. Voltaic's handler resolves each name itself and connects to the address
    /// it checked, so a name that changes its answer cannot reach a refused address, and it follows no redirect; this class
    /// follows the redirects of a GET or HEAD itself and checks each one first. Thread safe.
    /// </summary>
    public sealed class OutboundAddressPolicy : IOutboundAddressPolicy
    {
        #region Public-Members

        /// <summary>
        /// Most redirects <see cref="SendAsync"/> follows.
        /// </summary>
        public const int MaxRedirects = 5;

        #endregion

        #region Private-Members

        private static readonly VoltaicPolicy _Default = new VoltaicPolicy();
        private readonly DatabaseDriver? _Database;
        private readonly VoltaicPolicy _Base = _Default;
        private readonly ArmadaSettings _Settings;
        private readonly Func<string, CancellationToken, Task<IPAddress[]>> _Resolve;
        private readonly ConcurrentDictionary<string, VoltaicPolicy> _ByTenant = new ConcurrentDictionary<string, VoltaicPolicy>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database, which holds each tenant's allowed networks.</param>
        /// <param name="settings">Settings; hosted mode is read on every call.</param>
        /// <param name="resolve">Resolves a name for <see cref="CheckAsync"/>, or null for DNS. Connections always use DNS.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public OutboundAddressPolicy(DatabaseDriver database, ArmadaSettings settings, Func<string, CancellationToken, Task<IPAddress[]>>? resolve = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Resolve = resolve ?? ((host, token) => Dns.GetHostAddressesAsync(host, token));
        }

        // Without a database there are no tenants and nothing to allow. The Proxy has none, and only a test names networks.
        internal OutboundAddressPolicy(params string[] allowed)
        {
            _Settings = new ArmadaSettings();
            _Resolve = (host, token) => Dns.GetHostAddressesAsync(host, token);
            if (allowed.Length == 0) return;
            _Base = new VoltaicPolicy();
            foreach (string network in allowed) _Base.Allow(network);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a text names an address or a CIDR range the policy can allow.
        /// </summary>
        /// <param name="network">Text.</param>
        /// <returns>True when it does.</returns>
        public static bool IsNetwork(string? network)
        {
            if (String.IsNullOrWhiteSpace(network)) return false;
            string trimmed = network.Trim();
            string address = trimmed.Split('/')[0];
            // IPAddress also reads short forms such as 10.0.0 or a bare number; only the written-out form is taken.
            if (!address.Contains(':', StringComparison.Ordinal) && address.Split('.').Length != 4) return false;
            try
            {
                new VoltaicPolicy().Allow(trimmed);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <inheritdoc />
        public async Task<string?> CheckAsync(string? tenantId, string? url, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri)) return "The URL " + (url ?? "").Trim() + " is not an absolute URL.";
            VoltaicPolicy policy = await PolicyForAsync(tenantId, token).ConfigureAwait(false);
            if (!policy.IsAllowed(uri, out string? reason)) return Refusal(uri, reason);

            string host = uri.Host.Trim('[', ']');
            if (IPAddress.TryParse(host, out IPAddress? _)) return null;
            IPAddress[] addresses;
            try
            {
                addresses = await _Resolve(host, token).ConfigureAwait(false);
            }
            catch (SocketException)
            {
                return "The host " + host + " could not be resolved.";
            }

            if (addresses == null || addresses.Length == 0) return "The host " + host + " could not be resolved.";
            return addresses.Any(a => policy.IsAllowed(a)) ? null : Refusal(uri, "every address of the host is loopback, private, link-local or otherwise internal");
        }

        /// <inheritdoc />
        public async Task EnsureAllowedAsync(string? tenantId, string? url, string? field = null, CancellationToken token = default)
        {
            string? problem = await CheckAsync(tenantId, url, token).ConfigureAwait(false);
            if (problem != null) throw new OutboundUrlRefusedException(problem, field);
        }

        /// <inheritdoc />
        public async Task<HttpMessageHandler> CreateHandlerAsync(string? tenantId, CancellationToken token = default)
        {
            return (await PolicyForAsync(tenantId, token).ConfigureAwait(false)).CreateHandler();
        }

        /// <inheritdoc />
        public async Task<VoltaicPolicy> PolicyForAsync(string? tenantId, CancellationToken token = default)
        {
            if (_Database == null || _Settings.HostedMode || String.IsNullOrEmpty(tenantId)) return _Base;
            if (_ByTenant.TryGetValue(tenantId, out VoltaicPolicy? cached)) return cached;
            List<OutboundAllowedNetwork> allowed = await _Database.OutboundAllowedNetworks.EnumerateAsync(tenantId, token).ConfigureAwait(false);
            if (allowed.Count == 0) return _Default;
            VoltaicPolicy policy = new VoltaicPolicy();
            foreach (OutboundAllowedNetwork network in allowed)
            {
                try
                {
                    policy.Allow(network.Network);
                }
                catch (FormatException)
                {
                    // A row is checked when it is stored. One that no longer parses allows nothing.
                }
            }

            _ByTenant[tenantId] = policy;
            return policy;
        }

        /// <inheritdoc />
        public async Task<HttpResponseMessage> SendAsync(string? tenantId, HttpRequestMessage request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.RequestUri == null) throw new ArgumentException("The request has no URL.", nameof(request));
            await EnsureAllowedAsync(tenantId, request.RequestUri.ToString(), null, token).ConfigureAwait(false);
            using HttpMessageHandler handler = await CreateHandlerAsync(tenantId, token).ConfigureAwait(false);
            using HttpClient client = new HttpClient(handler, false);
            bool follows = request.Method == HttpMethod.Get || request.Method == HttpMethod.Head;
            HttpRequestMessage current = request;
            for (int hop = 0; ; hop++)
            {
                HttpResponseMessage response;
                try
                {
                    response = await client.SendAsync(current, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                }
                catch (HttpRequestException ex) when (VoltaicPolicy.IsRefusal(ex))
                {
                    throw new OutboundUrlRefusedException(Refusal(current.RequestUri!, "the address it resolves to is loopback, private, link-local or otherwise internal"));
                }

                int status = (int)response.StatusCode;
                if (!follows || status < 300 || status > 399 || response.Headers.Location == null) return response;
                Uri next = response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(current.RequestUri!, response.Headers.Location);
                response.Dispose();
                if (hop >= MaxRedirects) throw new OutboundUrlRefusedException("The request was redirected more than " + MaxRedirects + " times.");
                string? problem = await CheckAsync(tenantId, next.ToString(), token).ConfigureAwait(false);
                if (problem != null) throw new OutboundUrlRefusedException("A redirect was not followed. " + problem);
                HttpRequestMessage redirected = new HttpRequestMessage(current.Method, next);
                foreach (KeyValuePair<string, IEnumerable<string>> header in current.Headers)
                {
                    // Credentials are not carried to another origin.
                    if (String.Equals(header.Key, "Authorization", StringComparison.OrdinalIgnoreCase) && !SameOrigin(current.RequestUri!, next)) continue;
                    redirected.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                if (!ReferenceEquals(current, request)) current.Dispose();
                current = redirected;
            }
        }

        /// <inheritdoc />
        public void Invalidate(string tenantId)
        {
            if (String.IsNullOrEmpty(tenantId)) return;
            _ByTenant.TryRemove(tenantId, out VoltaicPolicy? _);
        }

        #endregion

        #region Private-Methods

        private string Refusal(Uri uri, string? reason)
        {
            string host = uri.Host;
            return _Settings.HostedMode
                ? "This Admiral is hosted: it does not send requests to " + host + ", which is a loopback, private, link-local or other internal address. Use a public address."
                : "The Admiral does not send requests to " + host + (String.IsNullOrEmpty(reason) ? "" : ": " + reason.TrimEnd('.')) + ". A tenant admin can allow a private address or range with PUT /api/v1/outbound/allowed-networks.";
        }

        private static bool SameOrigin(Uri a, Uri b)
        {
            return String.Equals(a.Scheme, b.Scheme, StringComparison.OrdinalIgnoreCase) && String.Equals(a.Host, b.Host, StringComparison.OrdinalIgnoreCase) && a.Port == b.Port;
        }

        #endregion
    }
}
