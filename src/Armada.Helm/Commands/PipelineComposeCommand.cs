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
    /// <c>armada pipeline compose</c>: compose a stage list for one voyage.
    /// </summary>
    [Description("Compose a stage list for one voyage")]
    public class PipelineComposeCommand : BaseCommand<PipelineComposeSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a refusal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PipelineComposeSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            PipelineComposeRequest request = new PipelineComposeRequest { Description = settings.PipelineDescription };
            foreach (string text in settings.Stages ?? Array.Empty<string>())
            {
                PipelineStage? stage = ParseStage(text);
                if (stage == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Not a stage: " + Markup.Escape(text) + ". Give a duty (" + String.Join(", ", Enum.GetNames<DutyEnum>()) + ") or duty:employee.[/]");
                    return 1;
                }

                stage.Order = request.Stages.Count + 1;
                request.Stages.Add(stage);
            }

            PipelineComposition? answer = await PostAsync<PipelineComposition>("/api/v1/pipelines/compose" + (settings.Preview ? "?preview=true" : ""), request).ConfigureAwait(false);
            if (answer == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteJson(answer);
                return answer.Valid ? 0 : 1;
            }

            foreach (PipelineCompositionFinding finding in answer.Findings) HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(finding.Rule + ": " + finding.Message) + "[/]");
            if (answer.Stored && answer.Pipeline != null)
                AnsiConsole.MarkupLine("[green]Composed.[/] Dispatch one voyage with the pipeline id " + Markup.Escape(answer.Pipeline.Id) + ".");
            else if (answer.Valid) AnsiConsole.WriteLine("The stages pass the composition policy. Nothing was stored.");
            else HelmConsole.Error.WriteLine("Nothing was stored. Change the stages and run it again.");
            return answer.Valid ? 0 : 1;
        }

        /// <summary>
        /// Read a stage written as a duty or duty:employee.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The stage, or null when the duty is not one.</returns>
        public static PipelineStage? ParseStage(string? text)
        {
            string[] parts = (text ?? "").Split(':', 2, StringSplitOptions.TrimEntries);
            if (!Enum.TryParse(parts[0], true, out DutyEnum duty) || !Enum.IsDefined(duty) || Int32.TryParse(parts[0], out _)) return null;
            PipelineStage stage = new PipelineStage { Duty = duty };
            if (parts.Length == 2 && parts[1].Length > 0) stage.EmployeeName = parts[1];
            return stage;
        }
    }
}
