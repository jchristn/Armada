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
            if (settings.DryRun)
            {
                RetirePreview? preview = await PostAsync<RetirePreview>(PathOf(employee) + "/retire/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteJson(preview);
                    return 0;
                }

                if (preview == null) return 1;
                AnsiConsole.MarkupLine(preview.DirectReports.Count + " direct reports would move to " + Markup.Escape(preview.SuccessorName ?? "the person it answers to") + ".");
                foreach (OpenWorkItem item in preview.OpenWork) AnsiConsole.MarkupLine("[gold1]Open " + Markup.Escape(item.Kind) + "[/] " + Markup.Escape(item.Id) + ": " + Markup.Escape(item.Title));
                foreach (AuthorityChange item in preview.Authority) AnsiConsole.MarkupLine("[gold1]Revoked " + Markup.Escape(item.Kind.ToString()) + "[/] (" + Markup.Escape(item.EmployeeName) + ")");
                List<OrganizationRefusal> refusals = preview.Refusals;
            foreach (OrganizationRefusal refusal in refusals) AnsiConsole.MarkupLine("[red]" + Markup.Escape(refusal.Code) + ":[/] " + Markup.Escape(refusal.Message));
                return refusals.Count == 0 ? 0 : 1;
            }

            TreeOperationResult? result = await PostAsync<TreeOperationResult>(PathOf(employee) + "/retire", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Retired " + Markup.Escape(employee.Name) + ".[/]" + (result == null ? "" : " " + result.ReportsMoved.Count + " reports moved, " + result.InboxItemsClosed + " inbox items closed, " + result.AuthorityRevoked.Count + " authority items revoked."));
            return 0;
        }
    }
}
