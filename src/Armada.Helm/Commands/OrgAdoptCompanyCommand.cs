namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Reorganize the built-in employees into the company structure, or with --dry-run print what that would change.
    /// </summary>
    [Description("Reorganize the built-in employees into the company structure")]
    public class OrgAdoptCompanyCommand : BaseCommand<OrgAdoptCompanySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgAdoptCompanySettings settings, CancellationToken cancellationToken)
        {
            CompanyReorganizationPlan? plan = await GetAsync<CompanyReorganizationPlan>("/api/v1/organization/company-structure").ConfigureAwait(false);
            if (plan == null) return 1;
            if (!settings.DryRun && !plan.InPlace)
            {
                if (!IsJsonMode(settings)) Print(plan, false);
                if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Reorganize into the company structure?",
                    "The employees keep their ids, prompts, routing and history. Old names keep working.")) return 1;
                plan = await PostAsync<CompanyReorganizationPlan>("/api/v1/organization/company-structure/adopt", new CompanyReorganizationRequest { Reason = settings.Reason }).ConfigureAwait(false);
                if (plan == null) return 1;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(plan);
                return 0;
            }

            if (settings.DryRun || plan.InPlace || plan.Applied) Print(plan, plan.Applied);
            return 0;
        }

        private static void Print(CompanyReorganizationPlan plan, bool applied)
        {
            if (plan.InPlace && !applied)
            {
                AnsiConsole.MarkupLine("[green]The company structure is in place.[/] Nothing to change.");
                return;
            }

            AnsiConsole.MarkupLine(applied ? "[green]Reorganized into the company structure.[/]" : "[bold]Reorganizing into the company structure changes:[/]");
            foreach (CompanyReorganizationStep step in plan.Steps)
            {
                string mark = !applied ? "  " : step.Error != null ? "  [red]not done[/] " : "  [green]done[/] ";
                AnsiConsole.MarkupLine(mark + Markup.Escape(step.Describe()) + (step.Error == null ? "" : " [red]" + Markup.Escape(step.Error) + "[/]"));
            }

            if (applied) return;
            if (plan.Declined) AnsiConsole.MarkupLine("[dim]A person declined it in Needs You (" + Markup.Escape(plan.ProposalId ?? "") + "), so Armada does not ask again. You can still apply it.[/]");
            else if (plan.ProposalStatus == ProposalStatusEnum.Pending) AnsiConsole.MarkupLine("[dim]It waits in Needs You as " + Markup.Escape(plan.ProposalId ?? "") + ".[/]");
            AnsiConsole.MarkupLine("[dim]Apply it with: armada org adopt-company[/]");
        }
    }
}
