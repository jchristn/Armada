namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List message threads, or show one with its messages.
    /// </summary>
    [Description("List message threads, or show one with its messages")]
    public class MessageThreadCommand : BaseCommand<MessageThreadSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MessageThreadSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            EnumerationResult<MessageThread>? page = await PostAsync<EnumerationResult<MessageThread>>(AppendPagination("/api/v1/message-threads/enumerate", settings),
                new MessageThreadEnumerateRequest { Status = settings.Status, EmployeeId = settings.Employee }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No message threads.[/]");
                return 0;
            }

            Table table = OrganizationWords.TableWithId(null, "Subject", "State", "Messages", "ID");
            foreach (MessageThread thread in page.Objects)
                table.AddRow(Markup.Escape(thread.Subject) + "\n[dim]Last message " + OrganizationWords.Time(thread.LastMessageUtc) + "[/]", OrganizationWords.Say(thread.State), thread.MessageCount.ToString(), Markup.Escape(thread.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private async Task<int> ShowAsync(MessageThreadSettings settings)
        {
            MessageThreadDetail? detail = await GetAsync<MessageThreadDetail>("/api/v1/message-threads/" + Uri.EscapeDataString(settings.Id!.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(detail);
                return 0;
            }

            if (detail == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(detail.Thread.Subject) + "[/] [dim]" + Markup.Escape(detail.Thread.Id) + "[/]" + (detail.Thread.State == MessageThreadStateEnum.Closed ? " [gold1]closed: " + Markup.Escape(detail.Thread.ClosedReason ?? "") + "[/]" : ""));
            if (detail.Thread.MessageCount > detail.Messages.Count) AnsiConsole.MarkupLine("[dim]The latest " + detail.Messages.Count + " of " + detail.Thread.MessageCount + " messages.[/]");
            foreach (AgentMessage message in detail.Messages)
            {
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine("[bold]" + Markup.Escape(message.SenderName ?? message.SenderEmployeeId ?? message.SenderUserId ?? "") + "[/] to " + Markup.Escape(String.Join(", ", message.Recipients.Select(r => r.Name ?? r.EmployeeId ?? r.UserId ?? "")))
                    + (message.Urgency == InboxUrgencyEnum.Urgent ? " [red]urgent[/]" : "") + " [dim]" + message.CreatedUtc.ToString("yyyy-MM-dd HH:mm") + " UTC" + (message.Recipients.Exists(r => r.DeliveredUtc == null) ? ", not read by everybody yet" : "") + "[/]");
                AnsiConsole.MarkupLine(Markup.Escape(message.BodyText));
            }

            return 0;
        }
    }
}
