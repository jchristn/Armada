namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// List the standing approvals of commands on hosts.
    /// </summary>
    [Description("Show whether employees' requests to run or store commands on your hosts are approved at once")]
    public class AutoApproveListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<StandingApproval>? items = await EnumerateAllAsync<StandingApproval>("/api/v1/standing-approvals/enumerate").ConfigureAwait(false);
            if (items == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(items);
                return 0;
            }

            if (!items.Any(i => i.Active))
                AnsiConsole.MarkupLine("Auto-approve is [bold]off[/]. Every request of an employee to run or store a command waits for a person in Needs You.");
            if (items.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]Turn it on with: armada auto-approve on --employee <name> --store-commands[/]");
                return 0;
            }

            EntityNames names = await ReadNamesAsync(items.SelectMany(i => new[] { i.EmployeeId, i.GrantedByUserId })).ConfigureAwait(false);
            Table table = new Table().Border(TableBorder.Rounded).Title("Auto-approve (" + items.Count + ")");
            table.AddColumn("Whose requests");
            table.AddColumn("Approved at once");
            table.AddColumn("Turned on by");
            table.AddColumn("Used");
            table.AddColumn("State");
            table.AddColumn("ID");
            foreach (StandingApproval item in items)
                table.AddRow(
                    Markup.Escape(AutoApproveWords.Who(item.Scope, names.Of(item.EmployeeId) ?? item.EmployeeId)),
                    Markup.Escape(AutoApproveWords.Acts(item.Acts)),
                    Markup.Escape(names.Of(item.GrantedByUserId) ?? item.GrantedByUserId ?? "-") + "\n[dim]" + Markup.Escape(item.CreatedUtc.ToString("yyyy-MM-dd HH:mm")) + " UTC[/]",
                    item.UseCount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    item.Active ? "[yellow]On[/]" : "[dim]Revoked[/]",
                    Markup.Escape(item.Id));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]" + Markup.Escape(AutoApproveWords.Allows) + " Revoke one with: armada auto-approve revoke <id>[/]");
            return 0;
        }
    }
}
