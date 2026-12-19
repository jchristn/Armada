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
    /// Undo a manifest apply.
    /// </summary>
    [Description("Undo a manifest apply")]
    public class OrgRevertCommand : BaseCommand<OrgRevertSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgRevertSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Undo manifest apply " + settings.Id.Trim() + "?",
                "It retires the employees the apply hired, takes back what it granted, and restores what it changed. What changed since stays as it is.")) return 1;

            ManifestApply? apply = await PostAsync<ManifestApply>("/api/v1/organization/manifest/applies/" + Uri.EscapeDataString(settings.Id.Trim()) + "/revert", new ManifestRevertRequest { Reason = settings.Reason }).ConfigureAwait(false);
            if (apply == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteJson(apply);
                return 0;
            }

            AnsiConsole.MarkupLine((apply.Status == ManifestApplyStatusEnum.Reverted ? "[green]Reverted[/] " : "[gold1]Partly reverted[/] ") + Markup.Escape(apply.Id) + ".");
            foreach (ManifestStep step in apply.Steps)
            {
                if (step.Outcome != ManifestStepOutcomeEnum.NotReverted) continue;
                AnsiConsole.MarkupLine("  [gold1]left[/] " + step.Kind + " " + Markup.Escape(step.EmployeeName) + ": " + Markup.Escape(step.Message ?? ""));
            }

            return 0;
        }
    }
}
