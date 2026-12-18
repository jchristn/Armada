namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Change the instructions or duties of an employee, optionally trying it first.
    /// </summary>
    [Description("Change the instructions or duties of an employee, optionally trying it first")]
    public class EmployeeRetuneCommand : EmployeeCommandBase<EmployeeRetuneSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRetuneSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }
            string? instructions = settings.Instructions;
            if (!String.IsNullOrWhiteSpace(settings.InstructionsFile)) instructions = await System.IO.File.ReadAllTextAsync(settings.InstructionsFile, cancellationToken).ConfigureAwait(false);
            List<Armada.Core.Enums.DutyEnum>? duties = null;
            if (settings.Duty != null && settings.Duty.Length > 0)
            {
                duties = new List<Armada.Core.Enums.DutyEnum>();
                foreach (string duty in settings.Duty)
                {
                    if (!Enum.TryParse(duty, true, out Armada.Core.Enums.DutyEnum parsed))
                    {
                        HelmConsole.Error.MarkupLine("[red]Unknown duty: " + Markup.Escape(duty) + "[/]");
                        return 1;
                    }

                    duties.Add(parsed);
                }
            }

            RetuneRequest request = new RetuneRequest
            {
                Instructions = instructions,
                AdditionalInstructions = settings.Vessel != null || settings.Fleet != null ? instructions : null,
                PromptTemplateName = settings.Template,
                Duties = duties,
                VesselId = settings.Vessel,
                FleetId = settings.Fleet,
                Evidence = settings.Evidence == null || settings.Evidence.Length == 0 ? null : new List<string>(settings.Evidence),
                Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim(),
                Trial = settings.Trial || settings.Shadow ? new RetuneTrialOptions { Kind = settings.Shadow ? Armada.Core.Enums.RetuneTrialKindEnum.Shadow : Armada.Core.Enums.RetuneTrialKindEnum.Trial } : null
            };
            if (request.AdditionalInstructions != null) request.Instructions = null;
            if (settings.DryRun)
            {
                RetunePreview? preview = await PostAsync<RetunePreview>(PathOf(employee) + "/retune/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteJson(preview);
                    return 0;
                }

                if (preview == null) return 1;
                AnsiConsole.MarkupLine(Markup.Escape(preview.Explanation));
                OrganizationWords.WriteChanges(preview.Changes);
                List<OrganizationRefusal> refusals = preview.Refusals;
                foreach (OrganizationRefusal refusal in refusals) AnsiConsole.MarkupLine("[red]Refused:[/] " + Markup.Escape(refusal.Message));
                AnsiConsole.MarkupLine("[dim]Nothing was changed.[/]");
                return refusals.Count == 0 ? 0 : 1;
            }

            RetuneResult? result = await PostAsync<RetuneResult>(PathOf(employee) + "/retune", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            if (result == null) return 1;
            if (result.Trial != null) AnsiConsole.MarkupLine("[green]Trying revision " + result.Trial.RevisionNumber + " first.[/] Watch it with: armada trial show " + Markup.Escape(result.Trial.Id));
            else if (result.ProposalId != null) AnsiConsole.MarkupLine("[gold1]Nothing changed yet: a person has to approve it.[/] See it with: armada inbox list");
            else if (result.ProjectProfile != null) AnsiConsole.MarkupLine("[green]Changed " + Markup.Escape(employee.Name) + " for these repositories only.[/] [dim]Project profile " + Markup.Escape(result.ProjectProfile.Id) + "[/]");
            else AnsiConsole.MarkupLine("[green]Changed " + Markup.Escape(employee.Name) + (result.Revision != null ? ", now on revision " + result.Revision.Number : "") + ".[/]");
            return 0;
        }
    }
}
