namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;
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
                HelmConsole.Error.MarkupLine("[red]No exposed employee has that name.[/]");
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
            using A2AClient client = new A2AClient(url, http);
            try
            {
                if (settings.Stream) return await StreamAsync(client, request, settings, cancellationToken).ConfigureAwait(false);
                SendMessageResponse response = await client.SendMessageAsync(request, cancellationToken).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteResponseJson(response);
                    return 0;
                }

                if (response.Task != null)
                {
                    A2ARendering.WriteTask(response.Task);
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
        }

        private async Task<int> StreamAsync(A2AClient client, SendMessageRequest request, A2ASendSettings settings, CancellationToken token)
        {
            TaskState last = TaskState.Unspecified;
            await foreach (StreamResponse item in client.SendStreamingMessageAsync(request, token).ConfigureAwait(false))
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
            }

            return Ended(last) && last != TaskState.Completed ? 1 : 0;
        }

        private static bool Ended(TaskState state)
        {
            return state == TaskState.Completed || state == TaskState.Failed || state == TaskState.Canceled || state == TaskState.Rejected;
        }
    }
}
