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
    using Armada.Helm.Rendering;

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

            Table table = OrganizationWords.TableWithId(null, "What is wrong", "State", "ID");
            foreach (Finding finding in page.Objects)
                table.AddRow(Markup.Escape(Short(finding.Scenario)) + "\n[dim]" + (finding.Severity == HandoffFindingSeverityEnum.Blocking ? "Blocks the work. " : "") + "From " + Markup.Escape(finding.AuthorEmployeeName ?? finding.AuthorUserId ?? "-") + " to " + Markup.Escape(finding.AddresseeEmployeeName ?? finding.AddresseeUserId ?? "-")
                    + ", " + OrganizationWords.Time(finding.CreatedUtc) + "[/]", OrganizationWords.Say(finding.State) + (finding.Disposition == null ? "" : "\n[dim]" + OrganizationWords.Say(finding.Disposition) + "[/]"), Markup.Escape(finding.Id));
            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private static string Short(string text)
        {
            string line = text.Replace('\r', ' ').Replace('\n', ' ');
            return line.Length > 80 ? line.Substring(0, 77) + "..." : line;
        }
    }
}
