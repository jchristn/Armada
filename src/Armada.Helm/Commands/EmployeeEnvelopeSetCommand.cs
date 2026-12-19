namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Set, replace or clear one envelope of an employee.
    /// </summary>
    [Description("Set the largest task an employee does reliably, for a duty and tier or a captain target")]
    public class EmployeeEnvelopeSetCommand : EmployeeCommandBase<EmployeeEnvelopeSetSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeEnvelopeSetSettings settings, CancellationToken cancellationToken)
        {
            bool hasCapabilities = settings.Capability != null && settings.Capability.Length > 0;
            bool hasLimits = settings.Files.HasValue || settings.Steps.HasValue || settings.Context.HasValue || hasCapabilities;
            int ways = (hasLimits ? 1 : 0) + (settings.AcceptMeasured ? 1 : 0) + (settings.Clear ? 1 : 0);
            if (ways != 1) return Refuse("Give limits (--files, --steps, --context, --capability), --accept-measured or --clear, one of them.");

            DutyEnum? duty = null;
            if (!String.IsNullOrWhiteSpace(settings.Duty))
            {
                if (!Enum.TryParse(settings.Duty.Trim(), true, out DutyEnum parsed) || !Enum.IsDefined(parsed)) return Refuse("--duty must be one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".");
                duty = parsed;
            }

            CaptainTierEnum? tier = null;
            if (!String.IsNullOrWhiteSpace(settings.Tier))
            {
                if (!Enum.TryParse(settings.Tier.Trim(), true, out CaptainTierEnum parsed) || !Enum.IsDefined(parsed)) return Refuse("--tier must be one of " + String.Join(", ", Enum.GetNames<CaptainTierEnum>()) + ".");
                tier = parsed;
            }

            CaptainTargetBuildResult target = await BuildCaptainTargetAsync(settings).ConfigureAwait(false);
            if (target.Error != null) return Refuse(target.Error);
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null) return Refuse("Employee not found.");

            EmployeeEnvelopeRequest request = new EmployeeEnvelopeRequest
            {
                Duty = duty,
                Tier = tier,
                CaptainTarget = target.Target,
                MaxFiles = settings.Files,
                MaxSteps = settings.Steps,
                MaxContextTokens = settings.Context,
                Capabilities = hasCapabilities ? new List<string>(settings.Capability!) : null,
                AcceptMeasured = settings.AcceptMeasured,
                Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim()
            };
            EmployeeEnvelopeView? view = await PutAsync<EmployeeEnvelopeView>(PathOf(employee) + "/envelopes", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(view);
                return 0;
            }

            if (view == null) return 1;
            AnsiConsole.MarkupLine(settings.Clear ? "[green]Envelope cleared.[/]" : "[green]Envelope saved.[/]");
            EmployeeEnvelopeRendering.Write(view);
            return 0;
        }

        private static int Refuse(string message)
        {
            HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(message) + "[/]");
            return 1;
        }
    }
}
