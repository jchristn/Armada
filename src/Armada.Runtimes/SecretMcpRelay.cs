namespace Armada.Runtimes
{
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Net.Sockets;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Secrets;
    using SyslogLogging;

    /// <summary>
    /// The way of one run to Armada's tools when the run holds secrets that only this Harbor knows (AG-8.7). The harness is given
    /// this address on the loopback interface and a token that works nowhere else. Each call loses the delivered values here,
    /// before it leaves the machine, and goes on with the run's own token. So the Admiral, and what it posts for the run, never
    /// see a value that the Admiral cannot recognize. Thread safe.
    /// </summary>
    public sealed class SecretMcpRelay : IAsyncDisposable
    {
        #region Public-Members

        /// <summary>
        /// Address the harness connects to.
        /// </summary>
        public string Url { get; }

        /// <summary>
        /// Token the harness sends. The relay replaces it with the run's own.
        /// </summary>
        public string Token { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

        /// <summary>
        /// Largest call in bytes. A larger one is refused, because it could not be checked whole.
        /// </summary>
        public const int MaxCallBytes = 64 * 1024 * 1024;

        #endregion

        #region Private-Members

        private static readonly string[] _SentHeaders = { "Accept", "Mcp-Session-Id", "Mcp-Protocol-Version", "Last-Event-ID", "traceparent", "User-Agent" };
        private static readonly string[] _ReturnedHeaders = { "Mcp-Session-Id", "WWW-Authenticate", "Cache-Control", "Retry-After" };

        private readonly string _Header = "[SecretMcpRelay] ";
        private readonly HttpListener _Listener;
        private readonly HttpClient _Client;
        private readonly Uri _Target;
        private readonly string _RunToken;
        private readonly LoggingModule _Logging;
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private readonly Task _Accepting;
        private int _Disposed = 0;

        #endregion

        #region Constructors-and-Factories

        private SecretMcpRelay(HttpListener listener, int port, Uri target, string runToken, LoggingModule logging)
        {
            _Listener = listener;
            _Target = target;
            _RunToken = runToken;
            _Logging = logging;
            Url = "http://127.0.0.1:" + port.ToString(System.Globalization.CultureInfo.InvariantCulture) + target.AbsolutePath;
            // A permission prompt can wait for a person, so a call has no time limit here.
            _Client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = Timeout.InfiniteTimeSpan };
            _Accepting = Task.Run(AcceptAsync);
        }

        /// <summary>
        /// Start a relay.
        /// </summary>
        /// <param name="mcpUrl">The Admiral's MCP address.</param>
        /// <param name="runToken">The run's own token.</param>
        /// <param name="logging">Logging.</param>
        /// <returns>The relay.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        /// <exception cref="IOException">Thrown when no port of the loopback interface could be used.</exception>
        public static SecretMcpRelay Start(string mcpUrl, string runToken, LoggingModule logging)
        {
            if (String.IsNullOrEmpty(mcpUrl)) throw new ArgumentNullException(nameof(mcpUrl));
            if (String.IsNullOrEmpty(runToken)) throw new ArgumentNullException(nameof(runToken));
            ArgumentNullException.ThrowIfNull(logging);
            Uri target = new Uri(mcpUrl, UriKind.Absolute);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int port = FreePort();
                HttpListener listener = new HttpListener();
                listener.Prefixes.Add("http://127.0.0.1:" + port.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/");
                try
                {
                    listener.Start();
                    return new SecretMcpRelay(listener, port, target, runToken, logging);
                }
                catch (Exception ex) when (ex is HttpListenerException || ex is SocketException)
                {
                    listener.Close();
                }
            }

            throw new IOException("No port of the loopback interface could be used to keep the run's secrets out of its calls to Armada.");
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _Disposed, 1) != 0) return;
            _Stop.Cancel();
            _Listener.Close();
            await _Accepting.ConfigureAwait(false);
            _Client.Dispose();
        }

        #endregion

        #region Private-Methods

        private static int FreePort()
        {
            using TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        private async Task AcceptAsync()
        {
            while (!_Stop.IsCancellationRequested)
            {
                HttpListenerContext context;
                try
                {
                    context = await _Listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException || ex is InvalidOperationException)
                {
                    if (_Stop.IsCancellationRequested) return;
                    _Logging.Warn(_Header + "stopped listening: " + ex.Message);
                    return;
                }

                _ = Task.Run(() => ServeAsync(context));
            }
        }

        private async Task ServeAsync(HttpListenerContext context)
        {
            try
            {
                if (!Presents(context.Request))
                {
                    Refuse(context.Response, HttpStatusCode.Unauthorized);
                    return;
                }

                if (!String.Equals(context.Request.Url?.AbsolutePath.TrimEnd('/'), _Target.AbsolutePath.TrimEnd('/'), StringComparison.Ordinal))
                {
                    Refuse(context.Response, HttpStatusCode.NotFound);
                    return;
                }

                if (!String.IsNullOrEmpty(context.Request.Headers["Content-Encoding"]))
                {
                    // A compressed call cannot be checked.
                    Refuse(context.Response, HttpStatusCode.UnsupportedMediaType);
                    return;
                }

                await ForwardAsync(context).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (!_Stop.IsCancellationRequested) _Logging.Debug(_Header + "a call was not finished: " + DeliveredSecrets.Redact(ex.Message));
                try { Refuse(context.Response, HttpStatusCode.BadGateway); }
                catch (Exception closing) when (closing is InvalidOperationException || closing is HttpListenerException || closing is ObjectDisposedException)
                {
                    // The answer had begun, or the harness is gone.
                }
            }
        }

        private async Task ForwardAsync(HttpListenerContext context)
        {
            HttpListenerRequest asked = context.Request;
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(asked.HttpMethod), _Target);
            foreach (string name in _SentHeaders)
            {
                string? value = asked.Headers[name];
                if (!String.IsNullOrEmpty(value)) request.Headers.TryAddWithoutValidation(name, DeliveredSecrets.Redact(value));
            }

            request.Headers.TryAddWithoutValidation("X-Token", _RunToken);
            if (asked.HasEntityBody)
            {
                byte[]? body = await ReadAsync(asked.InputStream).ConfigureAwait(false);
                if (body == null)
                {
                    Refuse(context.Response, HttpStatusCode.RequestEntityTooLarge);
                    return;
                }

                request.Content = new StringContent(SecretJsonRedactor.Redact(Encoding.UTF8.GetString(body)), new UTF8Encoding(false), "application/json");
            }

            using HttpResponseMessage answer = await _Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, _Stop.Token).ConfigureAwait(false);
            HttpListenerResponse response = context.Response;
            response.StatusCode = (int)answer.StatusCode;
            foreach (string name in _ReturnedHeaders)
                if (answer.Headers.TryGetValues(name, out System.Collections.Generic.IEnumerable<string>? values)) response.Headers[name] = String.Join(", ", values);
            if (answer.Content.Headers.ContentType != null) response.ContentType = answer.Content.Headers.ContentType.ToString();
            if (answer.StatusCode == HttpStatusCode.NoContent || answer.Content.Headers.ContentLength == 0)
            {
                response.ContentLength64 = 0;
                response.Close();
                return;
            }

            if (answer.Content.Headers.ContentLength is long length) response.ContentLength64 = length;
            else response.SendChunked = true;
            Stream source = await answer.Content.ReadAsStreamAsync(_Stop.Token).ConfigureAwait(false);
            await using (source.ConfigureAwait(false))
            {
                byte[] buffer = new byte[16 * 1024];
                int read;
                while ((read = await source.ReadAsync(buffer, _Stop.Token).ConfigureAwait(false)) > 0)
                {
                    await response.OutputStream.WriteAsync(buffer.AsMemory(0, read), _Stop.Token).ConfigureAwait(false);
                    await response.OutputStream.FlushAsync(_Stop.Token).ConfigureAwait(false);
                }
            }

            response.Close();
        }

        // The whole call, or null when it is too large.
        private async Task<byte[]?> ReadAsync(Stream source)
        {
            using MemoryStream body = new MemoryStream();
            byte[] buffer = new byte[16 * 1024];
            int read;
            while ((read = await source.ReadAsync(buffer, _Stop.Token).ConfigureAwait(false)) > 0)
            {
                if (body.Length + read > MaxCallBytes) return null;
                body.Write(buffer, 0, read);
            }

            return body.ToArray();
        }

        private bool Presents(HttpListenerRequest request)
        {
            string? given = request.Headers["X-Token"];
            string? bearer = request.Headers["Authorization"];
            if (String.IsNullOrEmpty(given) && bearer != null && bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) given = bearer.Substring(7).Trim();
            return given != null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(Token));
        }

        private static void Refuse(HttpListenerResponse response, HttpStatusCode status)
        {
            response.StatusCode = (int)status;
            response.ContentLength64 = 0;
            response.Close();
        }

        #endregion
    }
}
