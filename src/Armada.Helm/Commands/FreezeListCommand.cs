namespace Armada.Helm.Commands
{
    using System.Linq;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Services;

    /// <summary>
    /// List freezes with the work they hold.
    /// </summary>
    [Description("List freezes")]
    public class FreezeListCommand : BaseCommand<FreezeListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FreezeListSettings settings, CancellationToken cancellationToken)
        {
            string path = AppendPagination("/api/v1/freezes/enumerate", settings);
            EnumerationResult<Freeze>? page = await PostAsync<EnumerationResult<Freeze>>(path, new FreezeEnumerateRequest { Status = settings.All ? null : FreezeStateEnum.Active.ToString() }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine(settings.All ? "[gold1]No freezes.[/]" : "[gold1]Nothing is frozen.[/]");
                return 0;
            }

            EntityNames names = await ReadNamesAsync(page.Objects.SelectMany(f => new[] { f.ScopeId, f.PlacedByEmployeeId, f.PlacedByUserId })).ConfigureAwait(false);
            Table table = OrganizationWords.TableWithId(null, "What is frozen, and why", "Placed by", "ID");
            foreach (Freeze freeze in page.Objects)
            {
                string what = FreezeText.Scope(null, freeze.Scope, names.Of(freeze.ScopeId)) + (freeze.SubjectTitle == null ? "" : " (" + freeze.SubjectTitle + ")") + "\n" + freeze.Reason;
                if (freeze.ReleasedUtc.HasValue) what += "\nReleased " + OrganizationWords.Time(freeze.ReleasedUtc.Value) + " UTC";
                else if (freeze.HeldCount.HasValue) what += "\n" + freeze.HeldCount + " waiting, " + freeze.RunningCount + (freeze.Cancel ? " stopping" : " finishing");
                string placer = freeze.PlacedBy == FreezePlacerEnum.Guard ? "Armada, at a limit" : names.Of(freeze.PlacedByEmployeeId ?? freeze.PlacedByUserId) ?? (freeze.PlacedBy == FreezePlacerEnum.Person ? "A person" : "A manager");
                table.AddRow(Markup.Escape(what), Markup.Escape(placer + "\n" + OrganizationWords.Time(freeze.CreatedUtc)), Markup.Escape(freeze.Id));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            List<Freeze> held = page.Objects.Where(f => !f.ReleasedUtc.HasValue).ToList();
            List<Freeze> mine = held.Where(f => f.MayRelease == true).ToList();
            if (mine.Count == 1) AnsiConsole.MarkupLine((held.Count > 1 ? "You may release one of them. " : "") + MemberHints.Release(mine[0]));
            else if (mine.Count > 1)
                AnsiConsole.MarkupLine("Release one with: [green]armada unfreeze <id> --reason \"why\"[/]" + (mine.Count == held.Count ? "" : "\nYou may release: " + Markup.Escape(String.Join(", ", mine.Select(f => f.Id)))));
            else if (held.Count > 0) AnsiConsole.MarkupLine(MemberHints.Release(held[0]));
            return 0;
        }
    }
}
