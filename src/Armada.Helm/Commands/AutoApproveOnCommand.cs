namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Turn on a standing approval of the employees' requests to run or store commands on hosts.
    /// </summary>
    [Description("Approve at once, in your name, employees' requests to run or store commands on your hosts")]
    public class AutoApproveOnCommand : EmployeeCommandBase<AutoApproveOnSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AutoApproveOnSettings settings, CancellationToken cancellationToken)
        {
            int named = (String.IsNullOrWhiteSpace(settings.Employee) ? 0 : 1) + (String.IsNullOrWhiteSpace(settings.Team) ? 0 : 1) + (settings.Everyone ? 1 : 0);
            if (named != 1) throw new ArgumentException("Say whose requests: --employee <name>, --team <name> or --everyone (one of them).");
            List<HostCommandActKindEnum> acts = new List<HostCommandActKindEnum>();
            if (settings.StoreCommands) acts.Add(HostCommandActKindEnum.StoreCommand);
            if (settings.CheckCommands) acts.Add(HostCommandActKindEnum.CheckCommand);
            if (settings.FleetActionCommands) acts.Add(HostCommandActKindEnum.FleetActionCommand);
            if (acts.Count == 0) throw new ArgumentException("Say what is approved at once: --store-commands, --check-commands and/or --fleet-action-commands.");

            StandingApprovalRequest request = new StandingApprovalRequest { Acts = acts, Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason.Trim() };
            string? employeeName = null;
            if (settings.Everyone) request.Scope = StandingApprovalScopeEnum.Tenant;
            else
            {
                Employee? employee = await ReadEmployeeAsync((settings.Employee ?? settings.Team)!).ConfigureAwait(false);
                if (employee == null) return 1;
                request.Scope = String.IsNullOrWhiteSpace(settings.Employee) ? StandingApprovalScopeEnum.Team : StandingApprovalScopeEnum.Employee;
                request.EmployeeId = employee.Id;
                employeeName = employee.Name;
            }

            string who = AutoApproveWords.Who(request.Scope, employeeName);
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Turn on auto-approve for " + who + "?",
                "From now on, when " + who + " asks to " + AutoApproveWords.Acts(acts) + ", it is approved at once in your name and nobody is asked. "
                + "A command can read everything the account of its host can read. " + AutoApproveWords.Limits + " You will be asked for your password.")) return 1;

            StandingApproval? created = await PostAsync<StandingApproval>("/api/v1/standing-approvals", request).ConfigureAwait(false);
            if (created == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(created);
            else AnsiConsole.MarkupLine("[yellow]Auto-approve is on.[/] Requests of " + Markup.Escape(who) + " to " + Markup.Escape(AutoApproveWords.Acts(acts)) + " are approved at once in your name [dim](" + Markup.Escape(created.Id) + ")[/]. Turn it off with: armada auto-approve revoke " + Markup.Escape(created.Id));
            return 0;
        }
    }
}
