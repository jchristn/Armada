namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the people of an office.
    /// </summary>
    [Description("List the people who may talk to an executive")]
    public class ExecutiveMembersListCommand : ExecutiveCommandBase<EmployeeRecordsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRecordsSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            EnumerationResult<OfficeMember>? page = await PostAsync<EnumerationResult<OfficeMember>>(AppendPagination(OfficeOf(executive) + "/members/enumerate", settings), new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            EntityNames names = await ReadNamesAsync((page?.Objects ?? new List<OfficeMember>()).Select(m => (string?)m.UserId).Append(executive.OwnerUserId)).ConfigureAwait(false);
            AnsiConsole.MarkupLine("Owner: " + Markup.Escape(names.Of(executive.OwnerUserId) ?? "none yet, so everyone in the tenant may talk to it"));
            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No other members.[/]");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Members (" + page.TotalRecords + ")", null);
            foreach (string column in new[] { "User", "May approve", "Added (UTC)" }) table.AddColumn(column);
            foreach (OfficeMember member in page.Objects) table.AddRow(Markup.Escape(names.Of(member.UserId) ?? "-"), member.CanApprove ? "yes" : "no", member.CreatedUtc.ToString("yyyy-MM-dd HH:mm"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
