namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Create a standalone mission.
    /// </summary>
    [Description("Create a new mission")]
    public class MissionCreateCommand : BaseCommand<MissionCreateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MissionCreateSettings settings, CancellationToken cancellationToken)
        {
            DutyEnum? duty = null;
            if (!string.IsNullOrWhiteSpace(settings.Duty))
            {
                if (!DutyOption.TryParse(settings.Duty, out DutyEnum parsed))
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(DutyOption.Refusal) + "[/]");
                    return 1;
                }

                duty = parsed;
            }

            CaptainTargetBuildResult target = await BuildCaptainTargetAsync(settings).ConfigureAwait(false);
            if (target.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(target.Error) + "[/]");
                return 1;
            }

            Mission mission = new Mission(settings.Title, settings.Description);
            mission.CaptainTarget = target.Target;

            // Resolve vessel by name or ID
            if (!string.IsNullOrEmpty(settings.Vessel))
            {
                EnumerationResult<Vessel>? vesselResult = await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false);
                List<Vessel>? vessels = vesselResult?.Objects;
                if (vessels != null)
                {
                    Vessel? match = EntityResolver.ResolveVessel(vessels, settings.Vessel);
                    if (match != null) mission.VesselId = match.Id;
                    else mission.VesselId = settings.Vessel; // Pass raw, let server validate
                }
            }

            if (!string.IsNullOrEmpty(settings.Voyage)) mission.VoyageId = settings.Voyage;
            if (settings.Priority.HasValue) mission.Priority = settings.Priority.Value;
            if (!string.IsNullOrEmpty(settings.Parent)) mission.ParentMissionId = settings.Parent;
            if (!string.IsNullOrEmpty(settings.BranchStrategy))
            {
                if (!Enum.TryParse<MissionBranchStrategyEnum>(settings.BranchStrategy, true, out MissionBranchStrategyEnum strategy) || !Enum.IsDefined(typeof(MissionBranchStrategyEnum), strategy))
                {
                    HelmConsole.Error.MarkupLine("[red]--branch-strategy must be New, ContinueParent or ForkFromParent.[/]");
                    return 1;
                }
                mission.BranchStrategy = strategy;
            }
            if (!string.IsNullOrWhiteSpace(settings.EmployeeName)) mission.EmployeeName = settings.EmployeeName.Trim();
            mission.Duty = duty;
            if (!string.IsNullOrWhiteSpace(settings.Mode))
            {
                if (!Enum.TryParse<MissionModeEnum>(settings.Mode, true, out MissionModeEnum mode) || !Enum.IsDefined(typeof(MissionModeEnum), mode))
                {
                    HelmConsole.Error.MarkupLine("[red]--mode must be Implementation, Audit or Research.[/]");
                    return 1;
                }
                mission.Mode = mode;
            }
            if (settings.MaxFiles.HasValue || settings.MaxSteps.HasValue || settings.MinServedContextTokens.HasValue || (settings.RequiredTools != null && settings.RequiredTools.Length > 0))
            {
                // The server validates the envelope (it may only tighten the vessel default) and answers 400 with the reason.
                mission.WorkerEnvelope = new WorkerEnvelope
                {
                    MaxFiles = settings.MaxFiles,
                    MaxSteps = settings.MaxSteps,
                    MinServedContextTokens = settings.MinServedContextTokens,
                    RequiredTools = settings.RequiredTools != null ? new List<string>(settings.RequiredTools) : new List<string>()
                };
            }

            MissionDispatchResult? result = await CreateMissionAsync(mission).ConfigureAwait(false);
            Mission? created = result?.Mission;

            if (created == null)
            {
                HelmConsole.Error.MarkupLine("[red]Failed to create mission.[/]");
                return 1;
            }

            if (IsJsonMode(settings))
            {
                if (!string.IsNullOrEmpty(result!.Warning)) HelmConsole.Error.MarkupLine("[gold1]Warning:[/] " + Markup.Escape(result.Warning));
                WriteResponseJson(created);
                return 0;
            }

            AnsiConsole.MarkupLine($"[green]Mission created![/]");
            AnsiConsole.MarkupLine($"  [dodgerblue1]Id:[/]     [dim]{Markup.Escape(created.Id)}[/]");
            AnsiConsole.MarkupLine($"  [dodgerblue1]Title:[/]  [bold]{Markup.Escape(created.Title)}[/]");
            AnsiConsole.MarkupLine($"  [dodgerblue1]Status:[/] {StatusWords.Name(created.Status.ToString())}");
            if (!string.IsNullOrEmpty(created.EmployeeName))
                AnsiConsole.MarkupLine($"  [dodgerblue1]Employee:[/] {Markup.Escape(created.EmployeeName)}{(created.Duty.HasValue ? " (" + created.Duty.Value + ")" : "")}");
            if (!string.IsNullOrEmpty(created.CaptainId))
                AnsiConsole.MarkupLine($"  [dodgerblue1]Captain:[/] {Markup.Escape(created.CaptainId)}");
            if (target.Target != null)
                AnsiConsole.MarkupLine($"  [dodgerblue1]Target:[/] {Markup.Escape(CaptainTargetText.Describe(created.CaptainTarget ?? target.Target, target.DisplayName))}");
            if (!string.IsNullOrEmpty(result!.Warning))
                AnsiConsole.MarkupLine($"  [gold1]Warning:[/] {Markup.Escape(result.Warning)}");
            BlackBoxInsightRendering.Routing(created.RoutingAdvice);
            AnsiConsole.MarkupLine($"  Run [green]armada watch[/] to monitor progress.");
            return 0;
        }
    }
}
