namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Client;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show an employee's inbox: what was filed for it, newest first.
    /// </summary>
    [Description("Show an employee's inbox")]
    public class EmployeeInboxCommand : BaseCommand<EmployeeInboxSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeInboxSettings settings, CancellationToken cancellationToken)
        {
            object body = new { settings.State, settings.Kind };
            EnumerationResult<EmployeeInboxItem>? page = await PostAsync<EnumerationResult<EmployeeInboxItem>>(
                "/api/v1/employees/" + Uri.EscapeDataString(settings.Name) + "/inbox/enumerate" + PagingArguments.Querystring(settings.ApplyPaging(new PagedQuery(), 50)), body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, "Nothing in the inbox of " + settings.Name + ".", settings.State == null && settings.Kind == null ? "" : "Leave out the filters to see all.")) return 0;
            Table table = TableRenderer.CreateTable("Inbox of " + Markup.Escape(settings.Name) + " (" + (page?.TotalRecords ?? 0) + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Filed", page!.Objects.Select(i => i.Id)));
            foreach (string column in new[] { "Kind", "Urgency", "State", "Body" }) table.AddColumn(column);
            foreach (EmployeeInboxItem item in page.Objects)
            {
                table.AddRow(ListNotes.Named(ListNotes.When(item.CreatedUtc), item.Id), item.Kind.ToString(), item.Urgency.ToString(), item.State.ToString(), Markup.Escape(ListNotes.Line(item.Body)));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }
    }
}
