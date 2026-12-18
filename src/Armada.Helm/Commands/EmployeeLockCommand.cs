namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Lock an employee, or fields of it, against retuning.
    /// </summary>
    [Description("Lock an employee, or fields of it, against retuning")]
    public class EmployeeLockCommand : EmployeeCommandBase<EmployeeLockSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeLockSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }
            EmployeeLockRequest request = new EmployeeLockRequest { Fields = settings.Field == null || settings.Field.Length == 0 ? null : new List<string>(settings.Field), Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            EmployeeLocks? locks = await PutAsync<EmployeeLocks>(PathOf(employee) + "/locks", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(locks);
                return 0;
            }

            if (locks == null) return 1;
            if (locks.Locks.Count == 0) AnsiConsole.MarkupLine(Markup.Escape(employee.Name) + " has no locks.");
            foreach (EmployeeLock item in locks.Locks) AnsiConsole.MarkupLine("[gold1]Locked[/] " + Markup.Escape(item.Field == EmployeeLock.WholeDefinition ? "the whole definition" : item.Field) + (item.Reason == null ? "" : ": " + Markup.Escape(item.Reason)));
            return 0;
        }
    }
}
