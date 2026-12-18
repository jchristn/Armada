namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Helm.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A live <c>armada mcp stdio</c> child process with a line-oriented JSON-RPC reader.
    /// </summary>
    public sealed class McpStdioProcess : IDisposable
    {
        private const int _ReadTimeoutMs = 60000;
        private readonly Process _Process;
        private readonly StringBuilder _Stderr = new StringBuilder();

        private McpStdioProcess(Process process)
        {
            _Process = process;
        }

        /// <summary>
        /// What the process wrote to its error stream so far.
        /// </summary>
        public string StandardError
        {
            get { lock (_Stderr) return _Stderr.ToString(); }
        }

        /// <summary>
        /// Start the bridge with the test sandbox's settings and credential store.
        /// </summary>
        /// <param name="serverUrl">--server.</param>
        /// <param name="mcpUrl">--mcp-url.</param>
        /// <param name="token">ARMADA_TOKEN, or null for the stored harness token.</param>
        /// <param name="environment">Further environment variables, or null.</param>
        /// <returns>The process.</returns>
        public static McpStdioProcess Start(string serverUrl, string mcpUrl, string? token, Dictionary<string, string>? environment = null)
        {
            ProcessStartInfo info = HelmChild.StartInfo("mcp", "stdio", "--server", serverUrl, "--mcp-url", mcpUrl);
            info.RedirectStandardInput = true;
            if (token != null) info.Environment[AdmiralTargetResolver.TokenEnvironmentVariable] = token;
            foreach (KeyValuePair<string, string> pair in environment ?? new Dictionary<string, string>()) info.Environment[pair.Key] = pair.Value;
            Process process = Process.Start(info) ?? throw new InvalidOperationException("could not start armada mcp stdio");
            McpStdioProcess session = new McpStdioProcess(process);
            process.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (session._Stderr) session._Stderr.AppendLine(e.Data); };
            process.BeginErrorReadLine();
            return session;
        }

        /// <summary>
        /// Send initialize and the notification that follows it.
        /// </summary>
        /// <returns>The answer to initialize.</returns>
        public async Task<string> InitializeAsync()
        {
            string answer = await CallAsync(1, "initialize", "{\"protocolVersion\":\"2025-06-18\",\"capabilities\":{},\"clientInfo\":{\"name\":\"armada-test\",\"version\":\"1.0\"}}").ConfigureAwait(false);
            await NotifyAsync("notifications/initialized").ConfigureAwait(false);
            return answer;
        }

        /// <summary>
        /// Send a notification.
        /// </summary>
        /// <param name="method">Method.</param>
        /// <returns>Task.</returns>
        public Task NotifyAsync(string method)
        {
            return SendAsync("{\"jsonrpc\":\"2.0\",\"method\":\"" + method + "\"}");
        }

        /// <summary>
        /// Write one line.
        /// </summary>
        /// <param name="line">Line.</param>
        /// <returns>Task.</returns>
        public async Task SendAsync(string line)
        {
            await _Process.StandardInput.WriteLineAsync(line).ConfigureAwait(false);
            await _Process.StandardInput.FlushAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Send a request and read its answer.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="method">Method.</param>
        /// <param name="parameters">Parameters as JSON.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="TimeoutException">No answer came.</exception>
        public async Task<string> CallAsync(int id, string method, string parameters)
        {
            await SendAsync("{\"jsonrpc\":\"2.0\",\"id\":" + id + ",\"method\":\"" + method + "\",\"params\":" + parameters + "}").ConfigureAwait(false);
            using CancellationTokenSource timeout = new CancellationTokenSource(_ReadTimeoutMs);
            while (true)
            {
                string? line;
                try
                {
                    line = await _Process.StandardOutput.ReadLineAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw new TimeoutException("no stdio answer for id " + id + " within " + _ReadTimeoutMs + "ms; stderr: " + StandardError);
                }

                if (line == null) throw new EndOfStreamException("armada mcp stdio closed stdout before answering id " + id + "; stderr: " + StandardError);
                if (line.Contains("\"id\":" + id + "}", StringComparison.Ordinal) || line.Contains("\"id\":" + id + ",", StringComparison.Ordinal)) return line;
            }
        }

        /// <summary>
        /// Close the input and wait for the process to end.
        /// </summary>
        /// <returns>Exit code.</returns>
        public int Close()
        {
            try { _Process.StandardInput.Close(); } catch (Exception ex) when (ex is IOException || ex is InvalidOperationException) { }
            if (!_Process.WaitForExit(30000)) _Process.Kill(true);
            _Process.WaitForExit();
            return _Process.ExitCode;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Close();
            _Process.Dispose();
        }
    }
}
