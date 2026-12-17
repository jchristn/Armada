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
    /// <c>armada pipeline stage-target &lt;pipeline&gt; [stage-order]</c>: show a pipeline's stage targets, or set or clear
    /// the captain target of one stage (who runs that stage's missions) with the same flags as <c>armada go</c>. Reads the
    /// pipeline, changes only that stage's <c>CaptainTarget</c>, and sends the stages back with
    /// <c>PUT /api/v1/pipelines/{name}</c>, which keeps every other stage member as stored.
    /// </summary>
    [Description("Show, set or clear the captain target of a pipeline stage")]
    public class PipelineStageTargetCommand : BaseCommand<PipelineStageTargetSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a missing pipeline or stage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PipelineStageTargetSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            string path = "/api/v1/pipelines/" + Uri.EscapeDataString(settings.Pipeline.Trim());
            Pipeline? pipeline = await GetAsync<Pipeline>(path).ConfigureAwait(false);
            if (pipeline == null)
            {
                HelmConsole.Error.MarkupLine("[red]Pipeline not found: " + Markup.Escape(settings.Pipeline) + ". List pipelines in the dashboard or with armada tui.[/]");
                return 1;
            }

            bool hasTargetFlags = !String.IsNullOrWhiteSpace(settings.Captain) || !String.IsNullOrWhiteSpace(settings.Login) || !String.IsNullOrWhiteSpace(settings.Runtime)
                || !String.IsNullOrWhiteSpace(settings.Model) || !String.IsNullOrWhiteSpace(settings.Strategy) || settings.Strict || settings.NoStrict;
            if (!settings.StageOrder.HasValue)
            {
                if (hasTargetFlags || settings.Clear)
                {
                    HelmConsole.Error.MarkupLine("[red]Name the stage to change: armada pipeline stage-target " + Markup.Escape(pipeline.Name) + " <stage-order> ...[/]");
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

            if (settings.Clear && hasTargetFlags)
            {
                HelmConsole.Error.MarkupLine("[red]Use --clear or the target flags (--captain, --login, --runtime), not both.[/]");
                return 1;
            }

            if (!settings.Clear && !hasTargetFlags)
            {
                if (IsJsonMode(settings))
                {
                    WriteJson(stage);
                    return 0;
                }

                AnsiConsole.MarkupLine("Stage " + stage.Order.ToString(CultureInfo.InvariantCulture) + " (" + Markup.Escape(stage.EmployeeName) + "): " + Markup.Escape(CaptainTargetText.Describe(stage.CaptainTarget)));
                AnsiConsole.MarkupLine("[dim]Set one with --captain, --login or --runtime, or remove it with --clear.[/]");
                return 0;
            }

            string? displayName = null;
            if (settings.Clear)
            {
                stage.CaptainTarget = null;
            }
            else
            {
                CaptainTargetBuildResult built = await BuildCaptainTargetAsync(settings).ConfigureAwait(false);
                if (built.Error != null)
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(built.Error) + "[/]");
                    return 1;
                }

                stage.CaptainTarget = built.Target;
                displayName = built.DisplayName;
            }

            Dictionary<string, object?> body = new Dictionary<string, object?>();
            body["Stages"] = pipeline.Stages;
            Pipeline? updated = await PutAsync<Pipeline>(path, body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(updated);
                return updated == null ? 1 : 0;
            }

            PipelineStage? saved = updated?.Stages.FirstOrDefault(s => s.Order == stage.Order) ?? stage;
            AnsiConsole.MarkupLine(settings.Clear
                ? "[green]Target removed from stage " + stage.Order.ToString(CultureInfo.InvariantCulture) + "[/] of [bold]" + Markup.Escape(pipeline.Name) + "[/]: the stage uses default routing."
                : "[green]Stage " + stage.Order.ToString(CultureInfo.InvariantCulture) + "[/] of [bold]" + Markup.Escape(pipeline.Name) + "[/] now runs on: " + Markup.Escape(CaptainTargetText.Describe(saved.CaptainTarget, displayName)) + ".");
            return 0;
        }

        private int Show(PipelineStageTargetSettings settings, Pipeline pipeline)
        {
            List<PipelineStage> stages = pipeline.Stages.OrderBy(s => s.Order).ToList();
            if (IsJsonMode(settings))
            {
                WriteJson(stages);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Stage targets: " + pipeline.Name, null);
            table.AddColumn("[bold]Order[/]");
            table.AddColumn("[bold]Employee[/]");
            table.AddColumn("[bold]Target[/]");
            foreach (PipelineStage stage in stages)
                table.AddRow(stage.Order.ToString(CultureInfo.InvariantCulture), Markup.Escape(stage.EmployeeName), Markup.Escape(CaptainTargetText.Describe(stage.CaptainTarget)));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]Change one with: armada pipeline stage-target " + Markup.Escape(pipeline.Name) + " <order> --runtime claude --strategy lowest-usage[/]");
            return 0;
        }
    }
}
