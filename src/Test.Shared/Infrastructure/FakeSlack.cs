namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.WebSockets;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Slack on loopback, as its documentation describes it: the five methods Armada calls, and Socket Mode. It accepts one bot
    /// token and one app-level token, and records every request and acknowledgment.
    /// </summary>
    public sealed class FakeSlack : IDisposable
    {
        /// <summary>The bot token it accepts.</summary>
        public const string BotToken = "xoxb-fake-slack-bot";

        /// <summary>The app-level token it accepts.</summary>
        public const string AppToken = "xapp-fake-slack-app";

        /// <summary>Base of the methods.</summary>
        public string BaseUrl { get; }

        /// <summary>Bodies of the calls, as "method body".</summary>
        public ConcurrentQueue<string> Calls { get; } = new ConcurrentQueue<string>();

        /// <summary>Envelope ids Armada acknowledged.</summary>
        public ConcurrentQueue<string> Acknowledged { get; } = new ConcurrentQueue<string>();

        /// <summary>Answers for the next calls of a method, before the ordinary one: "429:seconds" or a JSON body.</summary>
        public ConcurrentDictionary<string, ConcurrentQueue<string>> Next { get; } = new ConcurrentDictionary<string, ConcurrentQueue<string>>(StringComparer.Ordinal);

        /// <summary>Sockets opened so far.</summary>
        public int Opened => _Sockets.Count;

        /// <summary>
        /// The scopes that the answers name, or null for none.
        /// </summary>
        public string? Scopes { get; set; } = null;

        private readonly HttpListener _Listener;
        private readonly int _Port;
        private readonly List<WebSocket> _Sockets = new List<WebSocket>();
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private int _Ids = 0;

        /// <summary>Start it.</summary>
        public FakeSlack()
        {
            _Listener = TestPorts.StartHttpListener(p => new[] { "http://127.0.0.1:" + p + "/" }, out _Port);
            BaseUrl = "http://127.0.0.1:" + _Port + "/api/";
            _ = Task.Run(LoopAsync);
        }

        /// <summary>Answer the next call of a method differently.</summary>
        /// <param name="method">Method.</param>
        /// <param name="answer">"429:seconds" or a JSON body.</param>
        public void Answer(string method, string answer)
        {
            Next.GetOrAdd(method, _ => new ConcurrentQueue<string>()).Enqueue(answer);
        }

        /// <summary>Send a text over a socket.</summary>
        /// <param name="json">Text.</param>
        /// <param name="index">Which socket, or -1 for the newest.</param>
        /// <returns>Task.</returns>
        public Task SendAsync(string json, int index = -1)
        {
            WebSocket socket;
            lock (_Sockets) socket = index < 0 ? _Sockets[_Sockets.Count - 1] : _Sockets[index];
            return socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, _Stop.Token);
        }

        /// <summary>Send an event in an envelope.</summary>
        /// <param name="envelopeId">Envelope.</param>
        /// <param name="eventJson">Event.</param>
        /// <param name="index">Which socket, or -1 for the newest.</param>
        /// <returns>Task.</returns>
        public Task EventAsync(string envelopeId, string eventJson, int index = -1)
        {
            return SendAsync("{\"type\":\"events_api\",\"envelope_id\":\"" + envelopeId + "\",\"accepts_response_payload\":false,\"payload\":{\"type\":\"event_callback\",\"team_id\":\"T1\",\"event_id\":\"Ev" + envelopeId + "\",\"event\":" + eventJson + "}}", index);
        }

        /// <summary>Break a socket without a word.</summary>
        /// <param name="index">Which socket.</param>
        public void Break(int index)
        {
            lock (_Sockets) _Sockets[index].Abort();
        }

        /// <summary>The calls of a method.</summary>
        /// <param name="method">Method.</param>
        /// <returns>Bodies.</returns>
        public List<string> CallsOf(string method)
        {
            return Calls.Where(c => c.StartsWith(method + " ", StringComparison.Ordinal)).Select(c => c.Substring(method.Length + 1)).ToList();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Stop.Cancel();
            try { _Listener.Close(); }
            catch (ObjectDisposedException) { }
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
                else await MethodAsync(context).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The connector closed first.
            }
        }

        private async Task SocketAsync(HttpListenerContext context)
        {
            WebSocket socket = (await context.AcceptWebSocketAsync(null).ConfigureAwait(false)).WebSocket;
            await socket.SendAsync(Encoding.UTF8.GetBytes("{\"type\":\"hello\",\"connection_info\":{\"app_id\":\"A1\"},\"num_connections\":1,\"debug_info\":{\"approximate_connection_time\":3600}}"), WebSocketMessageType.Text, true, _Stop.Token).ConfigureAwait(false);
            lock (_Sockets) _Sockets.Add(socket);
            byte[] buffer = new byte[4096];
            while (true)
            {
                WebSocketReceiveResult read = await socket.ReceiveAsync(buffer, _Stop.Token).ConfigureAwait(false);
                if (read.MessageType == WebSocketMessageType.Close) return;
                Acknowledged.Enqueue(Encoding.UTF8.GetString(buffer, 0, read.Count));
            }
        }

        private async Task MethodAsync(HttpListenerContext context)
        {
            string method = context.Request.Url!.AbsolutePath.Substring("/api/".Length);
            using StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            string body = await reader.ReadToEndAsync().ConfigureAwait(false);
            Calls.Enqueue(method + " " + (context.Request.HttpMethod == "GET" ? context.Request.Url.Query : body));
            string expected = "Bearer " + (method == "apps.connections.open" ? AppToken : BotToken);
            string answer;
            if (context.Request.Headers["Authorization"] != expected) answer = "{\"ok\":false,\"error\":\"invalid_auth\"}";
            else if (Next.TryGetValue(method, out ConcurrentQueue<string>? next) && next.TryDequeue(out string? special)) answer = special;
            else answer = Ordinary(method);
            if (answer.StartsWith("429:", StringComparison.Ordinal))
            {
                context.Response.StatusCode = 429;
                context.Response.Headers["Retry-After"] = answer.Substring(4);
                answer = "{\"ok\":false,\"error\":\"ratelimited\"}";
            }

            if (Scopes != null) context.Response.Headers["x-oauth-scopes"] = Scopes;
            byte[] bytes = Encoding.UTF8.GetBytes(answer);
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
            context.Response.Close();
        }

        private string Ordinary(string method)
        {
            switch (method)
            {
                case "auth.test": return "{\"ok\":true,\"url\":\"https://example.slack.com/\",\"team\":\"Example\",\"user\":\"armada\",\"team_id\":\"T1\",\"user_id\":\"UBOT\",\"bot_id\":\"BBOT\"}";
                case "apps.connections.open": return "{\"ok\":true,\"url\":\"ws://127.0.0.1:" + _Port + "/link/?ticket=" + Interlocked.Increment(ref _Ids) + "\"}";
                case "chat.postMessage": return "{\"ok\":true,\"channel\":\"C1\",\"ts\":\"1700000000." + Interlocked.Increment(ref _Ids).ToString("000000") + "\",\"message\":{\"text\":\"x\"}}";
                case "chat.update": return "{\"ok\":true,\"channel\":\"C1\",\"ts\":\"1\",\"text\":\"x\"}";
                case "conversations.list": return "{\"ok\":true,\"channels\":[{\"id\":\"C1\",\"name\":\"partners\",\"is_ext_shared\":true}],\"response_metadata\":{\"next_cursor\":\"\"}}";
                case "conversations.info": return "{\"ok\":true,\"channel\":{\"id\":\"C1\",\"name\":\"partners\",\"is_shared\":true,\"is_ext_shared\":true}}";
                default: return "{\"ok\":false,\"error\":\"unknown_method\"}";
            }
        }
    }
}
