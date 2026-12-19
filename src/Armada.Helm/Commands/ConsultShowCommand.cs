namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Show a consult with its answer.
    /// </summary>
    [Description("Show a consult with its answer")]
    public class ConsultShowCommand : BaseCommand<ConsultShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ConsultShowSettings settings, CancellationToken cancellationToken)
        {
            Consult? consult = await GetAsync<Consult>("/api/v1/consults/" + Uri.EscapeDataString(settings.Id.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(consult);
                return 0;
            }

            if (consult == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(consult.Id) + "[/] " + consult.State + ", asked " + consult.CreatedUtc.ToString("yyyy-MM-dd HH:mm") + " UTC");
            AnsiConsole.MarkupLine("  From " + Markup.Escape(consult.AskerName ?? consult.AskerEmployeeId) + " to " + Markup.Escape(consult.EmployeeName ?? consult.EmployeeId ?? "") + (consult.Depth > 1 ? ", inside consult " + Markup.Escape(consult.ParentConsultId ?? "") : ""));
            AnsiConsole.MarkupLine("  Question: " + Markup.Escape(consult.QuestionText));
            if (consult.References.Count > 0) AnsiConsole.MarkupLine("  About: " + Markup.Escape(String.Join(", ", consult.References)));
            if (consult.AnswerText != null) AnsiConsole.MarkupLine("  Answer: " + Markup.Escape(consult.AnswerText));
            else if (consult.ErrorText != null) AnsiConsole.MarkupLine("  [red]No answer:[/] " + Markup.Escape(consult.ErrorText));
            else AnsiConsole.MarkupLine("  [gold1]No answer yet.[/]");
            return 0;
        }
    }
}
