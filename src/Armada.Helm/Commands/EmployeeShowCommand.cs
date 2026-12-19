namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Show an employee's captain priorities, tier-up ladder and track record.
    /// </summary>
    [Description("Show an employee's captain priorities, tier-up ladder and track record")]
    public class EmployeeShowCommand : EmployeeCommandBase<EmployeeNameSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeNameSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(employee);
                return 0;
            }

            if (employee == null)
            {
                AnsiConsole.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            EmployeeRendering.Write(employee, await EmployeeLoginAccountsAsync(employee).ConfigureAwait(false),
                await ReadNamesAsync(new[] { employee.ParentEmployeeId, employee.CreatedByEmployeeId, employee.CreatedByUserId }).ConfigureAwait(false));
            await WriteNextWakeAsync(employee).ConfigureAwait(false);
            EmployeeTrackRecordReport? record = await GetAsync<EmployeeTrackRecordReport>("/api/v1/employees/" + employee.Id + "/track-record").ConfigureAwait(false);
            if (record != null) TrackRecordRendering.Write(employee, record, await ReadNamesAsync(record.Detection.Select(d => d.CaptainId)).ConfigureAwait(false));
            return 0;
        }
    }
}
