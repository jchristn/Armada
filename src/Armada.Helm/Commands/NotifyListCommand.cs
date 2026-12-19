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
    using Armada.Helm.Rendering;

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
            foreach (string column in new[] { "Name", "URL", "Events", "Severity", "Active", "Id" }) table.AddColumn(column);
            foreach (NotificationEndpoint endpoint in endpoints)
            {
                table.AddRow(Markup.Escape(endpoint.Name), Markup.Escape(endpoint.Url), Markup.Escape(String.Join(", ", endpoint.Events)), endpoint.MinSeverity.ToString(), endpoint.Active ? "yes" : "no", Markup.Escape(endpoint.Id));
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
