namespace Armada.Server.Remote
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Remote;
    using Armada.Core.Settings;
    using Voltaic.A2A;
    using Voltaic.Mcp;
    using Artifact = Voltaic.A2A.Artifact;

    /// <summary>
    /// Talks to the agents behind remote employees with Voltaic (AG-4.13): Agent Cards through <see cref="A2ACardResolver"/>
    /// and <see cref="A2ACardVerifier"/>, A2A tasks through <see cref="A2AClient"/> or <see cref="A2AHttpJsonClient"/>
    /// followed by stream or polling, and MCP tools through <see cref="McpHttpClient"/>. Every request goes through a handler
    /// under the outbound address policy, and carries only the agent's own credential.
    /// </summary>
    public sealed class VoltaicRemoteAgentClient : IRemoteAgentClient
    {
        #region Public-Members

        #endregion

        #region Private-Members

        // A stage's answer is stored and put into the next prompt, so it ends. A stream that never stops would otherwise fill memory.
        internal const int MaxAnswerLength = 1048576;
        private const int _MaxResponseBytes = 16777216;

        private readonly IRemoteOutboundHandlers _Outbound;
        private readonly RemoteEmployeeSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="outbound">Handlers under the outbound policy.</param>
        /// <param name="settings">Remote employee settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public VoltaicRemoteAgentClient(IRemoteOutboundHandlers outbound, RemoteEmployeeSettings settings)
        {
            _Outbound = outbound ?? throw new ArgumentNullException(nameof(outbound));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RemoteCardCheck> FetchCardAsync(string? tenantId, string endpoint, string? previousETag, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(endpoint)) throw new ArgumentNullException(nameof(endpoint));
            using HttpClient http = new HttpClient(await _Outbound.CreateHandlerAsync(tenantId, token).ConfigureAwait(false), true) { Timeout = TimeSpan.FromSeconds(30) };
            using A2ACardResolver resolver = new A2ACardResolver(http);
            A2ACardFetchResult? previous = null;
            A2ACardFetchResult fetched = await resolver.FetchAgentCardAsync(endpoint, previous, token).ConfigureAwait(false);
            RemoteCardCheck check = new RemoteCardCheck { Json = fetched.Json, ETag = fetched.ETag, NotModified = fetched.IsNotModified };
            if (previousETag != null && fetched.ETag != null && String.Equals(previousETag, fetched.ETag, StringComparison.Ordinal)) check.NotModified = true;
            check.Signed = fetched.Card.Signatures != null && fetched.Card.Signatures.Count > 0;
            if (check.Signed)
            {
                IA2ACardKeyResolver? keys = _Outbound.KeysFor(tenantId, new Uri(endpoint), http);
                if (keys == null)
                {
                    check.SignatureError = "no key is trusted for " + new Uri(endpoint).GetLeftPart(UriPartial.Authority);
                }
                else
                {
                    A2ACardVerificationResult verified = await new A2ACardVerifier(keys).VerifyAsync(fetched.Json, token).ConfigureAwait(false);
                    check.Verified = verified.IsValid;
                    if (!verified.IsValid) check.SignatureError = verified.Error ?? String.Join("; ", verified.Signatures.Select(s => s.Error).Where(e => e != null));
                }
            }

            return check;
        }

        /// <inheritdoc />
        public Task<RemoteRunResult> RunAsync(RemoteAgent agent, string? credential, RemoteWorkRequest work, Func<RemoteRunResult, Task>? onAccepted, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(agent);
            ArgumentNullException.ThrowIfNull(work);
            return agent.Protocol == RemoteProtocolEnum.Mcp ? RunMcpAsync(agent, credential, work, token) : RunA2AAsync(agent, credential, work, onAccepted, token);
        }

        #endregion

        #region Private-Methods

        private async Task<RemoteRunResult> RunA2AAsync(RemoteAgent agent, string? credential, RemoteWorkRequest work, Func<RemoteRunResult, Task>? onAccepted, CancellationToken token)
        {
            Voltaic.A2A.AgentCard? card = String.IsNullOrEmpty(agent.CardJson) ? null : JsonSerializer.Deserialize<Voltaic.A2A.AgentCard>(agent.CardJson, A2AJson.DefaultOptions);
            if (card == null) return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Error = "The remote employee has no accepted Agent Card." };
            AgentInterface? jsonRpc = card.SupportedInterfaces.FirstOrDefault(i => String.Equals(i.ProtocolBinding, "JSONRPC", StringComparison.OrdinalIgnoreCase));
            AgentInterface? httpJson = card.SupportedInterfaces.FirstOrDefault(i => String.Equals(i.ProtocolBinding, "HTTP+JSON", StringComparison.OrdinalIgnoreCase));
            if (jsonRpc == null && httpJson == null) return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Error = "The Agent Card names no JSON-RPC or HTTP+JSON interface." };

            string address = (jsonRpc ?? httpJson)!.Url;
            if (!String.IsNullOrEmpty(credential) && !MayCarry(agent.Endpoint, address))
                return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Error = "The Agent Card names " + address + ", which is not HTTPS and not the address the credential was given for, so the credential was not sent. The agent needs an HTTPS interface." };

            HttpClient http = new HttpClient(await _Outbound.CreateHandlerAsync(agent.TenantId, token).ConfigureAwait(false), true) { Timeout = System.Threading.Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = _MaxResponseBytes };
            if (!String.IsNullOrEmpty(credential)) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", credential);
            using RemoteA2AChannel channel = jsonRpc != null ? new RemoteA2AChannel(new A2AClient(jsonRpc.Url, http)) : new RemoteA2AChannel(new A2AHttpJsonClient(httpJson!.Url, http));
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(work.TimeoutSeconds));
            RemoteRunResult result = new RemoteRunResult { State = AgentTaskStateEnum.Submitted };
            bool accepted = false;
            try
            {
                bool streaming = card.Capabilities?.Streaming == true;
                // Without a stream the agent answers at once with the task, which is then polled, so it can be cancelled.
                SendMessageRequest request = new SendMessageRequest
                {
                    Message = MessageFor(work),
                    Configuration = new SendMessageConfiguration { AcceptedOutputModes = new List<string> { "text/plain", "application/json" }, ReturnImmediately = !streaming }
                };
                if (streaming)
                {
                    await foreach (StreamResponse update in channel.StreamAsync(request, timeout.Token).ConfigureAwait(false))
                    {
                        if (update.Message != null && update.Task == null && update.StatusUpdate == null) Read(result, update.Message, AgentTaskStateEnum.Completed);
                        if (update.Task != null) Read(result, update.Task);
                        if (update.StatusUpdate != null)
                        {
                            result.RemoteTaskId ??= update.StatusUpdate.TaskId;
                            result.RemoteContextId ??= update.StatusUpdate.ContextId;
                            result.State = StateOf(update.StatusUpdate.Status.State);
                            if (update.StatusUpdate.Status.Message != null) AddParts(result, update.StatusUpdate.Status.Message.Parts);
                            if (IsFinal(result.State) && result.State != AgentTaskStateEnum.Completed && result.Error == null && result.RawText != null) result.Error = Clip(result.RawText);
                        }

                        if (update.ArtifactUpdate != null) AddParts(result, update.ArtifactUpdate.Artifact.Parts);
                        if (IsTooLong(result)) break;
                        if (!accepted && result.RemoteTaskId != null && onAccepted != null) { accepted = true; await onAccepted(result).ConfigureAwait(false); }
                        if (IsFinal(result.State)) break;
                    }
                }
                else
                {
                    SendMessageResponse response = await channel.SendAsync(request, timeout.Token).ConfigureAwait(false);
                    if (response.Message != null) Read(result, response.Message, AgentTaskStateEnum.Completed);
                    if (response.Task != null) Read(result, response.Task);
                    while (result.RemoteTaskId != null && !IsFinal(result.State))
                    {
                        if (!accepted && onAccepted != null) { accepted = true; await onAccepted(result).ConfigureAwait(false); }
                        await Task.Delay(_Settings.PollIntervalMs, timeout.Token).ConfigureAwait(false);
                        Read(result, await channel.GetAsync(result.RemoteTaskId, timeout.Token).ConfigureAwait(false));
                    }
                }

                if (IsTooLong(result))
                {
                    if (!IsFinal(result.State)) await CancelAtAgentAsync(channel, result.RemoteTaskId).ConfigureAwait(false);
                    return new RemoteRunResult
                    {
                        State = AgentTaskStateEnum.Failed, RemoteTaskId = result.RemoteTaskId, RemoteContextId = result.RemoteContextId,
                        Error = "The agent's answer is longer than " + MaxAnswerLength + " characters; Armada stopped reading it."
                    };
                }

                if (!IsFinal(result.State) && result.State != AgentTaskStateEnum.InputRequired && result.State != AgentTaskStateEnum.AuthRequired)
                {
                    result.State = AgentTaskStateEnum.Failed;
                    result.Error = "The agent closed the task without ending it.";
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                await CancelAtAgentAsync(channel, result.RemoteTaskId).ConfigureAwait(false);
                return new RemoteRunResult
                {
                    State = AgentTaskStateEnum.Failed, Unreachable = true, RemoteTaskId = result.RemoteTaskId, RemoteContextId = result.RemoteContextId,
                    Error = "The agent did not finish within " + work.TimeoutSeconds + " seconds; Armada cancelled the task."
                };
            }
            catch (OperationCanceledException)
            {
                await CancelAtAgentAsync(channel, result.RemoteTaskId).ConfigureAwait(false);
                return new RemoteRunResult { State = AgentTaskStateEnum.Canceled, RemoteTaskId = result.RemoteTaskId, RemoteContextId = result.RemoteContextId, Error = "Cancelled." };
            }
            catch (HttpRequestException ex)
            {
                return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Unreachable = true, RemoteTaskId = result.RemoteTaskId, Error = "The agent could not be reached: " + ex.Message };
            }
            catch (A2AProtocolException ex)
            {
                return new RemoteRunResult { State = AgentTaskStateEnum.Failed, RemoteTaskId = result.RemoteTaskId, Error = "The agent refused the task: " + ex.Message };
            }

            return result;
        }

        private async Task<RemoteRunResult> RunMcpAsync(RemoteAgent agent, string? credential, RemoteWorkRequest work, CancellationToken token)
        {
            if (String.IsNullOrEmpty(agent.McpTool)) return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Error = "The remote employee names no MCP tool." };
            Uri endpoint = new Uri(agent.Endpoint);
            using McpHttpClient client = new McpHttpClient(await _Outbound.CreateHandlerAsync(agent.TenantId, token).ConfigureAwait(false), true);
            if (!String.IsNullOrEmpty(credential)) client.SetRequestHeader("Authorization", "Bearer " + credential);
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(work.TimeoutSeconds));
            try
            {
                string baseUrl = endpoint.GetLeftPart(UriPartial.Authority);
                string path = String.IsNullOrEmpty(endpoint.AbsolutePath) || endpoint.AbsolutePath == "/" ? "/mcp" : endpoint.AbsolutePath;
                if (!await client.ConnectStreamableAsync(baseUrl, path, timeout.Token).ConfigureAwait(false))
                    return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Unreachable = true, Error = "The MCP server did not accept the connection." };
                object call = new { name = agent.McpTool, arguments = new Dictionary<string, object?> { ["text"] = work.Text, ["duty"] = work.Duty?.ToString(), ["taskId"] = work.TaskId } };
                object raw = await client.CallAsync<object>("tools/call", call, work.TimeoutSeconds * 1000, timeout.Token).ConfigureAwait(false);
                string answer = JsonSerializer.Serialize(raw);
                if (answer.Length > 2 * MaxAnswerLength) return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Error = "The tool's answer is too long for Armada to keep." };
                RemoteMcpResult parsed = JsonSerializer.Deserialize<RemoteMcpResult>(answer, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? new RemoteMcpResult();
                string text = String.Join("\n", parsed.Content.Where(c => String.Equals(c.Type, "text", StringComparison.Ordinal) && c.Text != null).Select(c => c.Text));
                return new RemoteRunResult
                {
                    State = parsed.IsError == true ? AgentTaskStateEnum.Failed : AgentTaskStateEnum.Completed,
                    RawText = text.Length == 0 ? null : text,
                    DataJson = parsed.StructuredContent == null ? null : JsonSerializer.Serialize(parsed.StructuredContent),
                    Error = parsed.IsError == true ? "The tool failed: " + (text.Length > 500 ? text.Substring(0, 500) : text) : null
                };
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Unreachable = true, Error = "The MCP server did not answer within " + work.TimeoutSeconds + " seconds." };
            }
            catch (HttpRequestException ex)
            {
                return new RemoteRunResult { State = AgentTaskStateEnum.Failed, Unreachable = true, Error = "The MCP server could not be reached: " + ex.Message };
            }
        }

        private static Message MessageFor(RemoteWorkRequest work)
        {
            ChainMetadata chain = new ChainMetadata { TaskId = work.TaskId, LineageId = work.ContextId, Hop = work.Hop, Duty = work.Duty?.ToString() };
            return new Message
            {
                Role = Role.User,
                MessageId = Guid.NewGuid().ToString("N"),
                ContextId = work.ContextId,
                Parts = new List<Part> { Part.FromText(work.Text) },
                Metadata = new Dictionary<string, object?> { [ChainMetadata.Key] = chain }
            };
        }

        private static async Task CancelAtAgentAsync(RemoteA2AChannel channel, string? taskId)
        {
            if (taskId == null) return;
            try
            {
                using CancellationTokenSource cancel = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await channel.CancelAsync(taskId, cancel.Token).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The agent may have ended or gone; the task is ended on Armada's side either way.
            }
        }

        private static void Read(RemoteRunResult result, Voltaic.A2A.AgentTask task)
        {
            result.RemoteTaskId = task.Id;
            result.RemoteContextId = task.ContextId;
            result.State = StateOf(task.Status.State);
            if (IsFinal(result.State) || result.State == AgentTaskStateEnum.InputRequired)
            {
                result.RawText = null;
                result.DataJson = null;
                if (task.Artifacts != null) foreach (Artifact artifact in task.Artifacts) AddParts(result, artifact.Parts);
                if (task.Status.Message != null) AddParts(result, task.Status.Message.Parts);
                if (result.State != AgentTaskStateEnum.Completed && result.Error == null && result.RawText != null) result.Error = Clip(result.RawText);
            }
        }

        private static void Read(RemoteRunResult result, Message message, AgentTaskStateEnum state)
        {
            result.RemoteTaskId ??= message.TaskId;
            result.RemoteContextId ??= message.ContextId;
            AddParts(result, message.Parts);
            result.State = state;
        }

        private static void AddParts(RemoteRunResult result, List<Part> parts)
        {
            AddText(result, parts);
            foreach (Part part in parts)
            {
                if (part.Data != null && result.DataJson == null) result.DataJson = JsonSerializer.Serialize(part.Data);
            }
        }

        private static bool IsTooLong(RemoteRunResult result)
        {
            return (result.RawText?.Length ?? 0) + (result.DataJson?.Length ?? 0) > MaxAnswerLength;
        }

        // The person who named the credential chose the endpoint. The card names its own addresses, and over plain HTTP anyone on
        // the way to another one could read the credential.
        private static bool MayCarry(string endpoint, string address)
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? target)) return false;
            return target.Scheme == Uri.UriSchemeHttps || Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? chosen) && String.Equals(chosen.GetLeftPart(UriPartial.Authority), target.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
        }

        private static string Clip(string text)
        {
            return text.Length > 500 ? text.Substring(0, 500) : text;
        }

        private static void AddText(RemoteRunResult result, List<Part> parts)
        {
            StringBuilder sb = new StringBuilder(result.RawText ?? String.Empty);
            foreach (Part part in parts)
            {
                if (String.IsNullOrEmpty(part.Text)) continue;
                // An agent gives its answer as an artifact and often again as the message of the last status.
                if (String.Equals(result.RawText, part.Text, StringComparison.Ordinal)) continue;
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(part.Text);
            }

            result.RawText = sb.Length == 0 ? null : sb.ToString();
        }

        private static AgentTaskStateEnum StateOf(TaskState state)
        {
            switch (state)
            {
                case TaskState.Submitted: return AgentTaskStateEnum.Submitted;
                case TaskState.Working: return AgentTaskStateEnum.Working;
                case TaskState.Completed: return AgentTaskStateEnum.Completed;
                case TaskState.Failed: return AgentTaskStateEnum.Failed;
                case TaskState.Canceled: return AgentTaskStateEnum.Canceled;
                case TaskState.InputRequired: return AgentTaskStateEnum.InputRequired;
                case TaskState.Rejected: return AgentTaskStateEnum.Rejected;
                case TaskState.AuthRequired: return AgentTaskStateEnum.AuthRequired;
                default: return AgentTaskStateEnum.Submitted;
            }
        }

        private static bool IsFinal(AgentTaskStateEnum state)
        {
            return state == AgentTaskStateEnum.Completed || state == AgentTaskStateEnum.Failed || state == AgentTaskStateEnum.Canceled || state == AgentTaskStateEnum.Rejected;
        }

        #endregion
    }
}
