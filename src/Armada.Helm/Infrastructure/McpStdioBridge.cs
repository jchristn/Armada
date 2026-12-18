namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Passes MCP messages between a harness that speaks stdio (one JSON-RPC message on each line) and the running Admiral's
    /// HTTP MCP endpoint. It holds no tools, opens no database and decides nothing: the Admiral answers every message, with the
    /// authority of the credential the bridge was given. Standard output carries messages only; everything else goes to the
    /// error stream.
    /// </summary>
    public sealed class McpStdioBridge : IDisposable
    {
        #region Private-Members

        private const string _SessionHeader = "Mcp-Session-Id";
        private const string _ProtocolHeader = "MCP-Protocol-Version";
        private const string _InitializedMessage = "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}";
        private const int _ServerErrorCode = -32000;
        private const int _ParseErrorCode = -32700;
        private static readonly TimeSpan _DrainTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _CloseTimeout = TimeSpan.FromSeconds(2);

        private readonly HttpClient _Client;
        private readonly string _McpUrl;
        private readonly McpBridgeCredential _Credential;
        private readonly TextWriter _Output;
        private readonly TextWriter _Errors;
        private readonly SemaphoreSlim _OutputLock = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _SessionLock = new SemaphoreSlim(1, 1);

        private string? _InitializeMessage = null;
        private volatile string? _SessionId = null;
        private volatile string? _ProtocolVersion = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="mcpUrl">The Admiral's MCP URL.</param>
        /// <param name="credential">Credential to send.</param>
        /// <param name="output">Where answers go, one on each line.</param>
        /// <param name="errors">Where problems are written.</param>
        /// <exception cref="ArgumentNullException">An argument is null or empty.</exception>
        public McpStdioBridge(string mcpUrl, McpBridgeCredential credential, TextWriter output, TextWriter errors)
        {
            if (String.IsNullOrWhiteSpace(mcpUrl)) throw new ArgumentNullException(nameof(mcpUrl));
            _McpUrl = mcpUrl;
            _Credential = credential ?? throw new ArgumentNullException(nameof(credential));
            _Output = output ?? throw new ArgumentNullException(nameof(output));
            _Errors = errors ?? throw new ArgumentNullException(nameof(errors));
            // A redirect would carry the token to another address. A tool may run for as long as it needs.
            _Client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Timeout.InfiniteTimeSpan };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Pass messages until the input ends.
        /// </summary>
        /// <param name="input">The harness's messages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">input is null.</exception>
        public async Task RunAsync(TextReader input, CancellationToken token = default)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            List<Task> running = new List<Task>();
            try
            {
                while (true)
                {
                    string? line = await input.ReadLineAsync(token).ConfigureAwait(false);
                    if (line == null) break;
                    if (String.IsNullOrWhiteSpace(line)) continue;

                    JsonNode? message;
                    try
                    {
                        message = JsonNode.Parse(line);
                    }
                    catch (JsonException)
                    {
                        await WriteErrorAsync(null, _ParseErrorCode, "The message is not JSON.", token).ConfigureAwait(false);
                        continue;
                    }

                    JsonNode? id = (message as JsonObject)?["id"];
                    string? method = (message as JsonObject)?["method"]?.ToString();
                    running.RemoveAll(t => t.IsCompleted);
                    Task passing = PassAsync(line, id, method, token);
                    // The session starts with initialize, and a notification keeps its place in the order. Calls run side by side.
                    if (id == null || String.Equals(method, "initialize", StringComparison.Ordinal)) await passing.ConfigureAwait(false);
                    else running.Add(passing);
                }

                await Task.WhenAny(Task.WhenAll(running), Task.Delay(_DrainTimeout, token)).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            finally
            {
                await CloseSessionAsync().ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Release the connection.
        /// </summary>
        public void Dispose()
        {
            _Client.Dispose();
        }

        #endregion

        #region Private-Methods

        private async Task PassAsync(string line, JsonNode? id, string? method, CancellationToken token)
        {
            try
            {
                bool initialize = String.Equals(method, "initialize", StringComparison.Ordinal);
                if (initialize)
                {
                    _InitializeMessage = line;
                    _SessionId = null;
                    _ProtocolVersion = null;
                }

                string? session = _SessionId;
                HttpResponseMessage response = await SendAsync(line, token).ConfigureAwait(false);
                try
                {
                    if (response.StatusCode == HttpStatusCode.NotFound && session != null && await RenewSessionAsync(session, token).ConfigureAwait(false))
                    {
                        response.Dispose();
                        response = await SendAsync(line, token).ConfigureAwait(false);
                    }

                    await AnswerAsync(response, id, initialize, token).ConfigureAwait(false);
                }
                finally
                {
                    response.Dispose();
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException || ex is OperationCanceledException)
            {
                await FailAsync(id, "The Armada Admiral at " + _McpUrl + " cannot be reached: " + ex.Message + " Start it with: armada server start", token).ConfigureAwait(false);
            }
        }

        private async Task<HttpResponseMessage> SendAsync(string body, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, _McpUrl)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            AddHeaders(request);
            return await _Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        }

        private void AddHeaders(HttpRequestMessage request)
        {
            request.Headers.TryAddWithoutValidation(_Credential.HeaderName, _Credential.HeaderValue);
            string? session = _SessionId;
            string? version = _ProtocolVersion;
            if (session != null) request.Headers.TryAddWithoutValidation(_SessionHeader, session);
            if (version != null) request.Headers.TryAddWithoutValidation(_ProtocolHeader, version);
        }

        private async Task AnswerAsync(HttpResponseMessage response, JsonNode? id, bool initialize, CancellationToken token)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
            {
                await FailAsync(id, _Credential.IsRunToken
                    ? "Armada refused the token of this run: the run has ended, or it was stopped."
                    : "Armada refused this machine's harness token: it was revoked, it has expired, or its owner's account is off. Run armada mcp install again.", token).ConfigureAwait(false);
                return;
            }

            List<string> messages = await ReadMessagesAsync(response, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode && (messages.Count == 0 || !IsRpcMessage(messages[0])))
            {
                await FailAsync(id, _McpUrl + " answered HTTP " + (int)response.StatusCode + ", which is not an answer of Armada's MCP endpoint.", token).ConfigureAwait(false);
                return;
            }

            if (initialize && response.IsSuccessStatusCode) RememberSession(response, messages);
            if (id == null) return;
            if (messages.Count == 0)
            {
                await FailAsync(id, _McpUrl + " sent no answer.", token).ConfigureAwait(false);
                return;
            }

            foreach (string message in messages) await WriteLineAsync(message, token).ConfigureAwait(false);
        }

        private static async Task<List<string>> ReadMessagesAsync(HttpResponseMessage response, CancellationToken token)
        {
            List<string> messages = new List<string>();
            string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            if (String.IsNullOrWhiteSpace(body)) return messages;
            if (!String.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
            {
                messages.Add(body);
                return messages;
            }

            StringBuilder data = new StringBuilder();
            foreach (string raw in body.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
            {
                if (raw.StartsWith("data:", StringComparison.Ordinal))
                {
                    if (data.Length > 0) data.Append('\n');
                    data.Append(raw.AsSpan(5).TrimStart(' '));
                }
                else if (raw.Length == 0 && data.Length > 0)
                {
                    messages.Add(data.ToString());
                    data.Clear();
                }
            }

            if (data.Length > 0) messages.Add(data.ToString());
            return messages;
        }

        private void RememberSession(HttpResponseMessage response, List<string> messages)
        {
            if (response.Headers.TryGetValues(_SessionHeader, out IEnumerable<string>? values))
            {
                foreach (string value in values) _SessionId = value;
            }

            foreach (string message in messages)
            {
                string? version = ParseOrNull(message)?["result"]?["protocolVersion"]?.ToString();
                if (!String.IsNullOrWhiteSpace(version)) _ProtocolVersion = version;
            }
        }

        // The Admiral forgets its MCP sessions when it restarts. The harness does not need to know: the bridge introduces itself
        // again with the harness's own first message.
        private async Task<bool> RenewSessionAsync(string expired, CancellationToken token)
        {
            await _SessionLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_InitializeMessage == null) return false;
                if (!String.Equals(_SessionId, expired, StringComparison.Ordinal)) return _SessionId != null;
                _SessionId = null;
                using (HttpResponseMessage response = await SendAsync(_InitializeMessage, token).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode) return false;
                    RememberSession(response, await ReadMessagesAsync(response, token).ConfigureAwait(false));
                }

                using (HttpResponseMessage acknowledged = await SendAsync(_InitializedMessage, token).ConfigureAwait(false)) { }
                await _Errors.WriteLineAsync("armada mcp stdio: the Admiral restarted; the MCP session was started again.").ConfigureAwait(false);
                return true;
            }
            finally
            {
                _SessionLock.Release();
            }
        }

        private async Task CloseSessionAsync()
        {
            if (_SessionId == null) return;
            try
            {
                using CancellationTokenSource timeout = new CancellationTokenSource(_CloseTimeout);
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Delete, _McpUrl);
                AddHeaders(request);
                using HttpResponseMessage response = await _Client.SendAsync(request, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException || ex is OperationCanceledException)
            {
                // The Admiral ends an idle session by itself.
            }
        }

        private async Task FailAsync(JsonNode? id, string message, CancellationToken token)
        {
            await _Errors.WriteLineAsync("armada mcp stdio: " + message).ConfigureAwait(false);
            if (id != null) await WriteErrorAsync(id, _ServerErrorCode, message, token).ConfigureAwait(false);
        }

        private Task WriteErrorAsync(JsonNode? id, int code, string message, CancellationToken token)
        {
            JsonObject error = new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = id?.DeepClone(),
                ["error"] = new JsonObject { ["code"] = code, ["message"] = message }
            };
            return WriteLineAsync(error.ToJsonString(), token);
        }

        private async Task WriteLineAsync(string message, CancellationToken token)
        {
            // Line breaks in JSON are only whitespace between its parts; one inside a string is escaped.
            string line = message.Replace('\r', ' ').Replace('\n', ' ');
            await _OutputLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await _Output.WriteAsync((line + "\n").AsMemory(), token).ConfigureAwait(false);
                await _Output.FlushAsync(token).ConfigureAwait(false);
            }
            finally
            {
                _OutputLock.Release();
            }
        }

        private static bool IsRpcMessage(string message)
        {
            return ParseOrNull(message)?["jsonrpc"] != null;
        }

        private static JsonObject? ParseOrNull(string message)
        {
            try
            {
                return JsonNode.Parse(message) as JsonObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
