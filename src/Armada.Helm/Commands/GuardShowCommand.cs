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

    /// <summary>
    /// Show the limits in force.
    /// </summary>
    [Description("Show every guard limit and where it comes from")]
    public class GuardShowCommand : BaseCommand<GuardShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, GuardShowSettings settings, CancellationToken cancellationToken)
        {
            string query = GuardText.Query(new KeyValuePair<string, string?>("employeeId", settings.Employee));
            GuardsInForce? guards = await GetAsync<GuardsInForce>("/api/v1/guards/effective" + query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(guards);
                return guards == null ? 1 : 0;
            }

            if (guards == null) return 1;
            Table table = new Table();
            foreach (string column in new[] { "Limit", "Value", "From", "Guard" }) table.AddColumn(column);
            foreach (GuardExplanation guard in guards.Guards)
                foreach (GuardLimitInForce limit in guard.Limits) table.AddRow(Markup.Escape(limit.Setting), GuardText.Limit(limit), GuardText.Source(limit), guard.Guard.ToString());
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[dim]Change one with: armada guard set <limit> <value>. What one does: armada guard explain <guard>[/]");
            return 0;
        }
    }
}
