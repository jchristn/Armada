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
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Organization;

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
                HelmConsole.Error.MarkupLine("[red]Name a new manager with --manager, or put it at the top of the tree with --root.[/]");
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
            if (settings.DryRun || (!settings.Yes && !IsJsonMode(settings)))
            {
                MovePreview? preview = await PostAsync<MovePreview>(PathOf(employee) + "/move/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings))
                {
                    WriteJson(preview);
                    return 0;
                }

                if (preview == null) return 1;
                AnsiConsole.WriteLine(TreeOperationText.Move(OrganizationWords.English, preview));
                if (preview.Refusals.Count > 0) return 1;
                if (settings.DryRun)
                {
                    AnsiConsole.MarkupLine("[dim]Nothing was changed.[/]");
                    return 0;
                }

                if (!ConfirmOrExplain("Move [bold]" + Markup.Escape(employee.Name) + "[/]?", "move " + employee.Name)) return 1;
            }

            TreeOperationResult? result = await PostAsync<TreeOperationResult>(PathOf(employee) + "/move", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Moved " + Markup.Escape(employee.Name) + ".[/]" + (result != null && result.AuthorityRevoked.Count > 0 ? " Permissions taken back: " + result.AuthorityRevoked.Count + "." : ""));
            return 0;
        }
    }
}
