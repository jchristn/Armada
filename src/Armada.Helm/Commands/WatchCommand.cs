namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Live-updating status dashboard with action-required alerts.
    /// </summary>
    [Description("Live-updating status dashboard")]
    public class WatchCommand : BaseCommand<WatchSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, WatchSettings settings, CancellationToken cancellationToken)
        {
            int intervalMs = (settings.Interval ?? 5) * 1000;
            NotificationService notifications = new NotificationService();
            ArmadaSettings armadaSettings = GetSettings();

            // Track previous state for change detection
            HashSet<string> _SeenCompletedIds = new HashSet<string>();
            HashSet<string> _SeenFailedIds = new HashSet<string>();
            bool firstPoll = true;

            using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Console.CancelKeyPress += (s, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            // Ensure server is running before clearing screen,
            // so startup messages don't bleed into the live view.
            await EnsureServerAsync().ConfigureAwait(false);
            AnsiConsole.Clear();

            await AnsiConsole.Live(new Text("Loading..."))
                .AutoClear(true)
                .StartAsync(async ctx =>
                {
                    while (!cts.Token.IsCancellationRequested)
                    {
                        try
                        {
                            // Fetch all data in parallel
                            Task<ArmadaStatus?> statusTask = GetAsync<ArmadaStatus>("/api/v1/status");
                            Task<EnumerationResult<Captain>> captainsTask = GetAllAsync<Captain>("/api/v1/captains");
                            Task<List<Mission>> missionsTask = ReadWatchedMissionsAsync();
                            Task<EnumerationResult<Vessel>> vesselsTask = GetAllAsync<Vessel>("/api/v1/vessels");
                            Task<EnumerationResult<Voyage>> voyagesTask = GetAllAsync<Voyage>("/api/v1/voyages");
                            Task<EnumerationResult<ArmadaEvent>?> eventsTask = GetAsync<EnumerationResult<ArmadaEvent>>("/api/v1/events?maxResults=10");
                            Task<EnumerationResult<VoyageProgress>?> progressTask = PostAsync<EnumerationResult<VoyageProgress>>("/api/v1/voyages/progress/enumerate", new EnumerationQuery { MaxResults = 10 });

                            await Task.WhenAll(statusTask, captainsTask, missionsTask, vesselsTask, voyagesTask, eventsTask, progressTask).ConfigureAwait(false);

                            ArmadaStatus? status = statusTask.Result;
                            if (status == null)
                            {
                                ctx.UpdateTarget(new Markup("[red]Unable to connect to Admiral server.[/] Retrying..."));
                                await Task.Delay(intervalMs, cts.Token).ConfigureAwait(false);
                                continue;
                            }

                            List<Captain> captains = captainsTask.Result.Objects;
                            List<Mission> missions = missionsTask.Result;
                            List<Vessel> vessels = vesselsTask.Result.Objects;
                            List<Voyage> voyages = voyagesTask.Result.Objects;
                            List<ArmadaEvent> events = eventsTask.Result?.Objects ?? new List<ArmadaEvent>();
                            EnumerationResult<VoyageProgress>? progressPage = progressTask.Result;

                            // Build lookup dictionaries
                            Dictionary<string, Vessel> vesselLookup = new Dictionary<string, Vessel>();
                            foreach (Vessel v in vessels) vesselLookup[v.Id] = v;

                            Dictionary<string, Voyage> voyageLookup = new Dictionary<string, Voyage>();
                            foreach (Voyage v in voyages) voyageLookup[v.Id] = v;

                            Dictionary<string, Captain> captainLookup = new Dictionary<string, Captain>();
                            foreach (Captain c in captains) captainLookup[c.Id] = c;

                            Dictionary<string, Mission> missionLookup = new Dictionary<string, Mission>();
                            foreach (Mission m in missions) missionLookup[m.Id] = m;

                            Table dashboard = BuildDashboard(status, settings.Captain, captains, missions, events, vesselLookup, voyageLookup, captainLookup, missionLookup, progressPage);
                            ctx.UpdateTarget(dashboard);

                            // Detect new completions and failures for notifications
                            List<Mission> completedMissions = missions.FindAll(m => m.Status == MissionStatusEnum.Complete);
                            List<Mission> failedMissions = missions.FindAll(m => m.Status == MissionStatusEnum.Failed);

                            if (!firstPoll)
                            {
                                // Collect new missions before adding to seen sets
                                List<Mission> newlyCompleted = completedMissions.FindAll(m => !_SeenCompletedIds.Contains(m.Id));
                                List<Mission> newlyFailed = failedMissions.FindAll(m => !_SeenFailedIds.Contains(m.Id));

                                foreach (Mission m in newlyCompleted) _SeenCompletedIds.Add(m.Id);
                                foreach (Mission m in newlyFailed) _SeenFailedIds.Add(m.Id);

                                if (newlyCompleted.Count > 0 || newlyFailed.Count > 0)
                                {
                                    if (armadaSettings.TerminalBell)
                                    {
                                        NotificationService.Bell();
                                    }

                                    if (armadaSettings.Notifications)
                                    {
                                        // Build notification with mission titles
                                        List<string> notifLines = new List<string>();
                                        foreach (Mission cm in newlyCompleted)
                                            notifLines.Add("Completed: " + cm.Title);
                                        foreach (Mission fm in newlyFailed)
                                            notifLines.Add("Failed: " + fm.Title);

                                        string notifTitle = notifLines.Count == 1
                                            ? notifLines[0]
                                            : $"{newlyCompleted.Count + newlyFailed.Count} missions finished";
                                        string notifBody = notifLines.Count > 1
                                            ? string.Join("\n", notifLines.Take(5))
                                            : "";

                                        notifications.Send("Armada", notifTitle + (string.IsNullOrEmpty(notifBody) ? "" : "\n" + notifBody));
                                    }
                                }
                            }
                            else
                            {
                                // Seed seen sets on first poll
                                foreach (Mission m in completedMissions) _SeenCompletedIds.Add(m.Id);
                                foreach (Mission m in failedMissions) _SeenFailedIds.Add(m.Id);
                                firstPoll = false;
                            }
                        }
                        catch (HttpRequestException)
                        {
                            ctx.UpdateTarget(new Markup("[red]Connection lost. Retrying...[/]"));
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }

                        try
                        {
                            await Task.Delay(intervalMs, cts.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                    }
                }).ConfigureAwait(false);

            return 0;
        }

        // Every mission the screen can show or ring the bell for: all active ones, and those that changed in the last hour
        // (the table shows 30 minutes). One page of the newest missions left out an older one that was still running.
        private async Task<List<Mission>> ReadWatchedMissionsAsync()
        {
            Dictionary<string, Mission> byId = new Dictionary<string, Mission>(StringComparer.Ordinal);
            List<EnumerationQuery> queries = new List<EnumerationQuery> { new EnumerationQuery { UpdatedAfter = DateTime.UtcNow.AddHours(-1) } };
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Pending, MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Testing, MissionStatusEnum.Review })
                queries.Add(new EnumerationQuery { Status = status.ToString() });
            foreach (EnumerationQuery query in queries)
            {
                List<Mission> rows = await ArmadaPaging.ReadAllAsync(query, (page, ct) => PostAsync<EnumerationResult<Mission>>("/api/v1/missions/enumerate", page)).ConfigureAwait(false);
                foreach (Mission mission in rows) byId[mission.Id] = mission;
            }
            return byId.Values.ToList();
        }

        private Table BuildDashboard(
            ArmadaStatus status,
            string? captainFilter,
            List<Captain> captains,
            List<Mission> missions,
            List<ArmadaEvent> events,
            Dictionary<string, Vessel> vesselLookup,
            Dictionary<string, Voyage> voyageLookup,
            Dictionary<string, Captain> captainLookup,
            Dictionary<string, Mission> missionLookup,
            EnumerationResult<VoyageProgress>? progressPage)
        {
            Table outer = new Table();
            outer.Border(TableBorder.Heavy);
            outer.BorderColor(Color.DodgerBlue1);
            outer.Width(Math.Max(90, Console.WindowWidth - 2));
            outer.Title("[bold dodgerblue1]Armada Watch[/]  [dim]" + DateTime.UtcNow.ToString("HH:mm:ss") + " UTC  server: " + GetBaseUrl() + "  ctrl-c to end[/]");
            outer.AddColumn(new TableColumn("").NoWrap());

            // Summary row
            string summaryRow =
                $"[bold]Captains:[/] [dodgerblue1]{status.IdleCaptains} idle[/] [green]{status.WorkingCaptains} working[/] [red]{status.StalledCaptains} stalled[/]";
            if (status.MissionsByStatus.Count > 0)
            {
                List<string> missionParts = new List<string>();
                foreach (KeyValuePair<string, int> kvp in status.MissionsByStatus)
                {
                    string color = TableRenderer.MissionStatusColor(kvp.Key);
                    missionParts.Add($"[{color}]{kvp.Value} {kvp.Key}[/]");
                }
                summaryRow += $"    [bold]Missions:[/] " + String.Join(" ", missionParts);
            }
            outer.AddRow(new Markup(summaryRow));

            // Missions table: show active + recently completed/failed (last 30 min)
            DateTime now = DateTime.UtcNow;
            List<Mission> displayMissions = new List<Mission>();

            // Active missions first
            List<Mission> activeMissions = missions.FindAll(m =>
                m.Status == MissionStatusEnum.Pending ||
                m.Status == MissionStatusEnum.Assigned ||
                m.Status == MissionStatusEnum.InProgress ||
                m.Status == MissionStatusEnum.Testing ||
                m.Status == MissionStatusEnum.Review);

            // Apply captain filter
            if (!string.IsNullOrEmpty(captainFilter))
            {
                activeMissions = activeMissions.FindAll(m =>
                    !string.IsNullOrEmpty(m.CaptainId) &&
                    (m.CaptainId.Contains(captainFilter, StringComparison.OrdinalIgnoreCase) ||
                     (captainLookup.TryGetValue(m.CaptainId, out Captain? fc) && fc.Name.Contains(captainFilter, StringComparison.OrdinalIgnoreCase))));
            }

            displayMissions.AddRange(activeMissions.OrderBy(m => m.CreatedUtc));

            // Recently finished (last 30 min)
            List<Mission> recentFinished = missions.FindAll(m =>
                (m.Status == MissionStatusEnum.Complete || m.Status == MissionStatusEnum.Failed) &&
                m.CompletedUtc.HasValue && (now - m.CompletedUtc.Value).TotalMinutes <= 30);
            displayMissions.AddRange(recentFinished.OrderByDescending(m => m.CompletedUtc));

            if (displayMissions.Count > 0)
            {
                outer.AddRow(new Markup(""));

                Table missionTable = new Table();
                missionTable.Border(TableBorder.Rounded);
                missionTable.AddColumn(new TableColumn("[bold]Status[/]").Width(12));
                missionTable.AddColumn(new TableColumn("[bold]Mission[/]"));
                missionTable.AddColumn(new TableColumn("[bold]Captain[/]").Width(14));
                missionTable.AddColumn(new TableColumn("[bold]Vessel[/]").Width(16));
                missionTable.AddColumn(new TableColumn("[bold]Elapsed[/]").Width(8));

                foreach (Mission mission in displayMissions)
                {
                    string statusStr = mission.Status.ToString();
                    string statusColor = TableRenderer.MissionStatusColor(statusStr);
                    string statusMarkup = $"[{statusColor}]{statusStr}[/]";

                    string title = Markup.Escape(Truncate(mission.Title, 60));

                    string captainName = "";
                    if (!string.IsNullOrEmpty(mission.CaptainId) && captainLookup.TryGetValue(mission.CaptainId, out Captain? cap))
                        captainName = Markup.Escape(cap.Name);

                    string vesselName = "";
                    if (!string.IsNullOrEmpty(mission.VesselId) && vesselLookup.TryGetValue(mission.VesselId, out Vessel? ves))
                        vesselName = Markup.Escape(ves.Name);

                    string elapsed = "";
                    if (mission.StartedUtc.HasValue)
                    {
                        DateTime endTime = mission.CompletedUtc ?? now;
                        elapsed = FormatAge(endTime - mission.StartedUtc.Value);
                    }

                    missionTable.AddRow(statusMarkup, title, captainName, vesselName, elapsed);
                }

                outer.AddRow(missionTable);
            }

            // Voyage progress (if any active)
            List<VoyageProgress> activeVoyages = (progressPage?.Objects ?? new List<VoyageProgress>()).FindAll(vp => vp.Voyage != null &&
                (vp.Voyage.Status == VoyageStatusEnum.InProgress || vp.Voyage.Status == VoyageStatusEnum.Open));
            if (activeVoyages.Count > 0)
            {
                outer.AddRow(new Markup(""));
                if (progressPage != null && progressPage.TotalRecords > activeVoyages.Count)
                    outer.AddRow(new Markup($"  [dim]Active voyages: {activeVoyages.Count} of {progressPage.TotalRecords}[/]"));
                foreach (VoyageProgress vp in activeVoyages)
                {
                    string title = Markup.Escape(Truncate(vp.Voyage!.Title, 50));
                    int pct = vp.TotalMissions > 0 ? (int)(100.0 * vp.CompletedMissions / vp.TotalMissions) : 0;
                    string bar = new string('█', pct / 5) + new string('░', 20 - pct / 5);
                    string progressColor = vp.FailedMissions > 0 ? "red" : "green";
                    string failedNote = vp.FailedMissions > 0 ? $" [red]{vp.FailedMissions} failed[/]" : "";

                    outer.AddRow(new Markup($"  [bold]{title}[/]  [{progressColor}]{bar}[/] {vp.CompletedMissions}/{vp.TotalMissions}{failedNote}"));
                }
            }

            // Event log
            BuildEventLog(outer, events);

            // ACTION REQUIRED section (stalled captains only: completed/failed now in table)
            BuildActionRequired(outer, captains, missions, vesselLookup, voyageLookup, captainLookup, missionLookup);

            return outer;
        }

        private void BuildEventLog(Table outer, List<ArmadaEvent> events)
        {
            if (events.Count == 0) return;

            outer.AddRow(new Markup(""));
            outer.AddRow(new Markup("[bold]Event Log[/]"));

            // Events come back newest-first from API; display in that order
            foreach (ArmadaEvent evt in events)
            {
                string time = evt.CreatedUtc.ToString("HH:mm:ss");
                string color = EventTypeColor(evt.EventType);
                string message = Markup.Escape(Truncate(evt.Message, 100));

                // Build ID context from event metadata
                List<string> ids = new List<string>();
                if (!string.IsNullOrEmpty(evt.MissionId)) ids.Add(evt.MissionId);
                if (!string.IsNullOrEmpty(evt.CaptainId)) ids.Add(evt.CaptainId);
                if (!string.IsNullOrEmpty(evt.VesselId)) ids.Add(evt.VesselId);
                if (!string.IsNullOrEmpty(evt.VoyageId)) ids.Add(evt.VoyageId);
                string idSuffix = ids.Count > 0 ? "  [dim]" + Markup.Escape(string.Join(" ", ids)) + "[/]" : "";

                outer.AddRow(new Markup($"  [dim]{time}[/]  [{color}]{message}[/]{idSuffix}"));
            }
        }

        /// <summary>
        /// Display color for an event type such as <c>mission.completed</c> or <c>mission.landing_failed</c>, chosen by
        /// exact words of the action segment (after the last '.', split on '_'), never by substring.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <returns>Spectre color name.</returns>
        public static string EventTypeColor(string? eventType)
        {
            if (String.IsNullOrEmpty(eventType)) return "dim";
            int dot = eventType!.LastIndexOf('.');
            string action = dot >= 0 ? eventType.Substring(dot + 1) : eventType;
            HashSet<string> words = new HashSet<string>(action.Split(new char[] { '_', '-' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
            if (words.Contains("completed")) return "green";
            if (words.Contains("failed") || words.Contains("error")) return "red";
            if (words.Contains("stalled")) return "yellow";
            if (words.Contains("created") || words.Contains("assigned")) return "dodgerblue1";
            if (words.Contains("started") || words.Contains("progress")) return "cyan1";
            return "dim";
        }

        private void BuildActionRequired(
            Table outer,
            List<Captain> captains,
            List<Mission> missions,
            Dictionary<string, Vessel> vesselLookup,
            Dictionary<string, Voyage> voyageLookup,
            Dictionary<string, Captain> captainLookup,
            Dictionary<string, Mission> missionLookup)
        {
            List<string> actionItems = new List<string>();
            DateTime now = DateTime.UtcNow;

            // Stalled captains
            foreach (Captain captain in captains)
            {
                if (captain.State != CaptainStateEnum.Stalled) continue;

                string chain = captain.ActiveMissionIds.Count == 0 ? BuildChain(captain, null, missionLookup, vesselLookup) : String.Join("; ", captain.ActiveMissionIds.Select(id => BuildChain(captain, id, missionLookup, vesselLookup)));
                string heartbeatAge = captain.LastHeartbeatUtc.HasValue
                    ? FormatAge(now - captain.LastHeartbeatUtc.Value)
                    : "never";

                actionItems.Add($"  [red]STALLED[/]  {chain}  [dim](no heartbeat for {heartbeatAge})[/]");
                actionItems.Add($"           [dim]> armada captain stop {Markup.Escape(captain.Name)}[/]");
            }

            // Missions in Review status
            foreach (Mission mission in missions)
            {
                if (mission.Status != MissionStatusEnum.Review) continue;
                actionItems.Add($"  [dodgerblue1]REVIEW[/]   [bold]{Markup.Escape(mission.Title)}[/]");
                actionItems.Add($"           [dim]> armada diff {Markup.Escape(mission.Id)}[/]");
            }

            if (actionItems.Count > 0)
            {
                outer.AddRow(new Markup(""));
                outer.AddRow(new Markup("[bold yellow]ACTION REQUIRED[/]"));
                foreach (string item in actionItems)
                {
                    outer.AddRow(new Markup(item));
                }
            }
        }

        /// <summary>
        /// Build the chain string for a captain: "captain-name >vessel-name >mission title"
        /// </summary>
        private string BuildChain(Captain captain, string? missionId, Dictionary<string, Mission> missionLookup, Dictionary<string, Vessel> vesselLookup)
        {
            string captainName = $"[bold]{Markup.Escape(captain.Name)}[/]";

            string vesselName = "";
            string missionTitle = "";

            if (!string.IsNullOrEmpty(missionId) && missionLookup.TryGetValue(missionId, out Mission? mission))
            {
                missionTitle = Markup.Escape(Truncate(mission.Title, 50));

                if (!string.IsNullOrEmpty(mission.VesselId) && vesselLookup.TryGetValue(mission.VesselId, out Vessel? vessel))
                {
                    vesselName = Markup.Escape(vessel.Name);
                }
            }

            if (!string.IsNullOrEmpty(vesselName) && !string.IsNullOrEmpty(missionTitle))
            {
                return $"{captainName} >{vesselName} >\"{missionTitle}\"";
            }
            else if (!string.IsNullOrEmpty(missionTitle))
            {
                return $"{captainName} >\"{missionTitle}\"";
            }

            return captainName;
        }

        /// <summary>
        /// Build the chain string for a mission: "captain-name >vessel-name >mission title"
        /// </summary>
        private string BuildMissionChain(Mission mission, Dictionary<string, Captain> captainLookup, Dictionary<string, Vessel> vesselLookup)
        {
            string captainName = "";
            if (!string.IsNullOrEmpty(mission.CaptainId) && captainLookup.TryGetValue(mission.CaptainId, out Captain? captain))
            {
                captainName = captain.Name;
            }

            string vesselName = "";
            if (!string.IsNullOrEmpty(mission.VesselId) && vesselLookup.TryGetValue(mission.VesselId, out Vessel? vessel))
            {
                vesselName = vessel.Name;
            }

            string missionTitle = Markup.Escape(Truncate(mission.Title, 50));

            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(captainName)) parts.Add($"[bold]{Markup.Escape(captainName)}[/]");
            if (!string.IsNullOrEmpty(vesselName)) parts.Add(Markup.Escape(vesselName));
            parts.Add($"\"{missionTitle}\"");

            return string.Join(" >", parts);
        }

        /// <summary>
        /// Build voyage context string for a mission (e.g. "API Hardening · ").
        /// Returns empty string if mission has no voyage.
        /// </summary>
        private string BuildVoyageInfo(Mission mission, Dictionary<string, Voyage> voyageLookup)
        {
            if (!string.IsNullOrEmpty(mission.VoyageId) && voyageLookup.TryGetValue(mission.VoyageId, out Voyage? voyage))
            {
                return $"{Markup.Escape(voyage.Title)} · ";
            }
            return "";
        }

        /// <summary>
        /// Format a TimeSpan as a human-readable age string.
        /// </summary>
        private string FormatAge(TimeSpan age)
        {
            if (age.TotalSeconds < 60) return $"{(int)age.TotalSeconds}s";
            if (age.TotalMinutes < 60) return $"{(int)age.TotalMinutes}m";
            if (age.TotalHours < 24) return $"{(int)age.TotalHours}h";
            return $"{(int)age.TotalDays}d";
        }

        /// <summary>
        /// Truncate a string to maxLength, appending "..." if truncated.
        /// </summary>
        private string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.Length <= maxLength) return value;
            return value.Substring(0, maxLength - 3) + "...";
        }
    }
}
