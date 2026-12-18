namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// List agent tasks, or show one with its history.
    /// </summary>
    [Description("List the work managers assigned to their direct reports, or show one task")]
    public class AgentTasksCommand : BaseCommand<AgentTasksSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AgentTasksSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            EnumerationResult<AgentTask>? page = await PostAsync<EnumerationResult<AgentTask>>(AppendPagination("/api/v1/agent-tasks/enumerate", settings),
                new AgentTaskEnumerateRequest { Status = settings.Status, EmployeeId = settings.Employee }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No tasks.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "ID", "Kind", "State", "From", "To", "Title", "Created (UTC)" }) table.AddColumn(column);
            foreach (AgentTask task in page.Objects)
                table.AddRow(Markup.Escape(task.Id), task.Kind.ToString(), task.State.ToString(), Markup.Escape(task.CallerEmployeeId ?? task.CallerUserId ?? ""),
                    Markup.Escape(task.EmployeeId ?? ""), Markup.Escape(task.Title), task.CreatedUtc.ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }

        private async Task<int> ShowAsync(AgentTasksSettings settings)
        {
            AgentTaskDetail? detail = await GetAsync<AgentTaskDetail>("/api/v1/agent-tasks/" + Uri.EscapeDataString(settings.Id!.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(detail);
                return 0;
            }

            if (detail == null) return 1;
            AgentTask task = detail.Task;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(task.Id) + "[/] " + task.Kind + " " + task.State + ": " + Markup.Escape(task.Title));
            AnsiConsole.MarkupLine("  From " + Markup.Escape(task.CallerEmployeeId ?? task.CallerUserId ?? "") + " to " + Markup.Escape(task.EmployeeId ?? "") + ", depth " + task.Depth);
            if (task.VoyageId != null) AnsiConsole.MarkupLine("  Voyage " + Markup.Escape(task.VoyageId) + (task.MissionId == null ? "" : ", mission " + Markup.Escape(task.MissionId)));
            if (task.ConversationId != null) AnsiConsole.MarkupLine("  Conversation " + Markup.Escape(task.ConversationId));
            if (task.ResultText != null) AnsiConsole.MarkupLine("  Result: " + Markup.Escape(task.ResultText));
            if (task.ErrorText != null) AnsiConsole.MarkupLine("  [red]Error:[/] " + Markup.Escape(task.ErrorText));
            foreach (AgentTaskEvent step in detail.Events)
                AnsiConsole.MarkupLine("  " + step.CreatedUtc.ToString("yyyy-MM-dd HH:mm:ss") + " " + step.State + " [dim]" + Markup.Escape(step.Text ?? "") + "[/]");
            return 0;
        }
    }
}
