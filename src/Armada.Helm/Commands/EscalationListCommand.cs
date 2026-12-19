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
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List escalations, or show one with its history.
    /// </summary>
    [Description("List the questions employees could not settle, or show one")]
    public class EscalationListCommand : BaseCommand<EscalationListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EscalationListSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            EnumerationResult<Escalation>? page = await PostAsync<EnumerationResult<Escalation>>(AppendPagination("/api/v1/escalations/enumerate", settings),
                new EscalationEnumerateRequest { Status = settings.Status }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No escalations.[/]");
                return 0;
            }

            EntityNames names = await ReadNamesAsync(page.Objects.SelectMany(e => new[] { e.EmployeeId, e.HolderEmployeeId })).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "Question", "State", "ID");
            foreach (Escalation item in page.Objects)
                table.AddRow(Markup.Escape(item.Question.Length > 100 ? item.Question.Substring(0, 97) + "..." : item.Question) + "\n[dim]Asked by " + Markup.Escape(names.Of(item.EmployeeId) ?? "-") + ", " + OrganizationWords.Time(item.CreatedUtc) + "[/]",
                    item.State == EscalationStateEnum.Open ? "Waits for " + Markup.Escape(names.Of(item.HolderEmployeeId) ?? "a person") : OrganizationWords.Say(item.State), Markup.Escape(item.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private async Task<int> ShowAsync(EscalationListSettings settings)
        {
            EscalationDetail? detail = await GetAsync<EscalationDetail>("/api/v1/escalations/" + Uri.EscapeDataString(settings.Id!.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(detail);
                return 0;
            }

            if (detail == null) return 1;
            Escalation item = detail.Escalation;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(item.Id) + "[/] " + item.State + ", " + item.Severity + ": " + Markup.Escape(item.Question));
            if (item.Context != null) AnsiConsole.MarkupLine("  " + Markup.Escape(item.Context));
            for (int i = 0; i < item.Options.Count; i++)
                AnsiConsole.MarkupLine("  " + (i + 1) + ". " + Markup.Escape(item.Options[i].Label) + (item.Recommendation == i + 1 ? " [green](recommended)[/]" : "") + (item.Options[i].Detail == null ? "" : " [dim]" + Markup.Escape(item.Options[i].Detail!) + "[/]"));
            if (item.Blocking && item.MissionId != null && item.State == EscalationStateEnum.Open) AnsiConsole.MarkupLine("  Mission " + Markup.Escape(item.MissionId) + " waits for the answer.");
            EntityNames names = await ReadNamesAsync(detail.Steps.SelectMany(s => new[] { s.ByEmployeeId ?? s.ByUserId, s.ToEmployeeId })).ConfigureAwait(false);
            foreach (EscalationStep step in detail.Steps)
                AnsiConsole.MarkupLine("  " + step.CreatedUtc.ToString("yyyy-MM-dd HH:mm:ss") + " " + OrganizationWords.Say(step.Step)
                    + (names.Of(step.ByEmployeeId ?? step.ByUserId) is string by ? ", by " + Markup.Escape(by) : "") + (names.Of(step.ToEmployeeId) is string to ? ", to " + Markup.Escape(to) : "") + " [dim]" + Markup.Escape(step.Text ?? "") + "[/]");
            if (item.State == EscalationStateEnum.Open) AnsiConsole.MarkupLine("  Answer it with: armada escalation answer " + Markup.Escape(item.Id) + (item.Options.Count > 0 ? " --option <NUMBER>" : " \"<answer>\""));
            return 0;
        }
    }
}
