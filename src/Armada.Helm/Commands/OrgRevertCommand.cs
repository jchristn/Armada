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

    /// <summary>
    /// Undo a manifest apply.
    /// </summary>
    [Description("Undo a manifest apply")]
    public class OrgRevertCommand : BaseCommand<OrgRevertSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgRevertSettings settings, CancellationToken cancellationToken)
        {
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
