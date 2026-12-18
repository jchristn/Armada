namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Text;
    using System.Threading.Tasks;

    /// <summary>
    /// An MCP endpoint that forgets its first session, as an Admiral does when it restarts. It answers initialize as JSON and
    /// everything else as an event stream.
    /// </summary>
    public sealed class ForgetfulMcpServer : IDisposable
    {
        private readonly HttpListener _Listener;
        private int _Sessions = 0;

        /// <summary>
        /// MCP URL.
        /// </summary>
        public string Url { get; private set; } = String.Empty;

        /// <summary>
        /// Method, body, session and Authorization of every request, in order.
        /// </summary>
        public List<string> Requests { get; } = new List<string>();

        /// <summary>
        /// Start listening.
        /// </summary>
        public ForgetfulMcpServer()
        {
            _Listener = TestPorts.StartOnFreePorts(1, ports =>
            {
                HttpListener listener = new HttpListener();
                listener.Prefixes.Add("http://127.0.0.1:" + ports[0] + "/");
                listener.Start();
                Url = "http://127.0.0.1:" + ports[0] + "/mcp";
                return listener;
            });
            _ = Task.Run(ServeAsync);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Listener.Close();
        }

        private async Task ServeAsync()
        {
            while (_Listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = await _Listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException)
                {
                    return;
                }

                using StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                string body = await reader.ReadToEndAsync().ConfigureAwait(false);
                string? session = context.Request.Headers["Mcp-Session-Id"];
                lock (Requests) Requests.Add(context.Request.HttpMethod + " " + session + " " + context.Request.Headers["Authorization"] + " " + body);

                string answer = String.Empty;
                if (body.Contains("\"initialize\"", StringComparison.Ordinal))
                {
                    _Sessions++;
                    context.Response.Headers["Mcp-Session-Id"] = "s" + _Sessions;
                    context.Response.ContentType = "application/json";
                    answer = "{\n  \"jsonrpc\": \"2.0\",\n  \"id\": 1,\n  \"result\": { \"protocolVersion\": \"2025-06-18\" }\n}";
                }
                else if (context.Request.HttpMethod == "DELETE" || body.Contains("notifications/", StringComparison.Ordinal))
                {
                    context.Response.StatusCode = 202;
                }
                else if (session == "s1")
                {
                    context.Response.StatusCode = 404;
                }
                else
                {
                    context.Response.ContentType = "text/event-stream";
                    answer = "event: message\ndata: {\"jsonrpc\":\"2.0\",\"id\":2,\"result\":{\"session\":\"" + session + "\"}}\n\n";
                }

                byte[] bytes = Encoding.UTF8.GetBytes(answer);
                context.Response.ContentLength64 = bytes.Length;
                await context.Response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
                context.Response.Close();
            }
        }
    }
}
