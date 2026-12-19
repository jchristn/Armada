namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Sockets;
    using System.Text;
    using System.Threading.Tasks;

    /// <summary>
    /// A stand-in for the Admiral's MCP address that keeps what reaches it and answers every call the same.
    /// </summary>
    public sealed class RecordingMcpServer : IDisposable
    {
        /// <summary>
        /// Address.
        /// </summary>
        public string Url { get; }

        /// <summary>
        /// Bodies received, in order.
        /// </summary>
        public List<string> Bodies { get; } = new List<string>();

        /// <summary>
        /// Tokens received, in order.
        /// </summary>
        public List<string?> Tokens { get; } = new List<string?>();

        private readonly HttpListener _Listener = new HttpListener();

        /// <summary>
        /// Start on a free port.
        /// </summary>
        public RecordingMcpServer()
        {
            using TcpListener probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            string root = "http://127.0.0.1:" + ((IPEndPoint)probe.LocalEndpoint).Port + "/";
            probe.Stop();
            Url = root + "mcp";
            _Listener.Prefixes.Add(root);
            _Listener.Start();
            _ = Task.Run(ServeAsync);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Listener.Close();
        }

        private async Task ServeAsync()
        {
            try
            {
                while (true)
                {
                    HttpListenerContext context = await _Listener.GetContextAsync().ConfigureAwait(false);
                    using (StreamReader reader = new StreamReader(context.Request.InputStream)) Bodies.Add(await reader.ReadToEndAsync().ConfigureAwait(false));
                    Tokens.Add(context.Request.Headers["X-Token"]);
                    context.Response.Headers["Mcp-Session-Id"] = "session-1";
                    context.Response.ContentType = "application/json";
                    await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("{\"result\":\"ok\"}")).ConfigureAwait(false);
                    context.Response.Close();
                }
            }
            catch (Exception ex) when (ex is HttpListenerException || ex is ObjectDisposedException)
            {
                // Stopped.
            }
        }
    }
}
