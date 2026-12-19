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
    /// <c>armada mission assignment</c>: explain why this employee runs a mission on this captain.
    /// </summary>
    [Description("Explain why this employee runs a mission on this captain")]
    public class MissionAssignmentCommand : BaseCommand<MissionAssignmentSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a refusal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, MissionAssignmentSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            MissionAssignmentExplanation? answer = await GetAsync<MissionAssignmentExplanation>("/api/v1/missions/" + Uri.EscapeDataString(settings.Mission.Trim()) + "/assignment").ConfigureAwait(false);
            if (answer == null)
            {
                HelmConsole.Error.MarkupLine("[red]Mission not found: " + Markup.Escape(settings.Mission) + "[/]");
                return 1;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(answer);
                return 0;
            }

            AnsiConsole.WriteLine(answer.Summary);
            AnsiConsole.WriteLine(answer.EmployeeReason);
            if (answer.PassedOver.Count > 0)
            {
                Table table = new Table();
                table.AddColumn("Passed over");
                table.AddColumn("Model");
                table.AddColumn("Reason");
                foreach (AssignmentCandidate candidate in answer.PassedOver)
                    table.AddRow(Markup.Escape(candidate.CaptainName ?? candidate.CaptainId), Markup.Escape(candidate.Model ?? "-"), Markup.Escape(SelectionReasonText.For(candidate.Reason)));
                AnsiConsole.Write(table);
            }

            foreach (FirstPassRate rate in answer.TrackRecord)
                AnsiConsole.WriteLine("First pass on this captain (" + (rate.Tier?.ToString() ?? "no tier") + ", " + (rate.SizeBand?.ToString() ?? "size unknown") + "): " + rate.FirstPass + " of " + rate.Verified);
            return 0;
        }
    }
}
