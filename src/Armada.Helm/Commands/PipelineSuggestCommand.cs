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
    /// <c>armada pipeline suggest</c>: rank pipelines for a piece of work by their record on similar work.
    /// </summary>
    [Description("Rank pipelines for a piece of work by their record on similar work")]
    public class PipelineSuggestCommand : BaseCommand<PipelineSuggestSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Exit code: 0 on success, 1 on a usage error or a refusal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, PipelineSuggestSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            PipelineSuggestRequest request = new PipelineSuggestRequest { Title = settings.Title, Description = settings.WorkDescription, MaxResults = settings.Max };
            PipelineSuggestions? answer = await PostAsync<PipelineSuggestions>("/api/v1/pipelines/suggest", request).ConfigureAwait(false);
            if (answer == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteJson(answer);
                return 0;
            }

            if (answer.Suggestions.Count == 0)
            {
                AnsiConsole.WriteLine("No pipeline to suggest. List pipelines in the dashboard, or compose one with armada pipeline compose.");
                return 0;
            }

            Table table = new Table();
            table.AddColumn("Pipeline");
            table.AddColumn("Score");
            table.AddColumn("Why");
            foreach (PipelineSuggestion suggestion in answer.Suggestions)
                table.AddRow(Markup.Escape(suggestion.PipelineName), suggestion.Score.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), Markup.Escape(suggestion.Reason));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
