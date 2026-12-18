namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// List disputes, or show one.
    /// </summary>
    [Description("List the findings two employees disagree about, or show one")]
    public class DisputeListCommand : BaseCommand<DisputeListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, DisputeListSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            EnumerationResult<Dispute>? page = await PostAsync<EnumerationResult<Dispute>>(AppendPagination("/api/v1/disputes/enumerate", settings),
                new DisputeEnumerateRequest { Status = settings.Status }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No disputes.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "Finding", "State", "Waits for", "Raised by", "Rejected by", "Subject", "Decision" }) table.AddColumn(column);
            foreach (Dispute item in page.Objects)
                table.AddRow(Markup.Escape(item.Id), item.State.ToString(), Markup.Escape(item.State != DisputeStateEnum.Open ? "" : item.HolderEmployeeId ?? "a person"), Markup.Escape(item.Author.EmployeeId ?? ""),
                    Markup.Escape(item.Addressee.EmployeeId ?? ""), Markup.Escape(item.Subject), item.Decision?.ToString() ?? "");
            AnsiConsole.Write(table);
            return 0;
        }

        private async Task<int> ShowAsync(DisputeListSettings settings)
        {
            Dispute? item = await GetAsync<Dispute>("/api/v1/disputes/" + Uri.EscapeDataString(settings.Id!.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(item);
                return 0;
            }

            if (item == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(item.Id) + "[/] " + item.State + (item.Blocking ? ", blocks the work" : "") + ": " + Markup.Escape(item.Subject));
            Side("Raised by", item.Author);
            Side("Rejected by", item.Addressee);
            if (item.Decision != null) AnsiConsole.MarkupLine("  Decision: " + item.Decision + ". " + Markup.Escape(item.DecisionReason ?? ""));
            else if (item.State == DisputeStateEnum.Open) AnsiConsole.MarkupLine("  Decide it with: armada dispute decide " + Markup.Escape(item.Id) + " <uphold|overrule|amend-plan|amend-specification> --reason \"<why>\"");
            return 0;
        }

        private static void Side(string label, DisputePosition side)
        {
            AnsiConsole.MarkupLine("  " + label + " " + Markup.Escape(side.EmployeeId ?? "") + ": " + Markup.Escape(side.Text));
            if (!String.IsNullOrWhiteSpace(side.Evidence)) AnsiConsole.MarkupLine("    [dim]Evidence: " + Markup.Escape(side.Evidence) + "[/]");
        }
    }
}
