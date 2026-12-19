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
    /// List the fires of a trigger: every delivery it received and what it started.
    /// </summary>
    [Description("List the fires of a trigger")]
    public class TriggerFiresCommand : BaseCommand<TriggerIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerIdSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<TriggerFire>? page = await PostAsync<EnumerationResult<TriggerFire>>("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name) + "/fires/enumerate", new { MaxResults = 50 }).ConfigureAwait(false);
            List<TriggerFire> fires = page?.Objects ?? new List<TriggerFire>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(fires);
                return 0;
            }

            if (ListNotes.WroteEmpty(fires.Count, "It has not fired yet.", "Try it with: armada trigger test " + settings.Name)) return 0;
            Table table = TableRenderer.CreateTable("Fires (" + fires.Count + " of " + (page?.TotalRecords ?? 0) + ")", null);
            foreach (string column in new[] { "When", "Outcome", "Result", "Started", "Event", "Id" }) table.AddColumn(column);
            foreach (TriggerFire fire in fires)
            {
                string started = fire.StartedKind == null ? "" : fire.StartedKind + " " + fire.StartedId;
                table.AddRow(fire.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), fire.Outcome.ToString(), fire.Result?.ToString() ?? "", Markup.Escape(started),
                    Markup.Escape((fire.EventName ?? "") + (fire.Action != null ? "/" + fire.Action : "")), Markup.Escape(fire.Id) + (fire.IsTest ? " (test)" : ""));
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
