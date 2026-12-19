namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// armada vessel scaffold: create a repository from a template or from nothing and register it, or preview it with --dry-run.
    /// </summary>
    [Description("Create a new repository and register it as a vessel; --dry-run prints what would happen")]
    public class VesselScaffoldCommand : BaseCommand<VesselScaffoldSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, VesselScaffoldSettings settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            string[] parts = settings.Repository.Split('/');
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
            {
                HelmConsole.Error.MarkupLine("[red]Name the repository as account/name, such as acme/billing.[/]");
                return 1;
            }

            if (String.IsNullOrWhiteSpace(settings.Fleet))
            {
                HelmConsole.Error.MarkupLine("[red]--fleet is required: the fleet the vessel joins. List fleets with: armada fleet list[/]");
                return 1;
            }

            RepositoryVisibilityEnum visibility = RepositoryVisibilityEnum.Private;
            if (!String.IsNullOrWhiteSpace(settings.Visibility) && !EnumNames.TryParse(settings.Visibility, true, out visibility))
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(settings.Visibility) + " is not a visibility. Use " + String.Join(", ", Enum.GetNames<RepositoryVisibilityEnum>()) + ".[/]");
                return 1;
            }

            VesselScaffoldRequest request = new VesselScaffoldRequest
            {
                Account = parts[0],
                Name = parts[1],
                Visibility = visibility,
                FleetId = settings.Fleet,
                Template = settings.Template,
                Description = settings.Description,
                DefaultBranch = settings.Branch
            };
            if (!String.IsNullOrWhiteSpace(settings.InstructionsFile))
            {
                if (!File.Exists(settings.InstructionsFile))
                {
                    HelmConsole.Error.MarkupLine("[red]No file at " + Markup.Escape(settings.InstructionsFile) + ".[/]");
                    return 1;
                }

                request.Instructions = await File.ReadAllTextAsync(settings.InstructionsFile, cancellationToken).ConfigureAwait(false);
            }

            EnumerationResult<Fleet>? fleets = await GetAsync<EnumerationResult<Fleet>>("/api/v1/fleets").ConfigureAwait(false);
            Fleet? fleet = fleets == null ? null : EntityResolver.ResolveFleet(fleets.Objects, settings.Fleet);
            if (fleet != null) request.FleetId = fleet.Id;

            if (settings.DryRun)
            {
                VesselScaffoldPreview? preview = await PostAsync<VesselScaffoldPreview>("/api/v1/vessels/scaffold/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteJson(preview);
                else if (preview != null) WritePreview(preview);
                return preview == null || preview.Outcome == VesselScaffoldOutcomeEnum.Refused ? 1 : 0;
            }

            VesselScaffoldResult? result = await PostAsync<VesselScaffoldResult>("/api/v1/vessels/scaffold", request).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteJson(result);
            else if (result != null) AnsiConsole.MarkupLine((result.Outcome == VesselScaffoldOutcomeEnum.Registered ? "[green]Created.[/] " : "[gold1]Started.[/] ") + Markup.Escape(result.Message));
            return result == null ? 1 : 0;
        }

        private static void WritePreview(VesselScaffoldPreview preview)
        {
            string lead = preview.Outcome == VesselScaffoldOutcomeEnum.Refused ? "[red]Cannot be created.[/] "
                : preview.Outcome == VesselScaffoldOutcomeEnum.Proposed ? "[gold1]Needs approval.[/] " : "[green]Can be created.[/] ";
            AnsiConsole.MarkupLine(lead + Markup.Escape(preview.Message));
            if (preview.RemoteUrl != null) AnsiConsole.MarkupLine("[dim]Remote: " + Markup.Escape(preview.RemoteUrl) + "[/]");
            if (preview.Outcome != VesselScaffoldOutcomeEnum.Refused) AnsiConsole.MarkupLine("[dim]Nothing was created. Run it again without --dry-run.[/]");
        }
    }
}
