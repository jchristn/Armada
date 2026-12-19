namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show mission details. Accepts ID or title substring.
    /// </summary>
    [Description("Show mission details")]
    public class MissionShowCommand : BaseCommand<MissionShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MissionShowSettings settings, CancellationToken cancellationToken)
        {
            Mission? mission = null;

            // Try direct ID lookup first
            if (settings.Id.StartsWith("msn_"))
            {
                mission = await GetAsync<Mission>($"/api/v1/missions/{settings.Id}").ConfigureAwait(false);
            }

            // Fallback to name-based resolution
            if (mission == null)
            {
                EnumerationResult<Mission>? allResult = await GetAllAsync<Mission>("/api/v1/missions").ConfigureAwait(false);
                List<Mission>? all = allResult?.Objects;
                if (all != null)
                    mission = EntityResolver.ResolveMission(all, settings.Id);
                // Only a mission read by its id says what it waits for.
                if (mission != null) mission = await GetAsync<Mission>($"/api/v1/missions/{mission.Id}").ConfigureAwait(false) ?? mission;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(mission);
                return mission == null ? 1 : 0;
            }

            if (mission == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Mission not found:[/] {Markup.Escape(settings.Id)}");
                AnsiConsole.MarkupLine("List missions with [green]armada mission list[/].");
                return 1;
            }

            string statusColor = TableRenderer.MissionStatusColor(mission.Status.ToString());

            bool repository = mission.WorkspaceKind == WorkspaceKindEnum.Dock;
            List<Markup> rows = new List<Markup>();
            rows.Add(new Markup($"[dodgerblue1]Id:[/]          [dim]{Markup.Escape(mission.Id)}[/]"));
            rows.Add(new Markup($"[dodgerblue1]Title:[/]       [bold]{Markup.Escape(mission.Title)}[/]"));
            rows.Add(new Markup($"[dodgerblue1]Description:[/] {Markup.Escape(mission.Description ?? "-")}"));
            rows.Add(new Markup($"[dodgerblue1]Status:[/]      [{statusColor}]{mission.Status}[/]"));
            if (mission.AssignmentBlocker != null) rows.Add(new Markup($"[dodgerblue1]Waiting:[/]     {Markup.Escape(mission.AssignmentBlocker.Summary)}"));
            rows.Add(new Markup($"[dodgerblue1]Priority:[/]    {mission.Priority}"));
            rows.Add(new Markup($"[dodgerblue1]Voyage:[/]      {Markup.Escape(mission.VoyageId ?? "-")}"));
            rows.Add(repository ? new Markup($"[dodgerblue1]Vessel:[/]      {Markup.Escape(mission.VesselId ?? "-")}")
                : new Markup("[dodgerblue1]Works on:[/]    " + (mission.WorkspaceKind == WorkspaceKindEnum.Scratch ? "files, no repository" : "nothing, it only answers")));
            rows.Add(new Markup($"[dodgerblue1]Employee:[/]    {Markup.Escape((mission.EmployeeName ?? "-") + (mission.Duty.HasValue ? " (" + mission.Duty.Value + ")" : ""))}"));
            rows.Add(new Markup($"[dodgerblue1]Captain:[/]     {Markup.Escape(mission.CaptainId ?? "-")}"));
            if (repository) rows.Add(new Markup($"[dodgerblue1]Branch:[/]      {Markup.Escape(mission.BranchName ?? "-")}"));
            if (repository) rows.Add(new Markup($"[dodgerblue1]PR:[/]          {Markup.Escape(mission.PrUrl ?? "-")}"));
            if (repository) rows.Add(new Markup($"[dodgerblue1]Commit:[/]      {Markup.Escape(mission.CommitHash ?? "-")}"));
            rows.Add(new Markup($"[dodgerblue1]Recoveries:[/]  model timeouts {mission.ModelTimeoutRecoveries}, process exits {mission.ProcessExitRecoveries}, Admiral restarts {mission.AdmiralRestartRecoveries}, host losses {mission.HostLostRecoveries}, no-op {mission.NoOpRedispatchAttempts}"));
            rows.Add(new Markup($"[dodgerblue1]Created:[/]     {mission.CreatedUtc:yyyy-MM-dd HH:mm}"));
            rows.Add(new Markup($"[dodgerblue1]Started:[/]     {(mission.StartedUtc.HasValue ? mission.StartedUtc.Value.ToString("yyyy-MM-dd HH:mm") : "-")}"));
            rows.Add(new Markup($"[dodgerblue1]Completed:[/]   {(mission.CompletedUtc.HasValue ? mission.CompletedUtc.Value.ToString("yyyy-MM-dd HH:mm") : "-")}"));
            Panel panel = new Panel(new Rows(rows));
            panel.Header = new PanelHeader($"[{statusColor}]Mission Details[/]");
            panel.Border = BoxBorder.Rounded;
            panel.BorderStyle = new Style(Color.DodgerBlue1);

            AnsiConsole.Write(panel);

            // Show session log if available (the local log files, or the REST log endpoint for a remote Admiral)
            if (!IsLocalTarget())
            {
                RemoteLogResponse tail = await GetRemoteLogTailAsync("missions", mission.Id, 30).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(tail.Log))
                {
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[dodgerblue1]Session Log[/] [dim](last 30 lines)[/]");
                    AnsiConsole.MarkupLine("[dim]" + new string('-', 60) + "[/]");
                    AnsiConsole.WriteLine(tail.Log);
                    AnsiConsole.MarkupLine("[dim]" + new string('-', 60) + "[/]");
                    AnsiConsole.MarkupLine($"[dim]Full log: armada log {Markup.Escape(mission.Id)}[/]");
                }
            }
            else
            {
                // The mission's own log, else the current log of its captain.
                string? logFile = ArmadaLogPaths.ForDefaultDataDirectory().ResolveMissionLog(mission.Id, mission.CaptainId);

                if (logFile != null)
                {
                    List<string> lineList = new List<string>();
                    using (FileStream fs = new FileStream(logFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (StreamReader sr = new StreamReader(fs))
                    {
                        string? line;
                        while ((line = await sr.ReadLineAsync().ConfigureAwait(false)) != null)
                            lineList.Add(line);
                    }
                    string[] lines = lineList.ToArray();
                    if (lines.Length > 0)
                    {
                        AnsiConsole.WriteLine();
                        AnsiConsole.MarkupLine("[dodgerblue1]Session Log[/] [dim](last 30 lines)[/]");
                        AnsiConsole.MarkupLine("[dim]" + new string('-', 60) + "[/]");

                        int skip = Math.Max(0, lines.Length - 30);
                        for (int i = skip; i < lines.Length; i++)
                        {
                            AnsiConsole.WriteLine(lines[i]);
                        }

                        AnsiConsole.MarkupLine("[dim]" + new string('-', 60) + "[/]");
                        AnsiConsole.MarkupLine($"[dim]Full log: armada log {Markup.Escape(mission.Id)}[/]");
                    }
                }
            }

            // Suggest next action based on status
            if (mission.Status == MissionStatusEnum.Review || mission.Status == MissionStatusEnum.InProgress || mission.Status == MissionStatusEnum.Testing)
            {
                AnsiConsole.MarkupLine($"  Review changes with [green]armada diff {Markup.Escape(mission.Id)}[/].");
            }

            if (mission.Status == MissionStatusEnum.Failed)
            {
                AnsiConsole.MarkupLine($"  Retry with [green]armada mission retry {Markup.Escape(mission.Id)}[/].");
            }

            return 0;
        }
    }
}
