namespace Armada.Core.Services
{
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Net.Sockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Settings;

    /// <summary>
    /// Keeps a hosted Admiral (2.0.0) from sending requests to addresses inside its own network on a tenant's behalf
    /// (server-side request forgery): model endpoints, deployment environments and verification URLs. In hosted mode a
    /// URL must be http or https, and its host must not be, or resolve to, a loopback, private (RFC 1918, fc00::/7),
    /// link-local (169.254.0.0/16, fe80::/10, which covers cloud metadata services), carrier-grade NAT (100.64.0.0/10),
    /// unspecified, multicast, broadcast or other special-purpose address. IPv4-mapped, IPv4-compatible, NAT64 and 6to4
    /// IPv6 addresses are judged by the IPv4 address they carry. Outside hosted mode nothing is checked.
    /// <para>
    /// <see cref="EnsureAllowedAsync"/> checks a URL up front for a clear error. The authority is <see cref="Handler"/>:
    /// its connect callback resolves the host and checks every address again at the moment it connects, and connects
    /// only to the address it checked, so a DNS answer that changes between the check and the request (DNS rebinding)
    /// cannot reach a blocked address. It never follows redirects and uses no proxy (a proxy would hide the address
    /// actually reached). Thread-safe.
    /// </para>
    /// </summary>
    public class OutboundUrlGuard
    {
        #region Public-Members

        /// <summary>
        /// Whether the guard refuses anything: true in hosted mode, read from the settings on every call.
        /// </summary>
        public bool Active => _Settings.HostedMode;

        /// <summary>
        /// The transport for requests to tenant-supplied URLs in hosted mode: no redirects, no proxy, and a connect
        /// callback that refuses blocked addresses. Shared; do not dispose it.
        /// </summary>
        public HttpMessageHandler Handler => _Handler.Value;

        #endregion

        #region Private-Members

        private readonly ArmadaSettings _Settings;
        private readonly Func<string, CancellationToken, Task<IPAddress[]>> _Resolve;
        private readonly Lazy<HttpMessageHandler> _Handler;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Admiral settings (HostedMode is read on every call).</param>
        /// <param name="resolve">Resolves a host name to its addresses, or null for DNS.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public OutboundUrlGuard(ArmadaSettings settings, Func<string, CancellationToken, Task<IPAddress[]>>? resolve = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Resolve = resolve ?? ((host, token) => Dns.GetHostAddressesAsync(host, token));
            _Handler = new Lazy<HttpMessageHandler>(CreateHandler, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether an address is one a hosted Admiral never sends a tenant's request to.
        /// </summary>
        /// <param name="address">Address.</param>
        /// <returns>True when blocked.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="address"/> is null.</exception>
        public static bool IsBlockedAddress(IPAddress address)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            if (address.AddressFamily == AddressFamily.InterNetwork) return IsBlockedIPv4(address.GetAddressBytes());
            if (address.AddressFamily != AddressFamily.InterNetworkV6) return true;

            byte[] b = address.GetAddressBytes();
            if (address.IsIPv4MappedToIPv6) return IsBlockedIPv4(new byte[] { b[12], b[13], b[14], b[15] });

            bool firstTwelveZero = true;
            for (int i = 0; i < 12; i++) if (b[i] != 0) { firstTwelveZero = false; break; }
            if (firstTwelveZero)
            {
                // :: (unspecified), ::1 (loopback) and the deprecated IPv4-compatible ::a.b.c.d.
                bool lastFourZero = b[12] == 0 && b[13] == 0 && b[14] == 0;
                if (lastFourZero && (b[15] == 0 || b[15] == 1)) return true;
                return IsBlockedIPv4(new byte[] { b[12], b[13], b[14], b[15] });
            }

            if ((b[0] & 0xFE) == 0xFC) return true;                          // fc00::/7 unique local
            if (b[0] == 0xFE && (b[1] & 0xC0) == 0x80) return true;          // fe80::/10 link-local
            if (b[0] == 0xFE && (b[1] & 0xC0) == 0xC0) return true;          // fec0::/10 site-local (deprecated)
            if (b[0] == 0xFF) return true;                                   // ff00::/8 multicast
            if (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xFF && b[3] == 0x9B) // 64:ff9b::/96 NAT64
                return IsBlockedIPv4(new byte[] { b[12], b[13], b[14], b[15] });
            if (b[0] == 0x20 && b[1] == 0x02)                                // 2002::/16 6to4
                return IsBlockedIPv4(new byte[] { b[2], b[3], b[4], b[5] });
            if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8) return true; // 2001:db8::/32 documentation
            return false;
        }

        /// <summary>
        /// Why a URL is refused before any name is resolved (scheme, form, or a literal address that is blocked), or null.
        /// Does not depend on hosted mode.
        /// </summary>
        /// <param name="url">URL.</param>
        /// <returns>The reason, or null when the URL may be resolved and checked further.</returns>
        public static string? StaticProblem(string? url)
        {
            if (String.IsNullOrWhiteSpace(url)) return "The URL is empty.";
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri)) return "The URL " + url.Trim() + " is not an absolute URL.";
            if (!String.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !String.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                return "The URL " + uri.GetLeftPart(UriPartial.Authority) + " uses the " + uri.Scheme + " scheme; only http and https are allowed.";
            string host = uri.Host.Trim('[', ']');
            if (host.Length == 0) return "The URL has no host.";
            if (String.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase))
                return Refusal(uri.Host);
            if (IPAddress.TryParse(host, out IPAddress? literal) && IsBlockedAddress(literal)) return Refusal(uri.Host);
            return null;
        }

        /// <summary>
        /// Why a URL is refused in hosted mode, resolving its host name, or null when it is allowed (always null outside
        /// hosted mode).
        /// </summary>
        /// <param name="url">URL.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null.</returns>
        public async Task<string?> CheckAsync(string? url, CancellationToken token = default)
        {
            if (!Active) return null;
            string? problem = StaticProblem(url);
            if (problem != null) return problem;

            Uri uri = new Uri(url!.Trim(), UriKind.Absolute);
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
            foreach (IPAddress address in addresses)
            {
                if (IsBlockedAddress(address)) return Refusal(host);
            }

            return null;
        }

        /// <summary>
        /// Refuse a URL that <see cref="CheckAsync"/> rejects. Does nothing outside hosted mode.
        /// </summary>
        /// <param name="url">URL.</param>
        /// <param name="field">The field that held the URL, for the error (for example "BaseUrl").</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="OutboundUrlRefusedException">Thrown when the URL is refused.</exception>
        public async Task EnsureAllowedAsync(string? url, string? field = null, CancellationToken token = default)
        {
            string? problem = await CheckAsync(url, token).ConfigureAwait(false);
            if (problem != null) throw new OutboundUrlRefusedException(problem, field);
        }

        /// <summary>
        /// A new HTTP client for a tenant-supplied URL: over <see cref="Handler"/> in hosted mode, otherwise a plain client.
        /// The caller disposes it (the shared handler is not disposed with it).
        /// </summary>
        /// <returns>The client.</returns>
        public HttpClient CreateHttpClient()
        {
            return Active ? new HttpClient(Handler, false) : new HttpClient();
        }

        /// <summary>
        /// The transport to hand a model endpoint client: <see cref="Handler"/> in hosted mode, otherwise null (the
        /// client's own transport).
        /// </summary>
        /// <returns>The transport, or null.</returns>
        public HttpMessageHandler? TransportOrNull()
        {
            return Active ? Handler : null;
        }

        #endregion

        #region Private-Methods

        private static string Refusal(string host)
        {
            return "This Admiral is hosted: it does not send requests to " + host
                + ", which is a loopback, private, link-local or other internal address. Use a public address.";
        }

        private static bool IsBlockedIPv4(byte[] b)
        {
            if (b[0] == 0) return true;                                   // 0.0.0.0/8 this network, unspecified
            if (b[0] == 10) return true;                                  // 10.0.0.0/8
            if (b[0] == 127) return true;                                 // 127.0.0.0/8 loopback
            if (b[0] == 169 && b[1] == 254) return true;                  // 169.254.0.0/16 link-local, metadata
            if (b[0] == 172 && (b[1] & 0xF0) == 16) return true;          // 172.16.0.0/12
            if (b[0] == 192 && b[1] == 168) return true;                  // 192.168.0.0/16
            if (b[0] == 100 && (b[1] & 0xC0) == 64) return true;          // 100.64.0.0/10 carrier-grade NAT
            if (b[0] == 192 && b[1] == 0 && b[2] == 0) return true;       // 192.0.0.0/24 protocol assignments
            if (b[0] == 198 && (b[1] & 0xFE) == 18) return true;          // 198.18.0.0/15 benchmarking
            if (b[0] >= 224) return true;                                 // multicast, reserved, broadcast
            return false;
        }

        private HttpMessageHandler CreateHandler()
        {
            SocketsHttpHandler handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2)
            };
            handler.ConnectCallback = ConnectAsync;
            return handler;
        }

        private async ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken token)
        {
            string host = context.DnsEndPoint.Host.Trim('[', ']');
            IPAddress[] addresses = IPAddress.TryParse(host, out IPAddress? literal)
                ? new IPAddress[] { literal }
                : await _Resolve(host, token).ConfigureAwait(false);
            if (addresses == null || addresses.Length == 0) throw new OutboundUrlRefusedException("The host " + host + " could not be resolved.");
            if (Active)
            {
                foreach (IPAddress address in addresses)
                {
                    if (IsBlockedAddress(address)) throw new OutboundUrlRefusedException(Refusal(host));
                }
            }

            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses, context.DnsEndPoint.Port, token).ConfigureAwait(false);
                return new NetworkStream(socket, true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        #endregion
    }
}
