namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Organization;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List the fires of a trigger: every delivery it received and what it started.
    /// </summary>
    [Description("List the fires of a trigger")]
    public class TriggerFiresCommand : BaseCommand<TriggerRecordsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TriggerRecordsSettings settings, CancellationToken cancellationToken)
        {
            EnumerationResult<TriggerFire>? page = await PostAsync<EnumerationResult<TriggerFire>>("/api/v1/triggers/" + Uri.EscapeDataString(settings.Name) + "/fires/enumerate", settings.ApplyPaging(new PagedQuery(), 50)).ConfigureAwait(false);
            List<TriggerFire> fires = page?.Objects ?? new List<TriggerFire>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(fires);
                return 0;
            }

            if (ListNotes.WroteEmpty(fires.Count, "It has not fired yet.", "Try it with: armada trigger test " + settings.Name)) return 0;
            Table table = TableRenderer.CreateTable("Fires (" + fires.Count + " of " + (page?.TotalRecords ?? 0) + ")", null);
            table.AddColumn(ListNotes.NamedColumn("When", fires.Select(f => f.Id)));
            foreach (string column in new[] { "What arrived", "Outcome", "Started" }) table.AddColumn(column);
            foreach (TriggerFire fire in fires)
            {
                string started = fire.StartedKind == null ? fire.Result?.ToString() ?? "" : fire.StartedKind + " " + fire.StartedId;
                string arrived = fire.Summary ?? (fire.EventName ?? "") + (fire.Action != null ? "/" + fire.Action : "");
                table.AddRow(ListNotes.Named(ListNotes.When(fire.CreatedUtc) + (fire.IsTest ? " (test)" : ""), fire.Id), Markup.Escape(ListNotes.Line(arrived)), fire.Outcome.ToString(), Markup.Escape(started));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page!);
            foreach (TriggerFireOutcomeEnum outcome in fires.Select(f => f.Outcome).Distinct())
            {
                string? advice = TriggerText.Advice(outcome);
                if (advice != null) AnsiConsole.MarkupLine(outcome + ": [dim]" + Markup.Escape(advice) + "[/]");
            }

            return 0;
        }
    }
}
