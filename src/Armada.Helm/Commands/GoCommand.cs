namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Quick dispatch: create a voyage with one or more missions.
    /// Zero-setup: auto-initializes config, detects runtime, infers repo from CWD,
    /// creates default fleet, auto-provisions captain, and dispatches.
    /// </summary>
    [Description("Quick dispatch -- natural language task assignment")]
    public class GoCommand : BaseCommand<GoSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, GoSettings settings, CancellationToken cancellationToken)
        {
            LandingModeEnum? landingMode = null;
            if (!String.IsNullOrWhiteSpace(settings.LandingMode))
            {
                if (!Enum.TryParse<LandingModeEnum>(settings.LandingMode.Trim(), true, out LandingModeEnum parsedMode)
                    || !Enum.IsDefined(typeof(LandingModeEnum), parsedMode))
                {
                    HelmConsole.Error.MarkupLine("[red]Invalid --landing-mode:[/] " + Markup.Escape(settings.LandingMode)
                        + ". Use one of: " + String.Join(", ", Enum.GetNames(typeof(LandingModeEnum))) + ".");
                    return 1;
                }

                landingMode = parsedMode;
            }

            // Who runs the work: no target option keeps default routing.
            CaptainTargetBuildResult target = await BuildCaptainTargetAsync(settings).ConfigureAwait(false);
            if (target.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(target.Error) + "[/]");
                return 1;
            }

            WorkspaceKindEnum workspace = WorkspaceKindEnum.Dock;
            if (!String.IsNullOrWhiteSpace(settings.Workspace) && !EnumNames.TryParse(settings.Workspace.Trim(), true, out workspace))
            {
                HelmConsole.Error.MarkupLine("[red]Invalid --workspace:[/] " + Markup.Escape(settings.Workspace) + ". Use dock, scratch or none.");
                return 1;
            }

            if (workspace != WorkspaceKindEnum.Dock) return await DispatchWithoutVesselAsync(settings, workspace, target).ConfigureAwait(false);

            // Step 1: Resolve vessel
            string? vesselId = await ResolveVesselIdAsync(settings).ConfigureAwait(false);
            if (vesselId == null) return 1;

            // Step 2: Ensure at least one captain exists
            List<Captain> captains = await EnsureCaptainsAsync().ConfigureAwait(false);
            if (captains.Count == 0)
            {
                if (IsLocalTarget()) HelmConsole.Error.MarkupLine("[red]No captains available and auto-creation failed.[/]");
                return 1;
            }

            // Step 3: One mission per explicit --task, or the prompt as a single mission
            List<string> tasks = GoTaskList.Build(settings.Prompt, settings.Tasks);
            if (tasks.Count == 0)
            {
                HelmConsole.Error.MarkupLine("[red]Provide a prompt, or one or more --task values.[/]");
                return 1;
            }

            // Step 4: Auto-scale captains for multi-task voyages
            if (tasks.Count > 1)
            {
                await AutoScaleCaptainsAsync(captains.Count, tasks.Count).ConfigureAwait(false);
            }

            // Step 5: Build and dispatch voyage
            List<object> missions = new List<object>();
            foreach (string task in tasks)
            {
                missions.Add(new
                {
                    Title = task,
                    Description = task,
                    VesselId = vesselId
                });
            }

            object body = new
            {
                Title = String.IsNullOrWhiteSpace(settings.Prompt) ? tasks[0] : settings.Prompt.Trim(),
                VesselId = vesselId,
                Missions = missions,
                LandingMode = landingMode,
                CaptainTarget = target.Target,
                ApprovalOptions = RunApprovalArguments.Build(settings.ApproveAll, settings.ApprovalTimeoutSeconds, settings.ApprovalDefault)
            };

            Voyage? voyage = await PostAsync<Voyage>("/api/v1/voyages", body).ConfigureAwait(false);

            if (voyage == null) return 1;

            AnsiConsole.MarkupLine($"[green]Dispatched![/]");
            AnsiConsole.MarkupLine($"  Voyage:   [bold]{Markup.Escape(voyage.Id)}[/]");
            AnsiConsole.MarkupLine($"  Missions: [bold]{missions.Count}[/]");
            if (target.Target != null)
                AnsiConsole.MarkupLine($"  Target:   {Markup.Escape(CaptainTargetText.Describe(target.Target, target.DisplayName))}");
            voyage.RoutingAdvice?.ForEach(BlackBoxInsightRendering.Routing);
            if (tasks.Count > 1)
            {
                for (int i = 0; i < tasks.Count; i++)
                {
                    AnsiConsole.MarkupLine($"    [dim]{i + 1}.[/] {Markup.Escape(tasks[i])}");
                }
            }

            await WriteFreezeNoticeAsync().ConfigureAwait(false);
            if (!string.IsNullOrEmpty(settings.LogFile))
            {
                AnsiConsole.MarkupLine($"  Waiting for completion (logging to [bold]{Markup.Escape(settings.LogFile)}[/])...");
                return await WaitAndLogAsync(voyage.Id, settings.LogFile, cancellationToken).ConfigureAwait(false);
            }

            AnsiConsole.MarkupLine($"  Run [green]armada watch[/] to monitor progress.");
            return 0;
        }

        #region Private-Methods

        // Work without a repository has no vessel to group it under, so each task is a mission of its own.
        private async Task<int> DispatchWithoutVesselAsync(GoSettings settings, WorkspaceKindEnum workspace, CaptainTargetBuildResult target)
        {
            if (!String.IsNullOrWhiteSpace(settings.Vessel) || !String.IsNullOrWhiteSpace(settings.Repo) || !String.IsNullOrWhiteSpace(settings.LandingMode) || !String.IsNullOrWhiteSpace(settings.LogFile))
            {
                HelmConsole.Error.MarkupLine("[red]--vessel, --repo, --landing-mode and --log-file do not go with --workspace scratch or none:[/] there is no repository and nothing lands.");
                return 1;
            }

            if ((await EnsureCaptainsAsync().ConfigureAwait(false)).Count == 0) return 1;
            List<string> tasks = GoTaskList.Build(settings.Prompt, settings.Tasks);
            if (tasks.Count == 0)
            {
                HelmConsole.Error.MarkupLine("[red]Provide a prompt, or one or more --task values.[/]");
                return 1;
            }

            foreach (string task in tasks)
            {
                MissionDispatchResult? result = await CreateMissionAsync(new
                {
                    Title = task,
                    Description = task,
                    WorkspaceKind = workspace,
                    CaptainTarget = target.Target
                }).ConfigureAwait(false);
                if (result?.Mission == null) return 1;
                AnsiConsole.MarkupLine("[green]Dispatched[/] [bold]" + Markup.Escape(result.Mission.Id) + "[/] (" + workspace.ToString().ToLowerInvariant() + " workspace) " + Markup.Escape(task));
                BlackBoxInsightRendering.Routing(result.Mission.RoutingAdvice);
            }

            await WriteFreezeNoticeAsync().ConfigureAwait(false);
            return 0;
        }

        // Work that was accepted during a freeze of everything starts nothing, which "Dispatched" alone does not say.
        private async Task WriteFreezeNoticeAsync()
        {
            EnumerationResult<Freeze>? page = await PostAsync<EnumerationResult<Freeze>>("/api/v1/freezes/enumerate", new FreezeEnumerateRequest { Status = FreezeStateEnum.Active.ToString() }).ConfigureAwait(false);
            Freeze? freeze = page?.Objects.FirstOrDefault(f => f.Scope == FreezeScopeEnum.Server || f.Scope == FreezeScopeEnum.Tenant);
            if (freeze != null) AnsiConsole.MarkupLine("  [gold1]It does not start yet: all work is frozen (" + Markup.Escape(freeze.Reason) + ").[/] " + MemberHints.Release(freeze));
        }

        private async Task<string?> ResolveVesselIdAsync(GoSettings settings)
        {
            // Explicit --vessel flag: resolve by name/ID
            if (!string.IsNullOrEmpty(settings.Vessel))
            {
                EnumerationResult<Vessel>? vesselResult = await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false);
                List<Vessel>? vessels = vesselResult?.Objects;

                if (vessels == null || vessels.Count == 0)
                {
                    HelmConsole.Error.MarkupLine("[red]No vessels registered.[/]");
                    AnsiConsole.MarkupLine("Register one with [green]armada vessel add <name> <repoUrl>[/] or use [green]--repo[/].");
                    return null;
                }

                Vessel? match = EntityResolver.ResolveVessel(vessels, settings.Vessel);
                if (match != null) return match.Id;

                HelmConsole.Error.MarkupLine($"[red]Vessel not found:[/] {Markup.Escape(settings.Vessel)}");
                AnsiConsole.MarkupLine("[dim]Available vessels:[/]");
                foreach (Vessel v in vessels)
                {
                    AnsiConsole.MarkupLine($"  [dim]-[/] [dodgerblue1]{Markup.Escape(v.Name)}[/] [dim]({Markup.Escape(v.Id)})[/]");
                }
                return null;
            }

            // Explicit --repo flag or default to CWD
            string? repoSource = settings.Repo;
            if (string.IsNullOrEmpty(repoSource))
            {
                // Default: infer from current directory
                repoSource = null; // ResolveOrRegisterVesselAsync defaults to CWD
            }

            return await ResolveOrRegisterVesselAsync(repoSource).ConfigureAwait(false);
        }

        private async Task AutoScaleCaptainsAsync(int currentCaptainCount, int taskCount)
        {
            if (!IsLocalTarget())
            {
                // MaxCaptains and the runtime defaults come from this machine's settings, which do not describe a
                // remote Admiral; scale captains there explicitly.
                AnsiConsole.MarkupLine("[dim]Remote target: captains are not auto-scaled; add more with 'armada captain add' if missions queue.[/]");
                return;
            }

            Core.Settings.ArmadaSettings armadaSettings = GetSettings();
            int maxCaptains = armadaSettings.MaxCaptains > 0 ? armadaSettings.MaxCaptains : Core.Constants.DefaultMaxCaptains;
            int needed = Math.Min(taskCount, maxCaptains) - currentCaptainCount;

            for (int i = 0; i < needed; i++)
            {
                int captainNumber = currentCaptainCount + i + 1;
                AgentRuntimeEnum runtimeValue = AgentRuntimeEnum.ClaudeCode;
                if (!String.IsNullOrEmpty(armadaSettings.DefaultRuntime) && !AgentRuntimeParser.TryParse(armadaSettings.DefaultRuntime, out runtimeValue))
                {
                    HelmConsole.Error.MarkupLine("[red]DefaultRuntime setting: " + Markup.Escape(AgentRuntimeParser.DescribeInvalid(armadaSettings.DefaultRuntime)) + "[/]");
                    break;
                }

                if (runtimeValue == AgentRuntimeEnum.Mux)
                {
                    AnsiConsole.MarkupLine("[yellow]Skipping automatic Mux captain creation during auto-scale because a named endpoint is required.[/]");
                    break;
                }

                try
                {
                    Captain? captain = await PostAsync<Captain>("/api/v1/captains", new
                    {
                        Name = $"captain-{captainNumber}",
                        Runtime = runtimeValue
                    }).ConfigureAwait(false);

                    if (captain != null)
                    {
                        AnsiConsole.MarkupLine($"[dim]Auto-created captain-{captainNumber} for parallel work.[/]");
                    }
                }
                catch
                {
                    break; // Stop trying if creation fails
                }
            }
        }

        private async Task<int> WaitAndLogAsync(string voyageId, string logFile, CancellationToken token)
        {
            using StreamWriter writer = new StreamWriter(logFile, append: false) { AutoFlush = true };

            // Poll for mission assignment so we can find the captain log
            string? captainLogPath = null;
            long lastLogPosition = 0;

            while (!token.IsCancellationRequested)
            {
                await Task.Delay(2000, token).ConfigureAwait(false);

                // Check voyage status
                VoyageProgress? detail = await GetAsync<VoyageProgress>($"/api/v1/voyages/{voyageId}").ConfigureAwait(false);
                if (detail?.Voyage == null) continue;

                // Find mission log path from the voyage's first missions (one bounded page)
                if (captainLogPath == null)
                {
                    EnumerationResult<Mission>? firstMissions = await GetAsync<EnumerationResult<Mission>>($"/api/v1/missions?voyageId={voyageId}&maxResults=10&order=CreatedAscending").ConfigureAwait(false);
                    ArmadaLogPaths logPaths = ArmadaLogPaths.ForDefaultDataDirectory();
                    foreach (Mission m in firstMissions?.Objects ?? new List<Mission>())
                    {
                        // The mission's own log, else the current log of its captain.
                        captainLogPath = logPaths.ResolveMissionLog(m.Id, m.CaptainId);
                        if (captainLogPath != null) break;
                    }
                }

                // Stream new log content to file and console
                if (captainLogPath != null && File.Exists(captainLogPath))
                {
                    FileInfo fi = new FileInfo(captainLogPath);
                    if (fi.Length > lastLogPosition)
                    {
                        using FileStream fs = new FileStream(captainLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                        fs.Seek(lastLogPosition, SeekOrigin.Begin);
                        using StreamReader reader = new StreamReader(fs);
                        string? line;
                        while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
                        {
                            writer.WriteLine(line);
                            AnsiConsole.WriteLine(line);
                        }
                        lastLogPosition = fi.Length;
                    }
                }

                // Check if voyage is done
                if (detail.Voyage.Status == VoyageStatusEnum.Complete ||
                    detail.Voyage.Status == VoyageStatusEnum.Failed ||
                    detail.Voyage.Status == VoyageStatusEnum.Cancelled)
                {
                    // Flush any remaining log content
                    if (captainLogPath != null && File.Exists(captainLogPath))
                    {
                        FileInfo fi = new FileInfo(captainLogPath);
                        if (fi.Length > lastLogPosition)
                        {
                            using FileStream fs = new FileStream(captainLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                            fs.Seek(lastLogPosition, SeekOrigin.Begin);
                            using StreamReader reader = new StreamReader(fs);
                            string? line;
                            while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
                            {
                                writer.WriteLine(line);
                                AnsiConsole.WriteLine(line);
                            }
                        }
                    }

                    string statusColor = detail.Voyage.Status == VoyageStatusEnum.Complete ? "green" : "red";
                    AnsiConsole.MarkupLine($"\n[{statusColor}]Voyage {StatusWords.Name(detail.Voyage.Status.ToString())}.[/]");
                    AnsiConsole.MarkupLine($"[dim]Log saved to: {Markup.Escape(logFile)}[/]");

                    return detail.Voyage.Status == VoyageStatusEnum.Complete ? 0 : 1;
                }
            }

            return 1;
        }

        #endregion
    }
}
