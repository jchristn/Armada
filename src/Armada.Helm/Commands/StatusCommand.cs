namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Net.Http;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show Armada dashboard status.
    /// Contextual: when run inside a git repo, focuses on that vessel.
    /// </summary>
    [Description("Show Armada status dashboard")]
    public class StatusCommand : BaseCommand<StatusSettings>
    {
        /// <summary>
        /// Active voyages listed with progress (the table title gives the total when there are more).
        /// </summary>
        public const int ActiveVoyagePageSize = 25;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, StatusSettings settings, CancellationToken cancellationToken)
        {
            ArmadaStatus? status = await GetAsync<ArmadaStatus>("/api/v1/status").ConfigureAwait(false);

            if (IsJsonMode(settings))
            {
                WriteJson(status);
                return status == null ? 1 : 0;
            }

            if (status == null)
            {
                HelmConsole.Error.MarkupLine("[red]Unable to retrieve status.[/] Is the Admiral running? Try [green]armada server start[/].");
                return 1;
            }

            // Contextual: detect current vessel from CWD
            string? contextVesselId = null;
            string? contextVesselName = null;
            if (!settings.All)
            {
                string cwd = Directory.GetCurrentDirectory();
                if (GitInference.IsGitRepository(cwd))
                {
                    string? remoteUrl = GitInference.GetRemoteUrl(cwd);
                    if (!string.IsNullOrEmpty(remoteUrl))
                    {
                        EnumerationResult<Vessel>? vesselResult = await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false);
                        List<Vessel>? vessels = vesselResult?.Objects;
                        if (vessels != null)
                        {
                            Vessel? match = EntityResolver.ResolveVesselByRemoteUrl(vessels, remoteUrl);
                            if (match != null)
                            {
                                contextVesselId = match.Id;
                                contextVesselName = match.Name;
                            }
                        }
                    }
                }
            }

            // Header
            Program.WriteBanner();

            if (contextVesselName != null)
            {
                AnsiConsole.MarkupLine($"[dim]Status for[/] [bold dodgerblue1]{Markup.Escape(contextVesselName)}[/]  [dim](use --all for global view)[/]");
            }
            else
            {
                AnsiConsole.MarkupLine("[dim]Multi-Agent Orchestration System[/]");
            }
            await WriteAdmiralAsync().ConfigureAwait(false);
            AnsiConsole.WriteLine();
            await WriteFreezesAsync().ConfigureAwait(false);

            // Captain summary
            Table captainTable = TableRenderer.CreateTable("Captains", null);
            captainTable.AddColumn("[bold]Total[/]");
            captainTable.AddColumn("[dodgerblue1]Idle[/]");
            captainTable.AddColumn("[green]Working[/]");
            captainTable.AddColumn("[red]Stalled[/]");
            captainTable.AddRow(
                $"[bold]{status.TotalCaptains}[/]",
                $"[dodgerblue1]{status.IdleCaptains}[/]",
                $"[green]{status.WorkingCaptains}[/]",
                $"[red]{status.StalledCaptains}[/]");
            AnsiConsole.Write(captainTable);
            AnsiConsole.WriteLine();

            // Mission breakdown (filtered by vessel if contextual)
            if (status.MissionsByStatus.Count > 0)
            {
                Table missionTable = TableRenderer.CreateTable("Missions", null);
                missionTable.AddColumn("Status");
                missionTable.AddColumn("Count");

                foreach (KeyValuePair<string, int> kvp in status.MissionsByStatus)
                {
                    string color = TableRenderer.MissionStatusColor(kvp.Key);

                    missionTable.AddRow(
                        $"[{color}]{kvp.Key}[/]",
                        $"[bold]{kvp.Value}[/]");
                }

                AnsiConsole.Write(missionTable);
                AnsiConsole.WriteLine();
            }

            // Active voyages with progress: one page (the status snapshot carries only the counts).
            EnumerationResult<VoyageProgress>? voyagePage = status.ActiveVoyages > 0
                ? await PostAsync<EnumerationResult<VoyageProgress>>("/api/v1/voyages/progress/enumerate", new EnumerationQuery { MaxResults = ActiveVoyagePageSize }).ConfigureAwait(false)
                : null;
            List<VoyageProgress> activeVoyages = voyagePage?.Objects ?? new List<VoyageProgress>();
            if (activeVoyages.Count > 0)
            {
                string shown = voyagePage!.TotalRecords > activeVoyages.Count ? activeVoyages.Count + " of " + voyagePage.TotalRecords : voyagePage.TotalRecords.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Table voyageTable = TableRenderer.CreateTable($"Active Voyages ({shown})", null);
                voyageTable.AddColumn("Voyage");
                voyageTable.AddColumn("Progress");
                voyageTable.AddColumn("Status");

                foreach (VoyageProgress vp in activeVoyages)
                {
                    string statusColor = vp.CompletedMissions == vp.TotalMissions ? "green" : "dodgerblue1";
                    string bar = $"[{statusColor}]{vp.CompletedMissions}/{vp.TotalMissions}[/]";

                    string statusInfo = "";
                    if (vp.FailedMissions > 0)
                        statusInfo += $"[red]{vp.FailedMissions} failed[/] ";
                    if (vp.InProgressMissions > 0)
                        statusInfo += $"[yellow]{vp.InProgressMissions} active[/]";
                    if (string.IsNullOrEmpty(statusInfo))
                        statusInfo = "[dim]-[/]";

                    string title = vp.Voyage != null ? Markup.Escape(vp.Voyage.Title) : "-";
                    voyageTable.AddRow(title, bar, statusInfo);
                }

                AnsiConsole.Write(voyageTable);
                if (voyagePage!.TotalRecords > activeVoyages.Count)
                    AnsiConsole.MarkupLine("[dim]More voyages:[/] [green]armada voyage list --max-results 1000[/]");
                AnsiConsole.WriteLine();
            }

            if (status.RecentEvents.Count > 0)
            {
                Table eventTable = TableRenderer.CreateTable("Recent Events", null);
                eventTable.AddColumn("Time");
                eventTable.AddColumn("Type");
                eventTable.AddColumn("What happened");

                foreach (ArmadaEvent recent in status.RecentEvents)
                {
                    string color = recent.EventType.Contains("fail", StringComparison.OrdinalIgnoreCase) ? "red" : "dim";
                    eventTable.AddRow(
                        $"[dim]{recent.CreatedUtc.ToString("HH:mm:ss")}[/]",
                        $"[{color}]{Markup.Escape(recent.EventType)}[/]",
                        Markup.Escape(recent.Message));
                }

                AnsiConsole.Write(eventTable);
            }

            if (status.RemoteTunnel != null)
            {
                AnsiConsole.WriteLine();
                Table tunnelTable = TableRenderer.CreateTable("Remote Tunnel", null);
                tunnelTable.AddColumn("State");
                tunnelTable.AddColumn("URL");
                tunnelTable.AddColumn("Latency");
                tunnelTable.AddColumn("Error");

                string stateColor = status.RemoteTunnel.State switch
                {
                    RemoteTunnelStateEnum.Connected => "green",
                    RemoteTunnelStateEnum.Connecting => "yellow",
                    RemoteTunnelStateEnum.Error => "red",
                    RemoteTunnelStateEnum.Disabled => "grey",
                    _ => "dodgerblue1"
                };

                string latency = status.RemoteTunnel.LatencyMs.HasValue
                    ? status.RemoteTunnel.LatencyMs.Value + " ms"
                    : "-";

                tunnelTable.AddRow(
                    $"[{stateColor}]{status.RemoteTunnel.State}[/]",
                    Markup.Escape(status.RemoteTunnel.TunnelUrl ?? "-"),
                    Markup.Escape(latency),
                    Markup.Escape(status.RemoteTunnel.LastError ?? "-"));

                AnsiConsole.Write(tunnelTable);
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[dim]Snapshot: {status.TimestampUtc:yyyy-MM-dd HH:mm:ss} UTC[/]");

            // Suggest next steps if nothing is happening
            if (status.TotalCaptains == 0 && status.MissionsByStatus.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]" + MemberHints.Start(await ReadMemberAsync().ConfigureAwait(false), "Get started: [green]armada go \"your task\"[/] to dispatch work.") + "[/]");
            }

            return 0;
        }

        // A freeze holds work until a person releases it; nothing else on this screen would say why work is not moving.
        private async Task WriteFreezesAsync()
        {
            EnumerationResult<Freeze>? page;
            try
            {
                page = await PostAsync<EnumerationResult<Freeze>>("/api/v1/freezes/enumerate", new FreezeEnumerateRequest { Status = FreezeStateEnum.Active.ToString(), MaxResults = 5 }).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is AdmiralTargetException || ex is HttpRequestException)
            {
                return;
            }

            if (page == null || page.Objects.Count == 0) return;
            foreach (Freeze freeze in page.Objects)
            {
                string reason = String.IsNullOrWhiteSpace(freeze.Reason) ? "" : ": " + freeze.Reason;
                AnsiConsole.MarkupLine("[red bold]Frozen[/] " + freeze.Scope + " " + Markup.Escape(freeze.ScopeId ?? freeze.TenantId ?? "") + " since "
                    + freeze.CreatedUtc.ToString("yyyy-MM-dd HH:mm") + " UTC" + Markup.Escape(reason.TrimEnd('.')) + ". " + MemberHints.Release(freeze));
            }

            if (page.TotalRecords > page.Objects.Count) AnsiConsole.MarkupLine("[dim]More freezes:[/] [green]armada freeze list[/]");
            AnsiConsole.WriteLine();
        }

        // Which Admiral answers: its release and the commit it was built from.
        private async Task WriteAdmiralAsync()
        {
            Armada.Server.Responses.ServerHealth? health = await GetAsync<Armada.Server.Responses.ServerHealth>("/api/v1/status/health").ConfigureAwait(false);
            if (health == null || String.IsNullOrEmpty(health.Version)) return;
            string commit = String.IsNullOrEmpty(health.CommitHash) ? "" : ", commit " + (health.CommitHash.Length > 12 ? health.CommitHash.Substring(0, 12) : health.CommitHash);
            AnsiConsole.MarkupLine("[dim]Admiral " + Markup.Escape(health.Version + commit) + "[/]");
        }
    }
}
