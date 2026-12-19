namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List the tenant's notification endpoints, without secrets.
    /// </summary>
    [Description("List notification endpoints")]
    public class NotifyListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<NotificationEndpoint> endpoints = await EnumerateAllAsync<NotificationEndpoint>("/api/v1/notification-endpoints/enumerate").ConfigureAwait(false) ?? new List<NotificationEndpoint>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(endpoints);
                return 0;
            }

            if (ListNotes.WroteEmpty(endpoints.Count, "No notification endpoints.", "Add one with: armada notify add <name> <url>")) return 0;
            Table table = TableRenderer.CreateTable("Notification endpoints (" + endpoints.Count + ")", null);
            table.AddColumn(ListNotes.NamedColumn("Endpoint", endpoints.Select(e => e.Id)));
            foreach (string column in new[] { "URL", "Events", "Severity", "Active" }) table.AddColumn(column);
            foreach (NotificationEndpoint endpoint in endpoints)
            {
                table.AddRow(ListNotes.Named(endpoint.Name, endpoint.Id), Markup.Escape(endpoint.Url), Markup.Escape(endpoint.Events.Count == 0 ? "all" : String.Join(", ", endpoint.Events)), endpoint.MinSeverity.ToString(), endpoint.Active ? "yes" : "no");
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
