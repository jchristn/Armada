namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.WebSockets;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Microsoft's side of a Teams bot on loopback, as the documentation describes it: sign-in, the signing keys, the REST API for
    /// posts, and the preview of the socket with the JSON protocol of SignalR. It signs calls with its own key.
    /// </summary>
    public sealed class FakeTeams : IDisposable
    {
        /// <summary>Tenant.</summary>
        public const string Tenant = "11111111-1111-1111-1111-111111111111";

        /// <summary>App id.</summary>
        public const string App = "22222222-2222-2222-2222-222222222222";

        /// <summary>The client secret it accepts.</summary>
        public const string Secret = "fake-teams-secret";

        /// <summary>Its address.</summary>
        public string Root { get; }

        /// <summary>Requests, as "METHOD path body".</summary>
        public ConcurrentQueue<string> Calls { get; } = new ConcurrentQueue<string>();

        /// <summary>What Armada answered on the sockets.</summary>
        public ConcurrentQueue<string> Replies { get; } = new ConcurrentQueue<string>();

        /// <summary>The socket each connect request said it replaces, or empty.</summary>
        public ConcurrentQueue<string> Replaces { get; } = new ConcurrentQueue<string>();

        /// <summary>Statuses for the next posts or connect requests, before the ordinary answer. 429 carries Retry-After 1.</summary>
        public ConcurrentQueue<int> NextStatus { get; } = new ConcurrentQueue<int>();

        /// <summary>Seconds a socket lives, as the connect request is told.</summary>
        public int SocketSeconds { get; set; } = 3600;

        /// <summary>The endorsement of the signing key.</summary>
        public string Endorsement { get; set; } = "msteams";

        /// <summary>Sockets that said they are ready.</summary>
        public int Opened { get { lock (_Sockets) return _Sockets.Count; } }

        private const char _End = '\u001e';
        private readonly HttpListener _Listener;
        private readonly List<WebSocket> _Sockets = new List<WebSocket>();
        private readonly RSA _Key = RSA.Create(2048);
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private int _Ids = 0;

        /// <summary>Start it.</summary>
        public FakeTeams()
        {
            _Listener = TestPorts.StartHttpListener(p => new[] { "http://127.0.0.1:" + p + "/" }, out int port);
            Root = "http://127.0.0.1:" + port + "/";
            _ = Task.Run(LoopAsync);
        }

        /// <summary>Sign a token as Microsoft does.</summary>
        /// <param name="claims">Claims as JSON.</param>
        /// <param name="header">Header as JSON, or null for the ordinary one.</param>
        /// <param name="key">Another key, or null for the published one.</param>
        /// <returns>The Authorization header.</returns>
        public string Sign(string claims, string? header = null, RSA? key = null)
        {
            string signed = Encode(Encoding.UTF8.GetBytes(header ?? "{\"alg\":\"RS256\",\"kid\":\"k1\",\"typ\":\"JWT\"}")) + "." + Encode(Encoding.UTF8.GetBytes(claims));
            return "Bearer " + signed + "." + Encode((key ?? _Key).SignData(Encoding.ASCII.GetBytes(signed), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        }

        /// <summary>The requests whose method and path start so.</summary>
        /// <param name="start">Start.</param>
        /// <returns>Requests.</returns>
        public List<string> CallsOf(string start)
        {
            return Calls.Where(c => c.StartsWith(start, StringComparison.Ordinal)).ToList();
        }

        /// <summary>Call a client method over a socket, with an invocation id when an answer is expected.</summary>
        /// <param name="target">Method.</param>
        /// <param name="argument">Argument as JSON.</param>
        /// <param name="invocationId">Invocation id, or null.</param>
        /// <param name="index">Which socket, or -1 for the newest.</param>
        /// <returns>Task.</returns>
        public Task InvokeAsync(string target, string argument, string? invocationId = null, int index = -1)
        {
            WebSocket socket;
            lock (_Sockets) socket = index < 0 ? _Sockets[_Sockets.Count - 1] : _Sockets[index];
            return SendAsync(socket, "{\"type\":1," + (invocationId == null ? "" : "\"invocationId\":\"" + invocationId + "\",") + "\"target\":\"" + target + "\",\"arguments\":[" + argument + "]}");
        }

        /// <summary>Break a socket without a word.</summary>
        /// <param name="index">Which socket.</param>
        public void Break(int index)
        {
            lock (_Sockets) _Sockets[index].Abort();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Stop.Cancel();
            try { _Listener.Close(); }
            catch (ObjectDisposedException) { }
        }

        private static string Encode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private async Task PingAsync(WebSocket socket)
        {
            try
            {
                while (socket.State == WebSocketState.Open)
                {
                    await Task.Delay(1000, _Stop.Token).ConfigureAwait(false);
                    await SendAsync(socket, "{\"type\":6}").ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                // It ended.
            }
        }

        private Task SendAsync(WebSocket socket, string json)
        {
            lock (socket) return socket.SendAsync(Encoding.UTF8.GetBytes(json + _End), WebSocketMessageType.Text, true, _Stop.Token);
        }

        private async Task LoopAsync()
        {
            while (_Listener.IsListening)
            {
                HttpListenerContext context;
                try { context = await _Listener.GetContextAsync().ConfigureAwait(false); }
                catch (Exception) { return; }
                _ = Task.Run(() => HandleAsync(context));
            }
        }

        private async Task HandleAsync(HttpListenerContext context)
        {
            try
            {
                if (context.Request.IsWebSocketRequest) await SocketAsync(context).ConfigureAwait(false);
                else await RequestAsync(context).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The connector closed first.
            }
        }

        private async Task SocketAsync(HttpListenerContext context)
        {
            if (context.Request.Headers["Authorization"] != "Bearer socket-token")
            {
                context.Response.StatusCode = 401;
                context.Response.Close();
                return;
            }

            WebSocket socket = (await context.AcceptWebSocketAsync(null).ConfigureAwait(false)).WebSocket;
            byte[] buffer = new byte[65536];
            bool greeted = false;
            StringBuilder pending = new StringBuilder();
            while (true)
            {
                WebSocketReceiveResult read = await socket.ReceiveAsync(buffer, _Stop.Token).ConfigureAwait(false);
                if (read.MessageType == WebSocketMessageType.Close) return;
                pending.Append(Encoding.UTF8.GetString(buffer, 0, read.Count));
                string[] frames = pending.ToString().Split(_End);
                pending.Clear().Append(frames[frames.Length - 1]);
                foreach (string frame in frames.Take(frames.Length - 1))
                {
                    if (!greeted)
                    {
                        greeted = true;
                        await SendAsync(socket, "{}").ConfigureAwait(false);
                        await SendAsync(socket, "{\"type\":1,\"target\":\"SocketReady\",\"arguments\":[{\"protocolVersion\":1,\"botKey\":\"" + App + "\",\"connectionId\":\"s" + Interlocked.Increment(ref _Ids) + "\"}]}").ConfigureAwait(false);
                        lock (_Sockets) _Sockets.Add(socket);
                        _ = PingAsync(socket);
                    }
                    else if (frame.Contains("\"type\":3", StringComparison.Ordinal))
                    {
                        Replies.Enqueue(frame);
                    }
                }
            }
        }

        private async Task RequestAsync(HttpListenerContext context)
        {
            HttpListenerRequest request = context.Request;
            using StreamReader reader = new StreamReader(request.InputStream, Encoding.UTF8);
            string body = await reader.ReadToEndAsync().ConfigureAwait(false);
            string path = Uri.UnescapeDataString(request.Url!.AbsolutePath);
            Calls.Enqueue(request.HttpMethod + " " + path + " " + body);
            int status = 200;
            string answer;
            if (path.EndsWith("/oauth2/v2.0/token", StringComparison.Ordinal))
            {
                bool known = path.StartsWith("/login/" + Tenant, StringComparison.Ordinal) && body.Contains("client_id=" + App, StringComparison.Ordinal) && body.Contains("client_secret=" + Secret, StringComparison.Ordinal)
                    && body.Contains("scope=https%3A%2F%2Fapi.botframework.com%2F.default", StringComparison.Ordinal);
                status = known ? 200 : 401;
                answer = known ? "{\"token_type\":\"Bearer\",\"expires_in\":3600,\"access_token\":\"bot-token\"}" : "{\"error\":\"invalid_client\",\"error_description\":\"x\"}";
            }
            else if (path == "/openid")
            {
                answer = "{\"issuer\":\"https://api.botframework.com\",\"jwks_uri\":\"" + Root + "keys\",\"id_token_signing_alg_values_supported\":[\"RS256\"]}";
            }
            else if (path == "/keys")
            {
                RSAParameters key = _Key.ExportParameters(false);
                answer = "{\"keys\":[{\"kty\":\"RSA\",\"use\":\"sig\",\"kid\":\"k1\",\"n\":\"" + Encode(key.Modulus!) + "\",\"e\":\"" + Encode(key.Exponent!) + "\",\"endorsements\":[\"" + Endorsement + "\"]}]}";
            }
            else if (path == "/client/negotiate")
            {
                status = request.Headers["Authorization"] == "Bearer socket-token" ? 200 : 401;
                answer = "{\"negotiateVersion\":1,\"connectionId\":\"c\",\"connectionToken\":\"t\",\"availableTransports\":[{\"transport\":\"WebSockets\",\"transferFormats\":[\"Text\"]}]}";
            }
            else if (request.Headers["Authorization"] != "Bearer bot-token")
            {
                status = 401;
                answer = "{}";
            }
            else if (NextStatus.TryDequeue(out int next))
            {
                status = next;
                if (next == 429) context.Response.Headers["Retry-After"] = "1";
                answer = "{\"error\":{\"code\":\"X\",\"message\":\"x\"}}";
            }
            else if (path.StartsWith("/connect", StringComparison.Ordinal))
            {
                Replaces.Enqueue(request.Headers["x-ms-socket-replaces-connection-id"] ?? "");
                answer = "{\"url\":\"" + Root + "client/?hub=bothub\",\"accessToken\":\"socket-token\",\"expiresIn\":" + SocketSeconds + ",\"protocolVersion\":1}";
            }
            else
            {
                status = request.HttpMethod == "POST" ? 201 : 200;
                answer = "{\"id\":\"17000" + Interlocked.Increment(ref _Ids) + "\"}";
            }

            byte[] bytes = Encoding.UTF8.GetBytes(answer);
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
            context.Response.Close();
        }
    }
}
