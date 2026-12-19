namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The stubbed server behind a real port, for a CLI that opens its own connection.
    /// </summary>
    internal sealed class HelmStubServer : IDisposable
    {
        private readonly HttpListener _Listener;
        private readonly HttpMessageInvoker _Stub;
        private readonly string _Url;

        internal HelmStubServer(StubHttpHandler stub)
        {
            stub.Json("GET", "/api/v1/status/health", "{\"Status\":\"healthy\"}");
            _Stub = new HttpMessageInvoker(stub);
            _Listener = TestPorts.StartHttpListener(p => new[] { "http://127.0.0.1:" + p + "/" }, out int port);
            _Url = "http://127.0.0.1:" + port;
            _ = Task.Run(ServeAsync);
        }

        internal async Task<HelmCliRun> RunAsync(string name, params string[] args)
        {
            HelmCliRun run = await HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", _Url, "--token", "stub" }).ToArray()).ConfigureAwait(false);
            string? folder = Environment.GetEnvironmentVariable("ARMADA_TUI_UX_DIR");
            if (!String.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            if (!String.IsNullOrEmpty(folder)) await File.WriteAllTextAsync(Path.Combine(folder, "cli-" + name + ".txt"), run.Output + run.StandardOutput + run.StandardError).ConfigureAwait(false);
            return run;
        }

        // Runs a command that must succeed and stay within 80 columns.
        internal async Task<string> FitsAsync(string name, params string[] args)
        {
            HelmCliRun run = await RunAsync(name, args).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, name + ": " + run.StandardError + run.Output);
            foreach (string line in run.Output.Split('\n')) AssertTrue(line.TrimEnd().Length <= 80, name + ": over 80 columns: " + line);
            return run.Output;
        }

        public void Dispose()
        {
            _Listener.Close();
            _Stub.Dispose();
        }

        private async Task ServeAsync()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await _Listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (Exception e) when (e is HttpListenerException || e is ObjectDisposedException || e is InvalidOperationException)
                {
                    return;
                }

                using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(context.Request.HttpMethod), context.Request.Url);
                using StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                request.Content = new StringContent(await reader.ReadToEndAsync().ConfigureAwait(false), Encoding.UTF8, "application/json");
                using HttpResponseMessage response = await _Stub.SendAsync(request, CancellationToken.None).ConfigureAwait(false);
                byte[] body = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                context.Response.StatusCode = (int)response.StatusCode;
                context.Response.ContentType = "application/json";
                await context.Response.OutputStream.WriteAsync(body).ConfigureAwait(false);
                context.Response.Close();
            }
        }
    }
}
