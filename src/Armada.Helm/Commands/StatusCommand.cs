namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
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

        /// <summary>
        /// Missions that <c>--work</c> lists when <c>--max-results</c> is not given.
        /// </summary>
        public const int OpenWorkPageSize = 100;

        // Characters of a reason in the table. JSON carries all of it.
        private const int _ReasonLength = 300;

        // Missions read at the same time for the rows of one page.
        private const int _OpenWorkReads = 8;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, StatusSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Work) return await ShowWorkAsync(settings).ConfigureAwait(false);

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
            Vessel? contextVessel = settings.All ? null : await FindContextVesselAsync().ConfigureAwait(false);
            string? contextVesselName = contextVessel?.Name;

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

        // The vessel of the repository in the current folder, or null outside one and for one that is not registered.
        private async Task<Vessel?> FindContextVesselAsync()
        {
            string cwd = Directory.GetCurrentDirectory();
            if (!GitInference.IsGitRepository(cwd)) return null;
            string? remoteUrl = GitInference.GetRemoteUrl(cwd);
            if (String.IsNullOrEmpty(remoteUrl)) return null;
            EnumerationResult<Vessel> vessels = await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false);
            return EntityResolver.ResolveVesselByRemoteUrl(vessels.Objects, remoteUrl);
        }

        private async Task<int> ShowWorkAsync(StatusSettings settings)
        {
            Vessel? vessel = settings.All ? null : await FindContextVesselAsync().ConfigureAwait(false);
            EnumerationResult<StatusWorkRow> page = await ReadWorkAsync(vessel?.Id, settings.Skip ?? 0, settings.MaxResults ?? OpenWorkPageSize).ConfigureAwait(false);

            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            string scope = vessel == null ? "" : " for " + vessel.Name;
            string hint = vessel == null ? "" : " [dim](use --all for everything)[/]";
            if (page.TotalRecords == 0)
            {
                AnsiConsole.MarkupLine("[green]No work is open" + Markup.Escape(scope) + ".[/]" + hint);
                return 0;
            }

            if (page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]Nothing more to list" + Markup.Escape(scope) + ":[/] " + page.TotalRecords + " open, " + page.Skip + " skipped." + hint);
                return 0;
            }

            WriteWork(page, "Open work" + scope, hint);
            return 0;
        }

        private static void WriteWork(EnumerationResult<StatusWorkRow> page, string title, string hint)
        {
            if (hint.Length > 0) AnsiConsole.MarkupLine(hint.Trim());
            Table table = TableRenderer.CreateTable(title, null);
            foreach (string column in new[] { "Work", "State", "Where", "Since", "Reason", "Next" }) table.AddColumn(column);
            foreach (StatusWorkRow item in page.Objects)
            {
                string where = Markup.Escape(item.VesselName ?? item.VesselId ?? "no vessel");
                if (item.HarborId != null) where += "\n[dim]Harbor " + Markup.Escape(item.HarborName ?? item.HarborId) + "[/]";
                if (item.DockId != null) where += "\n[dim]" + Markup.Escape(item.DockId) + "[/]";
                table.AddRow(
                    "[bold]" + Markup.Escape(item.Title) + "[/]\n[dim]" + Markup.Escape(item.MissionId) + "[/]",
                    "[" + TableRenderer.MissionStatusColor(item.State.ToString()) + "]" + item.State + "[/]",
                    where,
                    item.SinceUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC",
                    item.Reason == null ? "[dim]No reason recorded[/]" : Markup.Escape(item.Reason.Length > _ReasonLength ? item.Reason.Substring(0, _ReasonLength) + "..." : item.Reason),
                    Markup.Escape(item.Next));
            }

            AnsiConsole.Write(table);

            // Written past the console, which would wrap an ID and break the command.
            List<string> commands = page.Objects.Where(i => i.NextCommand != null).Select(i => i.NextCommand!).Distinct(StringComparer.Ordinal).ToList();
            if (commands.Count > 0) AnsiConsole.MarkupLine("[dim]Commands for the next steps:[/]");
            foreach (string command in commands) AnsiConsole.Profile.Out.Writer.WriteLine("  " + command);
            TableRenderer.RenderPaginationHeader(page);
        }

        // The list routes filter by one status, so the newest of each open status are read and merged, newest first.
        private async Task<EnumerationResult<StatusWorkRow>> ReadWorkAsync(string? vesselId, int skip, int maxResults)
        {
            long total = 0;
            Dictionary<string, MissionSummary> open = new Dictionary<string, MissionSummary>(StringComparer.Ordinal);
            foreach (MissionStatusEnum status in StatusWorkRules.Statuses)
            {
                long wanted = (long)skip + maxResults;
                EnumerationQuery query = new EnumerationQuery { Status = status.ToString(), VesselId = vesselId, MaxResults = (int)Math.Min(wanted, CollectionLimits.MaxPageSize) };
                long read = 0;
                while (true)
                {
                    EnumerationResult<MissionSummary> part = await PostAsync<EnumerationResult<MissionSummary>>("/api/v1/missions/summaries/enumerate", query).ConfigureAwait(false)
                        ?? throw new HttpRequestException("The Admiral returned no list of " + status + " missions.");
                    if (read == 0) total += part.TotalRecords;
                    read += part.Objects.Count;
                    foreach (MissionSummary summary in part.Objects)
                    {
                        // It changed its status between two reads and was counted under both.
                        if (!open.TryAdd(summary.Id, summary)) total--;
                    }

                    if (read >= wanted || !query.MoveNext(part)) break;
                }
            }

            List<string> ids = open.Values.OrderByDescending(m => m.CreatedUtc).ThenByDescending(m => m.Id, StringComparer.Ordinal).Skip(skip).Take(maxResults).Select(m => m.Id).ToList();
            List<StatusWorkRow> items = new List<StatusWorkRow>();
            foreach (string[] group in ids.Chunk(_OpenWorkReads))
            {
                Mission?[] missions = await Task.WhenAll(group.Select(ReadOpenMissionAsync)).ConfigureAwait(false);
                items.AddRange(missions.Where(m => m != null).Select(m => StatusWorkRules.Describe(m!)));
                total -= missions.Count(m => m == null);
            }

            await SetNamesAsync(items).ConfigureAwait(false);
            return new EnumerationResult<StatusWorkRow> { Objects = items, TotalRecords = total, Skip = skip, MaxResults = maxResults };
        }

        // Only the read of one mission explains why it waits. Null when it ended or was deleted since it was listed.
        private async Task<Mission?> ReadOpenMissionAsync(string id)
        {
            try
            {
                Mission? mission = await GetAsync<Mission>("/api/v1/missions/" + Uri.EscapeDataString(id)).ConfigureAwait(false);
                return mission == null || MissionStateMachine.IsTerminal(mission.Status) ? null : mission;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        // A name that cannot be read leaves the ID in its place.
        private async Task SetNamesAsync(List<StatusWorkRow> items)
        {
            EntityNames vessels = await ReadNamesAsync(items.Select(i => i.VesselId)).ConfigureAwait(false);
            Dictionary<string, string> harbors = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in items.Where(i => !String.IsNullOrEmpty(i.HarborId)).Select(i => i.HarborId!).Distinct(StringComparer.Ordinal))
            {
                try
                {
                    Harbor? harbor = await GetAsync<Harbor>("/api/v1/harbors/" + Uri.EscapeDataString(id)).ConfigureAwait(false);
                    if (harbor != null) harbors[id] = harbor.Name;
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is AdmiralTargetException)
                {
                    // The row shows the ID.
                }
            }

            foreach (StatusWorkRow item in items)
            {
                if (item.VesselId != null && vessels.ById.TryGetValue(item.VesselId, out string? vessel)) item.VesselName = vessel;
                if (item.HarborId != null && harbors.TryGetValue(item.HarborId, out string? harbor)) item.HarborName = harbor;
            }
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
