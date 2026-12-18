namespace Armada.Helm.Commands
{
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

            Table table = new Table();
            foreach (string column in new[] { "ID", "Scope", "On", "Holds", "Placed by", "Placed (UTC)", "Released (UTC)", "Reason" }) table.AddColumn(column);
            foreach (Freeze freeze in page.Objects)
                table.AddRow(Markup.Escape(freeze.Id), freeze.Scope + (freeze.Cancel ? " (cancel)" : ""), Markup.Escape(freeze.ScopeId ?? freeze.TenantId ?? "-"),
                    freeze.HeldCount.HasValue ? freeze.HeldCount + " waiting, " + freeze.RunningCount + " running" : "-",
                    freeze.PlacedBy.ToString(), freeze.CreatedUtc.ToString("yyyy-MM-dd HH:mm"), freeze.ReleasedUtc?.ToString("yyyy-MM-dd HH:mm") ?? "-", Markup.Escape(freeze.Reason));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
