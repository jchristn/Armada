namespace Armada.Core.Services.Releases
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Net.Sockets;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Settings;

    /// <summary>
    /// The one way Armada opens a connection to a registry (AG-8.9). With <see cref="PublishingSettings.LoopbackOnly"/> it connects
    /// to this computer and nothing else, whatever a name resolves to and wherever a registry redirects. On a hosted Admiral it
    /// connects to no internal address. A credential is sent to the host it was given for and never follows a redirect to another.
    /// Thread safe.
    /// </summary>
    public sealed class RegistryHttp : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Most bytes read from one answer.
        /// </summary>
        public const long MaxAnswerBytes = 1024L * 1024 * 1024;

        /// <summary>
        /// Which addresses a hosted Admiral does not connect to. Only a test, whose registries are on this machine, sets another rule.
        /// </summary>
        internal Func<IPAddress, bool> IsInternal { get; set; } = OutboundUrlGuard.IsBlockedAddress;

        #endregion

        #region Private-Members

        private const int _MaxRedirects = 5;
        private readonly ArmadaSettings _Settings;
        private readonly HttpClient _Client;
        // HttpClient sends a request again by itself when a kept connection closes without an answer. A push must not do
        // that, so each write gets a connection of its own.
        private readonly HttpClient _Writer;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when the settings are null.</exception>
        public RegistryHttp(ArmadaSettings settings)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Client = Create(settings, TimeSpan.FromMinutes(2));
            _Writer = Create(settings, TimeSpan.Zero);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why a registry address may not be used, or null when it may. A folder is on this computer.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="url">Address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null.</returns>
        public static async Task<string?> ProblemAsync(ArmadaSettings settings, string? url, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrWhiteSpace(url)) return "The registry has no address.";
            if (FolderOf(url) != null) return settings.HostedMode ? "A hosted Admiral does not read a folder of its own computer as a registry." : null;
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return "The address " + url + " is neither an http or https address nor a folder.";
            if (!String.IsNullOrEmpty(uri.UserInfo)) return "The address of a registry holds no user name or password. Store the key in the vault and name the secret.";
            if (!settings.Publishing.LoopbackOnly) return null;
            try
            {
                IPAddress[] addresses = await ResolveAsync(uri.Host, token).ConfigureAwait(false);
                return addresses.Length > 0 && addresses.All(IPAddress.IsLoopback) ? null : LoopbackRefusal(uri.Host);
            }
            catch (SocketException)
            {
                return LoopbackRefusal(uri.Host);
            }
        }

        /// <summary>
        /// The folder a registry address names, or null when it names none.
        /// </summary>
        /// <param name="url">Address.</param>
        /// <returns>The folder, or null.</returns>
        public static string? FolderOf(string? url)
        {
            if (String.IsNullOrWhiteSpace(url)) return null;
            if (url.StartsWith("file:", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(url, UriKind.Absolute, out Uri? uri)) return uri.LocalPath;
            return Path.IsPathFullyQualified(url) ? url : null;
        }

        /// <summary>
        /// Send one request and read the whole answer.
        /// </summary>
        /// <param name="method">Method.</param>
        /// <param name="url">Address.</param>
        /// <param name="authorization">Authorization header, or null.</param>
        /// <param name="accept">Accept header, or null.</param>
        /// <param name="body">Body, or null.</param>
        /// <param name="contentType">Media type of the body.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="HttpRequestException">Thrown when the registry cannot be reached or may not be.</exception>
        public async Task<RegistryResponse> SendAsync(HttpMethod method, string url, string? authorization = null, string? accept = null, byte[]? body = null, string? contentType = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(method);
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? address)) throw new HttpRequestException("The address " + url + " could not be read.");
            string home = address.Authority;
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(_Settings.Publishing.RequestSeconds));
            try
            {
                for (int hop = 0; ; hop++)
                {
                    using HttpRequestMessage request = new HttpRequestMessage(method, address);
                    if (authorization != null && String.Equals(address.Authority, home, StringComparison.OrdinalIgnoreCase)) request.Headers.TryAddWithoutValidation("Authorization", authorization);
                    if (accept != null) request.Headers.TryAddWithoutValidation("Accept", accept);
                    if (body != null)
                    {
                        request.Content = new ByteArrayContent(body);
                        if (contentType != null) request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                    }

                    using HttpResponseMessage response = await (method == HttpMethod.Get || method == HttpMethod.Head ? _Client : _Writer).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token).ConfigureAwait(false);
                    int status = (int)response.StatusCode;
                    Uri? location = response.Headers.Location == null ? null : response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(address, response.Headers.Location);
                    if (status >= 300 && status < 400 && location != null && (method == HttpMethod.Get || method == HttpMethod.Head))
                    {
                        if (hop >= _MaxRedirects) throw new HttpRequestException("The registry redirected more than " + _MaxRedirects + " times.");
                        if (address.Scheme == Uri.UriSchemeHttps && location.Scheme != Uri.UriSchemeHttps) throw new HttpRequestException("The registry redirected from https to " + location.Scheme + ".");
                        address = location;
                        continue;
                    }

                    return new RegistryResponse
                    {
                        Status = status, Location = location,
                        // The answer to a HEAD says how large the resource is, which may be a layer of any size, and has no body.
                        Body = method == HttpMethod.Head ? Array.Empty<byte>() : await ReadAsync(response, limit.Token).ConfigureAwait(false),
                        Digest = response.Headers.TryGetValues("Docker-Content-Digest", out System.Collections.Generic.IEnumerable<string>? digests) ? digests.FirstOrDefault() : null,
                        BearerChallenge = response.Headers.WwwAuthenticate.FirstOrDefault(h => String.Equals(h.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase))?.Parameter
                    };
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                throw new HttpRequestException("The registry did not answer within " + _Settings.Publishing.RequestSeconds + " seconds.");
            }
            catch (IOException ex)
            {
                throw new HttpRequestException("The answer of the registry broke off: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// The Authorization header for a key.
        /// </summary>
        /// <param name="key">Key, or null.</param>
        /// <returns>Basic for <c>user:password</c>, else bearer, or null.</returns>
        public static string? AuthorizationOf(string? key)
        {
            if (String.IsNullOrEmpty(key)) return null;
            return key.Contains(':', StringComparison.Ordinal) ? "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(key)) : "Bearer " + key;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Client.Dispose();
            _Writer.Dispose();
        }

        #endregion

        #region Private-Methods

        private HttpClient Create(ArmadaSettings settings, TimeSpan keep)
        {
            SocketsHttpHandler handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = !settings.Publishing.LoopbackOnly && !settings.HostedMode,
                UseCookies = false,
                AutomaticDecompression = DecompressionMethods.All,
                PooledConnectionLifetime = keep,
                ConnectCallback = (context, token) => ConnectAsync(settings, context, token)
            };
            HttpClient client = new HttpClient(handler, true) { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Armada");
            return client;
        }

        private static async Task<byte[]> ReadAsync(HttpResponseMessage response, CancellationToken token)
        {
            if (response.Content.Headers.ContentLength > MaxAnswerBytes) throw new HttpRequestException("The answer of the registry is larger than " + MaxAnswerBytes + " bytes.");
            using Stream stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using MemoryStream buffer = new MemoryStream();
            byte[] chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, token).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > MaxAnswerBytes) throw new HttpRequestException("The answer of the registry is larger than " + MaxAnswerBytes + " bytes.");
                buffer.Write(chunk, 0, read);
            }

            return buffer.ToArray();
        }

        private static string LoopbackRefusal(string host)
        {
            return "This Admiral talks only to registries on its own computer (Publishing.LoopbackOnly), and " + host + " is not on it.";
        }

        private static async Task<IPAddress[]> ResolveAsync(string host, CancellationToken token)
        {
            string name = host.Trim('[', ']');
            return IPAddress.TryParse(name, out IPAddress? literal) ? new[] { literal } : await Dns.GetHostAddressesAsync(name, token).ConfigureAwait(false);
        }

        // Every connection passes here, redirects included, so the address that is checked is the address that is used.
        private async ValueTask<Stream> ConnectAsync(ArmadaSettings settings, SocketsHttpConnectionContext context, CancellationToken token)
        {
            IPAddress[] addresses = await ResolveAsync(context.DnsEndPoint.Host, token).ConfigureAwait(false);
            if (settings.Publishing.LoopbackOnly && (addresses.Length == 0 || !addresses.All(IPAddress.IsLoopback))) throw new HttpRequestException(LoopbackRefusal(context.DnsEndPoint.Host));
            if (settings.HostedMode && addresses.Any(IsInternal))
                throw new HttpRequestException("A hosted Admiral opens no connection to " + context.DnsEndPoint.Host + ", which is an internal address.");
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
