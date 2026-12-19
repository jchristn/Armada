namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the questions employees asked each other.
    /// </summary>
    [Description("List the questions employees asked each other")]
    public class ConsultListCommand : BaseCommand<ConsultListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ConsultListSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Consult>? page = await PostAsync<EnumerationResult<Consult>>(AppendPagination("/api/v1/consults/enumerate", settings),
                new ConsultEnumerateRequest { Status = settings.Status, EmployeeId = settings.Employee }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No consults.[/]");
                return 0;
            }

            Table table = OrganizationWords.TableWithId(null, "Question", "State", "ID");
            foreach (Consult consult in page.Objects)
                table.AddRow(Markup.Escape(FirstLine(consult.QuestionText)) + "\n[dim]" + Markup.Escape((consult.AskerName ?? consult.AskerEmployeeId) + " asked " + (consult.EmployeeName ?? consult.EmployeeId ?? "-")) + "[/]", OrganizationWords.Say(consult.State), Markup.Escape(consult.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private static string FirstLine(string text)
        {
            string line = text.Trim().Split('\n')[0].Trim();
            return line.Length <= 80 ? line : line.Substring(0, 77) + "...";
        }
    }
}
