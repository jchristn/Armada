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
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// List peers.
    /// </summary>
    [Description("List the peers of the tenant")]
    public class PeerListCommand : BaseCommand<PeerListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, PeerListSettings settings, CancellationToken cancellationToken)
        {
            A2APeerEnumerateRequest request = new A2APeerEnumerateRequest();
            if (!String.IsNullOrWhiteSpace(settings.State))
            {
                if (!Enum.TryParse(settings.State, true, out A2APeerStateEnum state))
                {
                    HelmConsole.Error.MarkupLine("[red]State is Active, Suspended or Removed.[/]");
                    return 1;
                }

                request.State = state;
            }

            EnumerationResult<A2APeer>? page = await PostAsync<EnumerationResult<A2APeer>>(AppendPagination("/api/v1/a2a/peers/enumerate", settings), request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No peers.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "ID", "Name", "State", "Scope", "Rates (hour/at once/day)", "Last seen (UTC)" }) table.AddColumn(column);
            foreach (A2APeer peer in page.Objects)
            {
                string scope = String.Join(", ", peer.Employees) + (peer.Duties.Count == 0 ? "" : (peer.Employees.Count == 0 ? "" : "; ") + String.Join(", ", peer.Duties));
                table.AddRow(Markup.Escape(peer.Id), Markup.Escape(peer.Name), peer.State.ToString(), Markup.Escape(scope.Length == 0 ? "(nothing)" : scope),
                    peer.TasksPerHour + "/" + peer.TasksAtOnce + "/" + peer.TasksPerDay, peer.LastSeenUtc?.ToString("yyyy-MM-dd HH:mm") ?? "never");
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
