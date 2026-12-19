namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;
    using Armada.Server.Remote;
    using Voltaic.A2A;

    /// <summary>
    /// <c>armada a2a send &lt;url-or-employee&gt; "&lt;text&gt;" [--stream]</c>: send a message to any A2A agent.
    /// </summary>
    [Description("Send a message to an A2A agent (any agent's URL, or an employee of the target Admiral)")]
    public class A2ASendCommand : A2ACommandBase<A2ASendSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, A2ASendSettings settings, CancellationToken cancellationToken)
        {
            string? url = await AgentUrlAsync(settings.Agent).ConfigureAwait(false);
            if (url == null)
            {
                WriteNotReachable(settings.Agent);
                return 1;
            }

            SendMessageRequest request = new SendMessageRequest
            {
                Message = new Message
                {
                    Role = Role.User,
                    MessageId = Guid.NewGuid().ToString("N"),
                    TaskId = settings.TaskId,
                    ContextId = settings.ContextId,
                    Parts = new List<Part> { Part.FromText(settings.Text) }
                }
            };

            using HttpClient http = CreateA2AClient(settings, url);
            try
            {
                using RemoteA2AChannel? client = await ConnectAsync(http, settings, url, cancellationToken).ConfigureAwait(false);
                if (client == null) return 1;
                if (settings.Stream) return await StreamAsync(client, request, settings, cancellationToken).ConfigureAwait(false);
                SendMessageResponse response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteResponseJson(response);
                    return 0;
                }

                if (response.Task != null)
                {
                    A2ARendering.WriteTask(response.Task);
                    if (response.Task.Status.State == TaskState.InputRequired) A2ARendering.WriteHowToAnswer(settings.Agent, response.Task.Id, response.Task.ContextId);
                    return Ended(response.Task.Status.State) && response.Task.Status.State != TaskState.Completed ? 1 : 0;
                }

                AnsiConsole.WriteLine(A2ARendering.TextOf(response.Message?.Parts));
                return 0;
            }
            catch (A2AProtocolException ex)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(ex.ErrorCode + ": " + ex.Message) + "[/]");
                return 1;
            }
            catch (HttpRequestException ex) when (ex.StatusCode != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(DescribeFailure(url, ex.StatusCode)) + "[/]");
                return 1;
            }
        }

        // An agent's card says at which address it speaks which binding, and neither has to be the address of the card. An
        // address without a card is taken for the JSON-RPC address itself. An Admiral answers JSON-RPC at every employee's
        // address, and its own credential stays on the address it was made for.
        private async Task<RemoteA2AChannel?> ConnectAsync(HttpClient http, A2ASendSettings settings, string url, CancellationToken token)
        {
            AgentCard? card = IsTargetAdmiral(url) ? null : await CardAsync(http, url, token).ConfigureAwait(false);
            if (card == null) return new RemoteA2AChannel(new A2AClient(url, http));
            AgentInterface? jsonRpc = card.SupportedInterfaces.FirstOrDefault(i => String.Equals(i.ProtocolBinding, "JSONRPC", StringComparison.OrdinalIgnoreCase) && IsUrl(i.Url));
            AgentInterface? chosen = jsonRpc ?? card.SupportedInterfaces.FirstOrDefault(i => String.Equals(i.ProtocolBinding, "HTTP+JSON", StringComparison.OrdinalIgnoreCase) && IsUrl(i.Url));
            if (chosen == null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape("The Agent Card of " + url + " names no JSON-RPC or HTTP+JSON address. Read it with: armada a2a agent-card " + url) + "[/]");
                return null;
            }

            if (!String.IsNullOrEmpty(settings.AgentToken) && !SameOrigin(url, chosen.Url))
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape("The Agent Card sends tasks to " + chosen.Url + ", which is another server, and --agent-token goes only to the one you named. Nothing was sent. If you trust that address, give it instead.") + "[/]");
                return null;
            }

            return jsonRpc != null ? new RemoteA2AChannel(new A2AClient(chosen.Url, http)) : new RemoteA2AChannel(new A2AHttpJsonClient(chosen.Url, http));
        }

        private static async Task<AgentCard?> CardAsync(HttpClient http, string url, CancellationToken token)
        {
            using HttpResponseMessage response = await http.GetAsync(url.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? url : url + "/.well-known/agent-card.json", token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            try
            {
                return JsonSerializer.Deserialize<AgentCard>(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false), A2AJson.DefaultOptions);
            }
            catch (JsonException)
            {
                // A web page that answers every path is not a card.
                return null;
            }
        }

        private static bool SameOrigin(string left, string right)
        {
            return String.Equals(new Uri(left).GetLeftPart(UriPartial.Authority), new Uri(right).GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);
        }

        private async Task<int> StreamAsync(RemoteA2AChannel client, SendMessageRequest request, A2ASendSettings settings, CancellationToken token)
        {
            TaskState last = TaskState.Unspecified;
            string? taskId = null;
            string? contextId = null;
            await foreach (StreamResponse item in client.StreamAsync(request, token).ConfigureAwait(false))
            {
                if (IsJsonMode(settings))
                {
                    WriteResponseJson(item);
                }
                else if (item.Task != null)
                {
                    A2ARendering.WriteStatus(item.Task.Id, item.Task.Status.State, item.Task.Status.Message);
                }
                else if (item.StatusUpdate != null)
                {
                    A2ARendering.WriteStatus(item.StatusUpdate.TaskId, item.StatusUpdate.Status.State, item.StatusUpdate.Status.Message);
                }
                else if (item.ArtifactUpdate != null)
                {
                    AnsiConsole.WriteLine(A2ARendering.TextOf(item.ArtifactUpdate.Artifact.Parts));
                }
                else if (item.Message != null)
                {
                    AnsiConsole.WriteLine(A2ARendering.TextOf(item.Message.Parts));
                }

                if (item.Task != null) last = item.Task.Status.State;
                if (item.StatusUpdate != null) last = item.StatusUpdate.Status.State;
                taskId = item.Task?.Id ?? item.StatusUpdate?.TaskId ?? taskId;
                contextId = item.Task?.ContextId ?? item.StatusUpdate?.ContextId ?? contextId;
            }

            if (last == TaskState.InputRequired && taskId != null && !IsJsonMode(settings)) A2ARendering.WriteHowToAnswer(settings.Agent, taskId, contextId);

            return Ended(last) && last != TaskState.Completed ? 1 : 0;
        }

        private static bool Ended(TaskState state)
        {
            return state == TaskState.Completed || state == TaskState.Failed || state == TaskState.Canceled || state == TaskState.Rejected;
        }
    }
}
