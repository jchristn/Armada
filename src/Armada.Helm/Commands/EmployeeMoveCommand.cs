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
    /// Move an employee, with everyone below it, under another manager.
    /// </summary>
    [Description("Move an employee, with everyone below it, under another manager")]
    public class EmployeeMoveCommand : EmployeeCommandBase<EmployeeMoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeMoveSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }
            if (String.IsNullOrWhiteSpace(settings.Manager) == !settings.Root)
            {
                HelmConsole.Error.MarkupLine("[red]Name a new manager with --manager, or make it a root with --root.[/]");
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

            MoveRequest request = new MoveRequest { ManagerId = managerId, Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            if (settings.DryRun)
            {
                MovePreview? preview = await PostAsync<MovePreview>(PathOf(employee) + "/move/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteJson(preview);
                    return 0;
                }

                if (preview == null) return 1;
                AnsiConsole.MarkupLine(Markup.Escape(preview.EmployeeName) + " and " + (preview.Moving - 1) + " below it would move from " + Markup.Escape(preview.FromManagerName ?? "the root") + " to " + Markup.Escape(preview.ToManagerName ?? "the root") + ".");
                foreach (AuthorityChange lost in preview.AuthorityLost) AnsiConsole.MarkupLine("[gold1]Loses " + Markup.Escape(lost.Kind.ToString()) + "[/] (" + Markup.Escape(lost.EmployeeName) + "): " + Markup.Escape(lost.Reason));
                List<OrganizationRefusal> refusals = preview.Refusals;
            foreach (OrganizationRefusal refusal in refusals) AnsiConsole.MarkupLine("[red]" + Markup.Escape(refusal.Code) + ":[/] " + Markup.Escape(refusal.Message));
                return refusals.Count == 0 ? 0 : 1;
            }

            TreeOperationResult? result = await PostAsync<TreeOperationResult>(PathOf(employee) + "/move", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Moved " + Markup.Escape(employee.Name) + ".[/]" + (result != null && result.AuthorityRevoked.Count > 0 ? " " + result.AuthorityRevoked.Count + " authority items were revoked." : ""));
            return 0;
        }
    }
}
