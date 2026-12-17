namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the revisions of an employee's definition, or read one.
    /// </summary>
    [Description("List an employee's revisions, or read one")]
    public class EmployeeRevisionsCommand : EmployeeCommandBase<EmployeeRevisionsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRevisionsSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Number.HasValue && settings.Number.Value < 1)
            {
                HelmConsole.Error.MarkupLine("[red]--number must be 1 or more.[/]");
                return 1;
            }

            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            string root = PathOf(employee) + "/revisions/";
            if (settings.Number.HasValue)
            {
                EmployeeRevision? revision = await GetAsync<EmployeeRevision>(root + settings.Number.Value.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteJson(revision);
                else if (revision != null) EmployeeRevisionRendering.Write(employee, revision);
                return 0;
            }

            EnumerationResult<EmployeeRevision>? page = await PostAsync<EnumerationResult<EmployeeRevision>>(root + "enumerate",
                settings.ApplyPaging(new EnumerationQuery(), 100)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No revisions found.[/]");
                return 0;
            }

            EmployeeRevisionRendering.WriteList(employee, page);
            return 0;
        }
    }
}
