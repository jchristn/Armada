namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show an employee's inbox: what was filed for it, newest first.
    /// </summary>
    [Description("Show an employee's inbox")]
    public class EmployeeInboxCommand : BaseCommand<EmployeeInboxSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeInboxSettings settings, CancellationToken cancellationToken)
        {
            object body = new { MaxResults = Math.Clamp(settings.Max, 1, 1000), settings.State, settings.Kind };
            EnumerationResult<EmployeeInboxItem>? page = await PostAsync<EnumerationResult<EmployeeInboxItem>>(
                "/api/v1/employees/" + Uri.EscapeDataString(settings.Name) + "/inbox/enumerate", body).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (ListNotes.WroteEmpty(page?.Objects.Count ?? 0, "Nothing in the inbox of " + settings.Name + ".", settings.State == null && settings.Kind == null ? "" : "Leave out the filters to see all.")) return 0;
            Table table = TableRenderer.CreateTable("Inbox of " + Markup.Escape(settings.Name) + " (" + (page?.TotalRecords ?? 0) + ")", null);
            foreach (string column in new[] { "Kind", "Urgency", "State", "Filed", "Body", "Id" }) table.AddColumn(column);
            foreach (EmployeeInboxItem item in page?.Objects ?? new System.Collections.Generic.List<EmployeeInboxItem>())
            {
                string full = item.Body ?? String.Empty;
                string text = full.Length > 80 ? full.Substring(0, 77) + "..." : full;
                table.AddRow(item.Kind.ToString(), item.Urgency.ToString(), item.State.ToString(), item.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), Markup.Escape(text.Replace('\n', ' ')), Markup.Escape(item.Id));
            }

            AnsiConsole.Write(table);
            ListNotes.WriteRest(page!, "--max");
            return 0;
        }
    }
}
