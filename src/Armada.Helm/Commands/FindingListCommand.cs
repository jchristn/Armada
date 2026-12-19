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
    /// List findings.
    /// </summary>
    [Description("List findings")]
    public class FindingListCommand : BaseCommand<FindingListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FindingListSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<Finding>? page = await PostAsync<EnumerationResult<Finding>>(AppendPagination("/api/v1/findings/enumerate", settings),
                new FindingEnumerateRequest { Status = settings.Status, EmployeeId = settings.Employee, VoyageId = settings.Voyage, MissionId = settings.Mission, UnsettledOnly = !settings.All && settings.Status == null }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine(settings.All || settings.Status != null ? "[gold1]No findings.[/]" : "[gold1]No finding is waiting. Use --all to list closed ones.[/]");
                return 0;
            }

            Table table = new Table();
            foreach (string column in new[] { "ID", "State", "Severity", "About", "From", "To", "Finding", "Created (UTC)" }) table.AddColumn(column);
            foreach (Finding finding in page.Objects)
                table.AddRow(Markup.Escape(finding.Id), finding.State.ToString(), finding.Severity.ToString(), finding.SubjectKind.ToString(), Markup.Escape(finding.AuthorEmployeeName ?? finding.AuthorUserId ?? ""),
                    Markup.Escape(finding.AddresseeEmployeeName ?? finding.AddresseeUserId ?? ""), Markup.Escape(Short(finding.Scenario)), finding.CreatedUtc.ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }

        private static string Short(string text)
        {
            string line = text.Replace('\r', ' ').Replace('\n', ' ');
            return line.Length > 80 ? line.Substring(0, 77) + "..." : line;
        }
    }
}
