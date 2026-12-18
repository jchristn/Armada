namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List wakes, or show one.
    /// </summary>
    [Description("List the wakes of standing orders, or show one")]
    public class WakeListCommand : BaseCommand<WakeListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, WakeListSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            WakeEnumerateRequest query = new WakeEnumerateRequest { Status = settings.Status, StandingOrderId = settings.Order, EmployeeId = settings.Employee };
            if (!String.IsNullOrWhiteSpace(settings.Outcome)) query.Outcome = Enum.Parse<WakeOutcomeEnum>(settings.Outcome.Trim(), true);
            EnumerationResult<Wake>? page = await PostAsync<EnumerationResult<Wake>>(AppendPagination("/api/v1/wakes/enumerate", settings), query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No wakes.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "ID", "Order", "Source", "State", "Outcome", "Due (UTC)", "Summary" }) table.AddColumn(column);
            foreach (Wake wake in page.Objects)
            {
                table.AddRow(Markup.Escape(wake.Id), Markup.Escape(wake.StandingOrderId), wake.Source.ToString(), wake.State.ToString(), wake.Outcome?.ToString() ?? "",
                    wake.DueUtc.ToString("yyyy-MM-dd HH:mm"), Markup.Escape(Cut(wake.Summary)));
            }

            AnsiConsole.Write(table);
            return 0;
        }

        private async Task<int> ShowAsync(WakeListSettings settings)
        {
            Wake? wake = await GetAsync<Wake>("/api/v1/wakes/" + Uri.EscapeDataString(settings.Id!.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(wake);
                return 0;
            }

            if (wake == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(wake.Id) + "[/] of " + Markup.Escape(wake.StandingOrderId) + ": " + wake.Source + ", " + wake.State + (wake.Outcome.HasValue ? " " + wake.Outcome : ""));
            AnsiConsole.MarkupLine("  Due " + wake.DueUtc.ToString("yyyy-MM-dd HH:mm:ss") + (wake.StartedUtc.HasValue ? ", started " + wake.StartedUtc.Value.ToString("yyyy-MM-dd HH:mm:ss") : "")
                + (wake.EndedUtc.HasValue ? ", ended " + wake.EndedUtc.Value.ToString("yyyy-MM-dd HH:mm:ss") : "") + ", attempt " + wake.Attempt);
            if (wake.TurnId != null) AnsiConsole.MarkupLine("  Turn " + Markup.Escape(wake.TurnId));
            if (wake.VoyageId != null) AnsiConsole.MarkupLine("  Voyage " + Markup.Escape(wake.VoyageId));
            if (wake.Condition != null) AnsiConsole.MarkupLine("  Condition: " + Markup.Escape(wake.Condition));
            if (wake.Summary != null) AnsiConsole.MarkupLine("  " + Markup.Escape(wake.Summary));
            return 0;
        }

        private static string Cut(string? text)
        {
            if (String.IsNullOrEmpty(text)) return "";
            return text.Length <= 60 ? text : text.Substring(0, 57) + "...";
        }
    }
}
