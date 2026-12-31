namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Create a new voyage with missions.
    /// </summary>
    [Description("Create a new voyage with missions")]
    public class VoyageCreateCommand : BaseCommand<VoyageCreateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, VoyageCreateSettings settings, CancellationToken cancellationToken)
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

            // Resolve vessel by name
            string? vesselId = settings.VesselId;
            if (!string.IsNullOrEmpty(vesselId) && !vesselId.StartsWith("vsl_"))
            {
                EnumerationResult<Vessel>? vesselResult = await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false);
                List<Vessel>? vessels = vesselResult?.Objects;
                if (vessels != null)
                {
                    Vessel? match = EntityResolver.ResolveVessel(vessels, vesselId);
                    if (match != null) vesselId = match.Id;
                }
            }

            List<object> missions = new List<object>();
            List<SelectedPlaybook> selectedPlaybooks = await ResolvePlaybookSelectionsAsync(settings.Playbooks).ConfigureAwait(false);
            if (settings.Playbooks != null && selectedPlaybooks.Count != settings.Playbooks.Length)
            {
                return 1;
            }

            if (settings.Missions != null)
            {
                foreach (string desc in settings.Missions)
                {
                    missions.Add(new
                    {
                        Title = desc,
                        Description = desc,
                        VesselId = vesselId,
                        Employee = string.IsNullOrWhiteSpace(settings.EmployeeName) ? null : settings.EmployeeName.Trim(),
                        Duty = duty,
                        Mode = settings.Mode
                    });
                }
            }

            object body = new
            {
                Title = settings.Title,
                VesselId = vesselId,
                Missions = missions,
                SelectedPlaybooks = selectedPlaybooks,
                CaptainTarget = target.Target,
                PipelineId = string.IsNullOrWhiteSpace(settings.Pipeline) ? null : settings.Pipeline.Trim()
            };

            Voyage? voyage = await PostAsync<Voyage>("/api/v1/voyages", body).ConfigureAwait(false);

            if (IsJsonMode(settings))
            {
                WriteResponseJson(voyage);
                return 0;
            }

            if (voyage != null)
            {
                AnsiConsole.MarkupLine($"[green]Voyage launched![/] [bold]{Markup.Escape(voyage.Title)}[/] [dim]({Markup.Escape(voyage.Id)})[/]");
                AnsiConsole.MarkupLine($"  [dodgerblue1]{missions.Count} mission(s)[/] queued.");
                if (target.Target != null)
                    AnsiConsole.MarkupLine($"  [dodgerblue1]Target:[/] {Markup.Escape(CaptainTargetText.Describe(target.Target, target.DisplayName))}");
                voyage.RoutingAdvice?.ForEach(BlackBoxInsightRendering.Routing);
                AnsiConsole.MarkupLine($"  Run [green]armada watch[/] to monitor progress.");
            }

            return 0;
        }

        private async Task<List<SelectedPlaybook>> ResolvePlaybookSelectionsAsync(string[]? selections)
        {
            List<SelectedPlaybook> results = new List<SelectedPlaybook>();
            if (selections == null || selections.Length == 0) return results;

            List<Playbook> playbooks = await PlaybookPages.ReadAllAsync(path => GetAsync<EnumerationResult<Playbook>>(path)).ConfigureAwait(false);

            foreach (string rawSelection in selections)
            {
                if (string.IsNullOrWhiteSpace(rawSelection)) continue;

                string token = rawSelection.Trim();
                PlaybookDeliveryModeEnum mode = PlaybookDeliveryModeEnum.InstructionWithReference;
                int modeSeparator = token.LastIndexOf(':');
                if (modeSeparator > 0)
                {
                    string candidateMode = token.Substring(modeSeparator + 1);
                    if (Enum.TryParse(candidateMode, true, out PlaybookDeliveryModeEnum parsedMode))
                    {
                        mode = parsedMode;
                        token = token.Substring(0, modeSeparator);
                    }
                }

                Playbook? playbook = playbooks.FirstOrDefault(p =>
                    string.Equals(p.Id, token, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.FileName, token, StringComparison.OrdinalIgnoreCase));

                if (playbook == null)
                {
                    HelmConsole.Error.MarkupLine($"[red]Playbook not found:[/] {Markup.Escape(token)}");
                    return new List<SelectedPlaybook>();
                }

                results.Add(new SelectedPlaybook
                {
                    PlaybookId = playbook.Id,
                    DeliveryMode = mode
                });
            }

            return results;
        }
    }
}
