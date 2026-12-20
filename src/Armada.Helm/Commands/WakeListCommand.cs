namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List wakes, or show one.
    /// </summary>
    [Description("List wakes, or show one")]
    public class WakeListCommand : BaseCommand<WakeListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, WakeListSettings settings, CancellationToken cancellationToken)
        {
            if (!String.IsNullOrWhiteSpace(settings.Id)) return await ShowAsync(settings).ConfigureAwait(false);
            WakeEnumerateRequest query = new WakeEnumerateRequest { Status = settings.Status, StandingOrderId = settings.Order, EmployeeId = settings.Employee };
            query.Outcome = BlackBoxCli.ParseEnum<WakeOutcomeEnum>("--outcome", settings.Outcome);
            EnumerationResult<Wake>? page = await PostAsync<EnumerationResult<Wake>>(AppendPagination("/api/v1/wakes/enumerate", settings), query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            bool filtered = settings.Status != null || settings.Order != null || settings.Employee != null || settings.Outcome != null;
            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, filtered ? "No wake matches." : "No wakes.", filtered ? "Leave out the filters to see all." : "A standing order wakes when it is due. Wake one now with: armada order wake <order>. Wake an employee once with: armada wake schedule <employee> <note> --after 2h")) return 0;

            Table table = new Table();
            table.AddColumn(ListNotes.NamedColumn("Due", page!.Objects.Select(w => w.Id)));
            foreach (string column in new[] { "For", "Source", "Outcome", "Summary" }) table.AddColumn(column);
            Dictionary<string, string> titles = await TitlesAsync().ConfigureAwait(false);
            foreach (Wake wake in page.Objects)
            {
                table.AddRow(ListNotes.Named(ListNotes.When(wake.DueUtc), wake.Id), Markup.Escape(ListNotes.Line(NameOf(titles, wake), 40)), wake.Source.ToString(),
                    wake.Outcome.HasValue ? OrderText.Outcome(wake.Outcome.Value) : wake.State.ToString(), Markup.Escape(ListNotes.Line(wake.Summary)));
            }

            AnsiConsole.Write(table);
            ListNotes.WriteRest(page, "--max-results");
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
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(wake.Id) + "[/] of " + Markup.Escape(wake.IsOnce ? wake.EmployeeId : TitleOf(await TitlesAsync().ConfigureAwait(false), wake.StandingOrderId)) + ": " + wake.Source + ", " + wake.State + (wake.Outcome.HasValue ? ", " + OrderText.Outcome(wake.Outcome.Value) : ""));
            AnsiConsole.MarkupLine("  Due " + ListNotes.When(wake.DueUtc) + (wake.StartedUtc.HasValue ? ", started " + ListNotes.When(wake.StartedUtc) : "")
                + (wake.EndedUtc.HasValue ? ", ended " + ListNotes.When(wake.EndedUtc) : "") + ", attempt " + wake.Attempt);
            if (wake.IntervalMinutes.HasValue) AnsiConsole.MarkupLine("  It had waited " + OrderText.Interval(wake.IntervalMinutes.Value));
            if (!String.IsNullOrWhiteSpace(wake.Note)) AnsiConsole.MarkupLine("  Told: " + Markup.Escape(wake.Note));
            if (wake.IsPrivate) AnsiConsole.MarkupLine("  [dim]Asked for in another person's conversation, so its note is left out.[/]");
            if (wake.State == WakeStateEnum.Waiting) AnsiConsole.MarkupLine("  [dim]Cancel it with: armada wake cancel " + Markup.Escape(wake.Id) + "[/]");
            if (wake.TurnId != null) AnsiConsole.MarkupLine("  Turn " + Markup.Escape(wake.TurnId));
            if (wake.VoyageId != null) AnsiConsole.MarkupLine("  Voyage " + Markup.Escape(wake.VoyageId));
            if (wake.Condition != null) AnsiConsole.MarkupLine("  Condition: " + Markup.Escape(wake.Condition));
            if (wake.Summary != null) AnsiConsole.MarkupLine("  " + Markup.Escape(wake.Summary));
            return 0;
        }

        // Order titles by ID; without them the IDs are shown.
        private async Task<Dictionary<string, string>> TitlesAsync()
        {
            try
            {
                List<StandingOrder>? orders = await EnumerateAllAsync<StandingOrder>("/api/v1/standing-orders/enumerate").ConfigureAwait(false);
                return (orders ?? new List<StandingOrder>()).GroupBy(o => o.Id).ToDictionary(g => g.Key, g => g.First().Definition.Title, StringComparer.Ordinal);
            }
            catch (ArmadaApiException)
            {
                return new Dictionary<string, string>();
            }
        }

        // A one-time wake belongs to no order, so its note says what it is for.
        private static string NameOf(Dictionary<string, string> titles, Wake wake)
        {
            return wake.IsOnce ? wake.Note ?? "(private)" : TitleOf(titles, wake.StandingOrderId);
        }

        private static string TitleOf(Dictionary<string, string> titles, string orderId)
        {
            return titles.TryGetValue(orderId, out string? title) && !String.IsNullOrWhiteSpace(title) ? title : orderId;
        }
    }
}
