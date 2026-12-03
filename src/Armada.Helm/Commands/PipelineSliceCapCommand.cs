namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada pipeline slice-cap &lt;pipeline&gt; [cap]</c>: show or set the most slices the pipeline's Architect may
    /// plan (R17-5.2). <c>probe</c> clears the cap so the size probe decides; <c>unlimited</c> or 0 is the 1.6.0 behavior.
    /// Sends only <c>MaxArchitectSlices</c> with <c>PUT /api/v1/pipelines/{name}</c>.
    /// </summary>
    [Description("Show or set the most slices a pipeline's Architect may plan")]
    public class PipelineSliceCapCommand : BaseCommand<PipelineSliceCapSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a missing pipeline.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PipelineSliceCapSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            int? cap = null;
            bool change = !String.IsNullOrWhiteSpace(settings.Cap);
            if (change && !TryParse(settings.Cap!, out cap))
            {
                HelmConsole.Error.MarkupLine("[red]The cap must be a number from 1 to 50, unlimited (or 0), or probe.[/]");
                return 1;
            }

            string path = "/api/v1/pipelines/" + Uri.EscapeDataString(settings.Pipeline.Trim());
            Pipeline? pipeline = await GetAsync<Pipeline>(path).ConfigureAwait(false);
            if (pipeline == null)
            {
                HelmConsole.Error.MarkupLine("[red]Pipeline not found: " + Markup.Escape(settings.Pipeline) + ". List pipelines in the dashboard or with armada tui.[/]");
                return 1;
            }

            if (change)
            {
                Dictionary<string, object?> body = new Dictionary<string, object?>();
                body["MaxArchitectSlices"] = cap;
                Pipeline? updated = await PutAsync<Pipeline>(path, body).ConfigureAwait(false);
                if (updated == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Failed to update pipeline: " + Markup.Escape(pipeline.Name) + "[/]");
                    return 1;
                }
                pipeline = updated;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(new Dictionary<string, object?> { { "Name", pipeline.Name }, { "MaxArchitectSlices", pipeline.MaxArchitectSlices } });
                return 0;
            }

            AnsiConsole.MarkupLine((change ? "[green]Saved.[/] " : "") + Markup.Escape(pipeline.Name) + ": " + Markup.Escape(Describe(pipeline.MaxArchitectSlices)));
            return 0;
        }

        /// <summary>
        /// Plain text of a slice cap.
        /// </summary>
        /// <param name="maxArchitectSlices">Stored cap, or null.</param>
        /// <returns>The text.</returns>
        public static string Describe(int? maxArchitectSlices)
        {
            if (!maxArchitectSlices.HasValue) return "the size probe decides (1, 2 or 4 slices for a Small, Medium or Large request)";
            if (maxArchitectSlices.Value == 0) return "unlimited";
            return "at most " + maxArchitectSlices.Value.ToString(CultureInfo.InvariantCulture) + (maxArchitectSlices.Value == 1 ? " slice" : " slices");
        }

        /// <summary>
        /// Parse a cap argument: probe clears it (null), unlimited or 0 is 0, else 1 to 50.
        /// </summary>
        /// <param name="text">Argument.</param>
        /// <param name="cap">The cap, or null for probe.</param>
        /// <returns>True when the argument is valid.</returns>
        public static bool TryParse(string text, out int? cap)
        {
            cap = null;
            string value = (text ?? "").Trim();
            if (String.Equals(value, "probe", StringComparison.OrdinalIgnoreCase)) return true;
            if (String.Equals(value, "unlimited", StringComparison.OrdinalIgnoreCase)) { cap = 0; return true; }
            if (!Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) return false;
            if (n < Pipeline.MinMaxArchitectSlices || n > Pipeline.MaxMaxArchitectSlices) return false;
            cap = n;
            return true;
        }
    }
}
