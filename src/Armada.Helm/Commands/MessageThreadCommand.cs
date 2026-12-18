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

            Table table = new Table();
            table.AddColumn(new TableColumn("ID").NoWrap());
            foreach (string column in new[] { "State", "Subject", "Messages", "Last message (UTC)" }) table.AddColumn(column);
            foreach (MessageThread thread in page.Objects)
                table.AddRow(Markup.Escape(thread.Id), thread.State.ToString(), Markup.Escape(thread.Subject), thread.MessageCount.ToString(), thread.LastMessageUtc.ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            if (page.TotalRecords > page.Objects.Count) AnsiConsole.MarkupLine("[dim]" + page.Objects.Count + " of " + page.TotalRecords + " threads.[/]");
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
