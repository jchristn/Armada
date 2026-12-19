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
    /// Retire an employee: it takes no new work, its inbox closes and its authority is revoked.
    /// </summary>
    [Description("Retire an employee: it takes no new work, its inbox closes and its authority is revoked")]
    public class EmployeeRetireCommand : EmployeeCommandBase<EmployeeRetireSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRetireSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }
            string? successorId = null;
            if (!String.IsNullOrWhiteSpace(settings.Successor))
            {
                Employee? found = await ReadEmployeeAsync(settings.Successor).ConfigureAwait(false);
                if (found == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Employee not found: " + Markup.Escape(settings.Successor) + "[/]");
                    return 1;
                }

                successorId = found.Id;
            }

            RetireRequest request = new RetireRequest { SuccessorId = successorId, Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            if (settings.DryRun && IsJsonMode(settings))
            {
                WriteJson(await PostAsync<RetirePreview>(PathOf(employee) + "/retire/preview", request).ConfigureAwait(false));
                return 0;
            }

            if (settings.DryRun || (!settings.Yes && !IsJsonMode(settings)))
            {
                if (!await PreviewRetireAsync(employee, request).ConfigureAwait(false)) return 1;
                if (settings.DryRun)
                {
                    AnsiConsole.MarkupLine("[dim]Nothing was changed.[/]");
                    return 0;
                }
            }

            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Retire " + employee.Name + "?", "It takes no new work, its inbox items are closed and its authority stops. Its record and its history stay.")) return 1;

            TreeOperationResult? result = await PostAsync<TreeOperationResult>(PathOf(employee) + "/retire", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Retired " + Markup.Escape(employee.Name) + ".[/]" + (result == null ? "" : " Direct reports moved: " + result.ReportsMoved.Count + ". Inbox items closed: " + result.InboxItemsClosed + ". Permissions stopped: " + result.AuthorityRevoked.Count + "."));
            AnsiConsole.MarkupLine("Bring it back with: armada employee restore " + Markup.Escape(employee.Id));
            return 0;
        }
    }
}
