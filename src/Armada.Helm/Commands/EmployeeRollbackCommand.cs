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
    /// Make the definition of an earlier revision the one in use again, as a new revision.
    /// </summary>
    [Description("Restore an earlier revision of an employee, as a new revision")]
    public class EmployeeRollbackCommand : EmployeeCommandBase<EmployeeRollbackSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRollbackSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Number < 1)
            {
                HelmConsole.Error.MarkupLine("[red]The revision number must be 1 or more.[/]");
                return 1;
            }

            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            string number = settings.Number.ToString(CultureInfo.InvariantCulture);
            EmployeeChangeNote note = new EmployeeChangeNote
            {
                Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim(),
                Evidence = settings.Evidence == null || settings.Evidence.Length == 0 ? null : new List<string>(settings.Evidence)
            };
            Employee? restored = await PostAsync<Employee>(PathOf(employee) + "/revisions/" + number + "/rollback", note).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(restored);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]" + Markup.Escape(employee.Name) + " has the definition of revision " + number + " again, as a new revision.[/]");
            if (restored != null) EmployeeRendering.Write(restored, await EmployeeLoginAccountsAsync(restored).ConfigureAwait(false));
            return 0;
        }
    }
}
