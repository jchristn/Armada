namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Retry all failed missions in a voyage: the Admiral restarts each one as it was defined.
    /// </summary>
    [Description("Retry failed missions in a voyage")]
    public class VoyageRetryCommand : BaseCommand<VoyageRetrySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, VoyageRetrySettings settings, CancellationToken cancellationToken)
        {
            // Resolve voyage
            Voyage? voyage = null;
            if (settings.Id.StartsWith("vyg_"))
            {
                VoyageProgress? detail = await GetAsync<VoyageProgress>($"/api/v1/voyages/{settings.Id}").ConfigureAwait(false);
                if (detail?.Voyage != null)
                    voyage = detail.Voyage;
            }

            if (voyage == null)
            {
                EnumerationResult<Voyage>? allResult = await GetAllAsync<Voyage>("/api/v1/voyages").ConfigureAwait(false);
                List<Voyage>? all = allResult?.Objects;
                if (all != null)
                    voyage = EntityResolver.ResolveVoyage(all, settings.Id);
            }

            if (voyage == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Voyage not found:[/] {Markup.Escape(settings.Id)}");
                return 1;
            }

            // Find every failed or cancelled mission, reading bounded pages explicitly (before any retry is created).
            List<Mission> failed = new List<Mission>();
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Failed, MissionStatusEnum.Cancelled })
            {
                PagedQuery query = new PagedQuery { MaxResults = 100 };
                while (true)
                {
                    EnumerationResult<Mission>? page = await GetAsync<EnumerationResult<Mission>>($"/api/v1/missions?voyageId={voyage.Id}&status={status}&order=CreatedAscending&" + String.Join("&", PagingArguments.Parts(query))).ConfigureAwait(false);
                    if (page == null)
                    {
                        HelmConsole.Error.MarkupLine("[red]Failed to fetch missions.[/]");
                        return 1;
                    }

                    failed.AddRange(page.Objects);
                    if (!query.MoveNext(page)) break;
                }
            }

            if (failed.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No failed or cancelled missions to retry.[/]");
                return 0;
            }

            // Restarting one mission can bring back others that were cancelled because it failed; those need no restart of their own.
            int retried = 0;
            HashSet<string> started = new HashSet<string>(StringComparer.Ordinal);
            foreach (Mission m in failed)
            {
                if (started.Contains(m.Id)) continue;
                Mission? restarted = await PostAsync<Mission>($"/api/v1/missions/{Uri.EscapeDataString(m.Id)}/restart", new { }).ConfigureAwait(false);
                if (restarted == null) continue;
                started.Add(restarted.Id);
                started.UnionWith(restarted.RestoredMissionIds ?? new List<string>());
                AnsiConsole.MarkupLine($"  [green]Restarted:[/] {Markup.Escape(m.Title)} [dim]({Markup.Escape(restarted.Id)})[/]");
                retried++;
            }

            AnsiConsole.MarkupLine($"\n[green]{retried} mission(s) retried.[/] Run [green]armada watch[/] to monitor.");
            return 0;
        }
    }
}
