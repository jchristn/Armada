namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List all captains.
    /// </summary>
    [Description("List all captains")]
    public class CaptainListCommand : BaseCommand<CaptainListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, CaptainListSettings settings, CancellationToken cancellationToken)
        {
            string path = "/api/v1/captains";
            if (!String.IsNullOrWhiteSpace(settings.Login))
            {
                RuntimeLoginLookup lookup = await FindRuntimeLoginAsync(settings.Login).ConfigureAwait(false);
                if (lookup.Login == null)
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(lookup.Error ?? "Runtime login not found.") + "[/]");
                    return 1;
                }

                path += "?loginId=" + Uri.EscapeDataString(lookup.Login.Id);
            }

            path = AppendPagination(path, settings);
            EnumerationResult<Captain>? result = await GetAsync<EnumerationResult<Captain>>(path).ConfigureAwait(false);

            if (result == null || result.Objects == null || result.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No captains found.[/]");
                AnsiConsole.MarkupLine(MemberHints.Add(await ReadMemberAsync().ConfigureAwait(false), "Captains are auto-created when you run [green]armada go \"your task\"[/], or add one manually with [green]armada captain add <name>[/]."));
                return 0;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            // Fetch missions to look up titles for the Mission column
            Dictionary<string, Mission> missionLookup = new Dictionary<string, Mission>();
            foreach (string missionId in result.Objects.SelectMany(c => c.ActiveMissionIds).Distinct(StringComparer.Ordinal))
            {
                try
                {
                    Mission? mission = await GetAsync<Mission>("/api/v1/missions/" + missionId).ConfigureAwait(false);
                    if (mission != null) missionLookup[mission.Id] = mission;
                }
                catch (System.Net.Http.HttpRequestException)
                {
                    // A mission that is gone meanwhile shows by its ID.
                }
            }

            TableRenderer.RenderPaginationHeader(result);
            Table table = TableRenderer.CreateTable("Captains", null);
            // Four columns so an 80-column terminal keeps names, accounts and states whole: the harness under the name,
            // the login's account, the state with "inactive" and the last heartbeat under it, and the mission. IDs are in
            // --json; commands take a captain's name.
            table.AddColumn(new TableColumn("[bold]Name / harness[/]").NoWrap());
            table.AddColumn(new TableColumn("[bold]Runs as[/]").NoWrap());
            table.AddColumn(new TableColumn("[bold]State[/]").NoWrap());
            table.AddColumn("[bold]Mission[/]");

            foreach (Captain captain in result.Objects)
            {
                string stateColor = TableRenderer.CaptainStateColor(captain.State);

                string heartbeat = captain.LastHeartbeatUtc.HasValue
                    ? "\n[dim]seen " + captain.LastHeartbeatUtc.Value.ToString("HH:mm:ss") + "[/]"
                    : "";

                string missionCell = captain.ActiveMissionIds.Count == 0 ? "-" : String.Join("\n", captain.ActiveMissionIds.Select(id =>
                    missionLookup.TryGetValue(id, out Mission? mission) && !String.IsNullOrEmpty(mission.Title)
                        ? Markup.Escape(mission.Title) : Markup.Escape(id)));

                table.AddRow(
                    $"[bold]{Markup.Escape(captain.Name)}[/]\n[dim]{Markup.Escape(RuntimeLoginRendering.RuntimeText(captain.Runtime))}[/]",
                    captain.Login != null ? LoginCell(captain.Login) : "[dim]host default login[/]",
                    $"[{stateColor}]{captain.State}[/]" + (captain.Active ? "" : "\n[dim]inactive[/]") + heartbeat,
                    missionCell);
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]Commands take a captain's name; --json shows the IDs.[/]");
            return 0;
        }

        private static string LoginCell(RuntimeLoginSummary login)
        {
            // The account is the identity (as on the dashboard); the login name follows only when it differs.
            string account = String.IsNullOrWhiteSpace(login.AccountEmail) ? login.Name : login.AccountEmail.Trim();
            string cell = Markup.Escape(account);
            if (!String.Equals(account, login.Name, StringComparison.OrdinalIgnoreCase)) cell += "\n[dim]" + Markup.Escape(login.Name) + "[/]";
            return cell;
        }
    }
}
