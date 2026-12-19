namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Send a message to employees, or answer a thread.
    /// </summary>
    [Description("Send a message to employees, or answer a thread")]
    public class MessageSendCommand : BaseCommand<MessageSendSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MessageSendSettings settings, CancellationToken cancellationToken)
        {
            MessageSendRequest request = new MessageSendRequest
            {
                To = settings.To == null || settings.To.Length == 0 ? null : new List<string>(settings.To),
                MessageThreadId = settings.Thread,
                Subject = settings.Subject,
                Body = settings.Text,
                Urgency = settings.Urgent ? InboxUrgencyEnum.Urgent : InboxUrgencyEnum.Normal
            };
            if (request.To == null && String.IsNullOrWhiteSpace(request.MessageThreadId))
            {
                AnsiConsole.MarkupLine("[red]Name a recipient with --to, or a thread to answer with --thread.[/]");
                return 1;
            }

            AgentMessage? sent = await PostAsync<AgentMessage>("/api/v1/messages", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(sent);
                return 0;
            }

            if (sent == null) return 1;
            AnsiConsole.MarkupLine("[green]Sent[/] to " + Markup.Escape(String.Join(", ", sent.Recipients.Select(r => r.Name ?? r.EmployeeId ?? r.UserId ?? ""))) + ".");
            AnsiConsole.MarkupLine("  Read the answers with [bold]armada message thread " + Markup.Escape(sent.MessageThreadId) + "[/]");
            return 0;
        }
    }
}
