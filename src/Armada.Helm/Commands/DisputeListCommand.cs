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

            EntityNames names = await ReadNamesAsync(page.Objects.SelectMany(d => new[] { d.Author.EmployeeId, d.Addressee.EmployeeId, d.HolderEmployeeId })).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "What is disputed", "State", "Finding ID");
            foreach (Dispute item in page.Objects)
                table.AddRow(Markup.Escape(item.Subject) + "\n[dim]" + Markup.Escape((names.Of(item.Author.EmployeeId) ?? "-") + " against " + (names.Of(item.Addressee.EmployeeId) ?? "-")) + "[/]",
                    item.State == DisputeStateEnum.Open ? "Waits for " + Markup.Escape(names.Of(item.HolderEmployeeId) ?? "a person") : item.Decision == null ? OrganizationWords.Say(item.State) : OrganizationWords.Say(item.Decision), Markup.Escape(item.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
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
            EntityNames names = await ReadNamesAsync(new[] { item.Author.EmployeeId, item.Addressee.EmployeeId, item.DecidedByEmployeeId ?? item.DecidedByUserId }).ConfigureAwait(false);
            Side("Raised by", item.Author, names);
            Side("Rejected by", item.Addressee, names);
            if (item.Decision != null) AnsiConsole.MarkupLine("  Decision: " + OrganizationWords.Say(item.Decision) + (names.Of(item.DecidedByEmployeeId ?? item.DecidedByUserId) is string who ? ", by " + Markup.Escape(who) : "") + ". " + Markup.Escape(item.DecisionReason ?? ""));
            else if (item.State == DisputeStateEnum.Open) AnsiConsole.MarkupLine("  Decide it with: armada dispute decide " + Markup.Escape(item.Id) + " <uphold|overrule|amend-plan|amend-specification> --reason \"<why>\"");
            return 0;
        }

        private static void Side(string label, DisputePosition side, EntityNames names)
        {
            AnsiConsole.MarkupLine("  " + label + " " + Markup.Escape(names.Of(side.EmployeeId) ?? "") + ": " + Markup.Escape(side.Text));
            if (!String.IsNullOrWhiteSpace(side.Evidence)) AnsiConsole.MarkupLine("    [dim]Evidence: " + Markup.Escape(side.Evidence) + "[/]");
        }
    }
}
