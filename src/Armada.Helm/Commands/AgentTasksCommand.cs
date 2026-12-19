namespace Armada.Helm.Commands
{
    using System.Linq;
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List agent tasks, or show one with its history.
    /// </summary>
    [Description("List what employees were asked to do, by a manager, a person or a peer, or show one task")]
    public class AgentTasksCommand : EmployeeCommandBase<AgentTasksSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AgentTasksSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            string? employeeId = null;
            if (!String.IsNullOrWhiteSpace(settings.Employee))
            {
                Employee? employee = await ReadEmployeeAsync(settings.Employee).ConfigureAwait(false);
                if (employee == null) return 1;
                employeeId = employee.Id;
            }

            EnumerationResult<AgentTask>? page = await PostAsync<EnumerationResult<AgentTask>>(AppendPagination("/api/v1/agent-tasks/enumerate", settings),
                new AgentTaskEnumerateRequest { Status = settings.Status, EmployeeId = employeeId }).ConfigureAwait(false);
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

            EntityNames names = await ReadNamesAsync(page.Objects.SelectMany(t => new[] { t.CallerEmployeeId, t.CallerUserId, t.EmployeeId })).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "Task", "State", "From", "To", "ID");
            foreach (AgentTask task in page.Objects)
                table.AddRow(Markup.Escape(task.Title) + "\n[dim]" + OrganizationWords.Say(task.Kind) + ", " + OrganizationWords.Time(task.CreatedUtc) + "[/]", OrganizationWords.Say(task.State),
                    Markup.Escape(names.Of(task.CallerEmployeeId ?? task.CallerUserId) ?? "-"), Markup.Escape(names.Of(task.EmployeeId) ?? "-"), Markup.Escape(task.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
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
            EntityNames names = await ReadNamesAsync(new[] { task.CallerEmployeeId, task.CallerUserId, task.EmployeeId }).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(task.Title) + "[/]: " + OrganizationWords.Say(task.State) + " [dim]" + OrganizationWords.Say(task.Kind) + ", " + Markup.Escape(task.Id) + "[/]");
            AnsiConsole.MarkupLine("  From " + Markup.Escape(names.Of(task.CallerEmployeeId ?? task.CallerUserId) ?? "-") + " to " + Markup.Escape(names.Of(task.EmployeeId) ?? "-"));
            if (task.VoyageId != null) AnsiConsole.MarkupLine("  Voyage " + Markup.Escape(task.VoyageId) + (task.MissionId == null ? "" : ", mission " + Markup.Escape(task.MissionId)));
            if (task.ConversationId != null) AnsiConsole.MarkupLine("  Conversation " + Markup.Escape(task.ConversationId));
            if (task.ResultText != null) AnsiConsole.MarkupLine("  Result: " + Markup.Escape(UntrustedContent.Unwrap(task.ResultText) ?? ""));
            if (task.ErrorText != null) AnsiConsole.MarkupLine("  [red]Error:[/] " + Markup.Escape(task.ErrorText));
            foreach (AgentTaskEvent step in detail.Events)
                AnsiConsole.MarkupLine("  " + step.CreatedUtc.ToString("yyyy-MM-dd HH:mm:ss") + " " + OrganizationWords.Say(step.State) + " [dim]" + Markup.Escape(step.Text ?? "") + "[/]");
            return 0;
        }
    }
}
