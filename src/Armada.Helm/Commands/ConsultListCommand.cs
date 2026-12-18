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

            Table table = new Table();
            table.AddColumn(new TableColumn("ID").NoWrap());
            table.AddColumn(new TableColumn("State").NoWrap());
            foreach (string column in new[] { "From", "To", "Question" }) table.AddColumn(column);
            foreach (Consult consult in page.Objects)
                table.AddRow(Markup.Escape(consult.Id), consult.State.ToString(), Markup.Escape(consult.AskerName ?? consult.AskerEmployeeId), Markup.Escape(consult.EmployeeName ?? consult.EmployeeId ?? ""),
                    Markup.Escape(FirstLine(consult.QuestionText)));
            AnsiConsole.Write(table);
            if (page.TotalRecords > page.Objects.Count) AnsiConsole.MarkupLine("[dim]" + page.Objects.Count + " of " + page.TotalRecords + " consults.[/]");
            return 0;
        }

        private static string FirstLine(string text)
        {
            string line = text.Trim().Split('\n')[0].Trim();
            return line.Length <= 80 ? line : line.Substring(0, 77) + "...";
        }
    }
}
