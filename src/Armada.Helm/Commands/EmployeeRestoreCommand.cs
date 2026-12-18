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
    /// Bring a retired employee back.
    /// </summary>
    [Description("Bring a retired employee back")]
    public class EmployeeRestoreCommand : EmployeeCommandBase<EmployeeRestoreSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRestoreSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }
            string? managerId = null;
            if (!String.IsNullOrWhiteSpace(settings.Manager))
            {
                Employee? found = await ReadEmployeeAsync(settings.Manager).ConfigureAwait(false);
                if (found == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Employee not found: " + Markup.Escape(settings.Manager) + "[/]");
                    return 1;
                }

                managerId = found.Id;
            }

            RestoreRequest request = new RestoreRequest { ManagerId = managerId, Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            TreeOperationResult? result = await PostAsync<TreeOperationResult>(PathOf(employee) + "/restore", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]" + Markup.Escape(employee.Name) + " is back.[/]");
            return 0;
        }
    }
}
