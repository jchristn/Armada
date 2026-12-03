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
    /// <c>armada pipeline parallel-slices &lt;pipeline&gt; [limit]</c>: show or set the most slices of one plan that run at
    /// once (R17-5.14). <c>server</c> clears it so the server's MaxParallelSlices applies; <c>unlimited</c> or 0 is no
    /// slice limit. Sends only <c>MaxParallelSlices</c> with <c>PUT /api/v1/pipelines/{name}</c>.
    /// </summary>
    [Description("Show or set the most slices of one plan that run at once")]
    public class PipelineParallelSlicesCommand : BaseCommand<PipelineParallelSlicesSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a missing pipeline.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PipelineParallelSlicesSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            int? limit = null;
            bool change = !String.IsNullOrWhiteSpace(settings.Limit);
            if (change && !TryParse(settings.Limit!, out limit))
            {
                HelmConsole.Error.MarkupLine("[red]The limit must be a number from 1 to 20, unlimited (or 0), or server.[/]");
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
                body["MaxParallelSlices"] = limit;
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
                WriteJson(new Dictionary<string, object?> { { "Name", pipeline.Name }, { "MaxParallelSlices", pipeline.MaxParallelSlices } });
                return 0;
            }

            AnsiConsole.MarkupLine((change ? "[green]Saved.[/] " : "") + Markup.Escape(pipeline.Name) + ": " + Markup.Escape(Describe(pipeline.MaxParallelSlices)));
            return 0;
        }

        /// <summary>
        /// Plain text of a parallel slice limit.
        /// </summary>
        /// <param name="maxParallelSlices">Stored limit, or null.</param>
        /// <returns>The text.</returns>
        public static string Describe(int? maxParallelSlices)
        {
            if (!maxParallelSlices.HasValue) return "the server's MaxParallelSlices applies (default 2)";
            if (maxParallelSlices.Value == 0) return "no slice limit (disjoint slices all run at once)";
            if (maxParallelSlices.Value == 1) return "one slice at a time";
            return "at most " + maxParallelSlices.Value.ToString(CultureInfo.InvariantCulture) + " disjoint slices at once";
        }

        /// <summary>
        /// Parse a limit argument: server clears it (null), unlimited or 0 is 0, else 1 to 20.
        /// </summary>
        /// <param name="text">Argument.</param>
        /// <param name="limit">The limit, or null for server.</param>
        /// <returns>True when the argument is valid.</returns>
        public static bool TryParse(string text, out int? limit)
        {
            limit = null;
            string value = (text ?? "").Trim();
            if (String.Equals(value, "server", StringComparison.OrdinalIgnoreCase)) return true;
            if (String.Equals(value, "unlimited", StringComparison.OrdinalIgnoreCase)) { limit = 0; return true; }
            if (!Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) return false;
            if (n < Pipeline.MinMaxParallelSlices || n > Pipeline.MaxMaxParallelSlices) return false;
            limit = n;
            return true;
        }
    }
}
