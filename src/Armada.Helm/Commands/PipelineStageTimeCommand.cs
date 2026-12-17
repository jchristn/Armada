namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// <c>armada pipeline stage-time &lt;pipeline&gt; [stage-order]</c>: show a pipeline's stage time settings (1.7.0), or
    /// set or clear one stage's first-response timeout, budget and overrun action. Reads the pipeline, changes only that
    /// stage, and sends the stages back with <c>PUT /api/v1/pipelines/{name}</c>.
    /// </summary>
    [Description("Show or set the stage time settings of a pipeline stage")]
    public class PipelineStageTimeCommand : BaseCommand<PipelineStageTimeSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a missing pipeline or stage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PipelineStageTimeSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            StageTimeFlags flags = StageTimeFlags.Parse(settings);
            if (flags.Error != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(flags.Error) + "[/]");
                return 1;
            }

            string path = "/api/v1/pipelines/" + Uri.EscapeDataString(settings.Pipeline.Trim());
            Pipeline? pipeline = await GetAsync<Pipeline>(path).ConfigureAwait(false);
            if (pipeline == null)
            {
                HelmConsole.Error.MarkupLine("[red]Pipeline not found: " + Markup.Escape(settings.Pipeline) + ". List pipelines in the dashboard or with armada tui.[/]");
                return 1;
            }

            if (!settings.StageOrder.HasValue)
            {
                if (flags.Any)
                {
                    HelmConsole.Error.MarkupLine("[red]Name the stage to change: armada pipeline stage-time " + Markup.Escape(pipeline.Name) + " <stage-order> ...[/]");
                    return 1;
                }

                return Show(settings, pipeline);
            }

            PipelineStage? stage = pipeline.Stages.FirstOrDefault(s => s.Order == settings.StageOrder.Value);
            if (stage == null)
            {
                string orders = String.Join(", ", pipeline.Stages.OrderBy(s => s.Order).Select(s => s.Order.ToString(CultureInfo.InvariantCulture)));
                HelmConsole.Error.MarkupLine("[red]Pipeline " + Markup.Escape(pipeline.Name) + " has no stage " + settings.StageOrder.Value.ToString(CultureInfo.InvariantCulture) + ". Stages: " + Markup.Escape(orders) + ".[/]");
                return 1;
            }

            if (flags.Any)
            {
                if (flags.HasFirstResponseTimeout) stage.FirstResponseTimeoutMs = flags.FirstResponseTimeoutMs;
                if (flags.HasStageBudget) stage.StageBudgetMinutes = flags.StageBudgetMinutes;
                if (flags.HasOverrunAction) stage.OverrunAction = flags.OverrunAction;
                Dictionary<string, object?> body = new Dictionary<string, object?>();
                body["Stages"] = pipeline.Stages;
                Pipeline? updated = await PutAsync<Pipeline>(path, body).ConfigureAwait(false);
                if (updated == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Failed to update pipeline: " + Markup.Escape(pipeline.Name) + "[/]");
                    return 1;
                }

                stage = updated.Stages.FirstOrDefault(s => s.Order == stage.Order) ?? stage;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(stage);
                return 0;
            }

            AnsiConsole.MarkupLine((flags.Any ? "[green]Saved.[/] " : "") + "Stage " + stage.Order.ToString(CultureInfo.InvariantCulture) + " (" + Markup.Escape(stage.EmployeeName) + "): "
                + Markup.Escape(StageTimeFlags.Describe(stage.FirstResponseTimeoutMs, stage.StageBudgetMinutes, stage.OverrunAction)));
            return 0;
        }

        private int Show(PipelineStageTimeSettings settings, Pipeline pipeline)
        {
            List<PipelineStage> stages = pipeline.Stages.OrderBy(s => s.Order).ToList();
            if (IsJsonMode(settings))
            {
                WriteJson(stages);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Stage time: " + pipeline.Name, null);
            table.AddColumn("[bold]Order[/]");
            table.AddColumn("[bold]Employee[/]");
            table.AddColumn("[bold]Stage time[/]");
            foreach (PipelineStage stage in stages)
                table.AddRow(stage.Order.ToString(CultureInfo.InvariantCulture), Markup.Escape(stage.EmployeeName), Markup.Escape(StageTimeFlags.Describe(stage.FirstResponseTimeoutMs, stage.StageBudgetMinutes, stage.OverrunAction)));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]Change one with: armada pipeline stage-time " + Markup.Escape(pipeline.Name) + " <order> --stage-budget 20 --overrun-action reroute[/]");
            return 0;
        }
    }
}
