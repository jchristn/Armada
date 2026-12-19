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
    /// Explain the guards for an employee or a lineage.
    /// </summary>
    [Description("Which limits apply, how much is used, and what happens at the limit")]
    public class GuardExplainCommand : BaseCommand<GuardExplainSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, GuardExplainSettings settings, CancellationToken cancellationToken)
        {
            string query = GuardText.Query(new KeyValuePair<string, string?>("guard", settings.Guard), new KeyValuePair<string, string?>("employeeId", settings.Employee),
                new KeyValuePair<string, string?>("lineageId", settings.Lineage));
            GuardsInForce? guards = await GetAsync<GuardsInForce>("/api/v1/guards/effective" + query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(guards);
                return guards == null ? 1 : 0;
            }

            if (guards == null) return 1;
            foreach (GuardExplanation guard in guards.Guards)
            {
                AnsiConsole.MarkupLine("[bold]" + guard.Guard + "[/] counts " + Markup.Escape(guard.Counts) + ".");
                foreach (GuardLimitInForce limit in guard.Limits)
                    AnsiConsole.MarkupLine("  " + Markup.Escape(limit.Setting) + ": " + GuardText.Limit(limit) + (limit.Used.HasValue ? ", " + limit.Used + " used" : "") + " (from " + GuardText.Source(limit) + ")");
                AnsiConsole.MarkupLine("  At the limit: " + What(guard.Action) + (guard.Escalates ? ", and the manager is told" : "") + ". " + Markup.Escape(guard.Advice));
            }

            return 0;
        }

        private static string What(GuardActionEnum action)
        {
            switch (action)
            {
                case GuardActionEnum.Refuse: return "the act is refused";
                case GuardActionEnum.FreezeLineage: return "the lineage is frozen";
                case GuardActionEnum.FreezeOrganization: return "the whole organization is frozen";
                case GuardActionEnum.RequestApproval: return "a person is asked";
                case GuardActionEnum.Skip: return "the wake is skipped";
                case GuardActionEnum.Stop: return "the act is stopped";
                case GuardActionEnum.FreezeThread: return "the thread is frozen";
                case GuardActionEnum.CloseThread: return "the thread is closed";
                case GuardActionEnum.ReturnOpen: return "the escalation that is open is returned";
                case GuardActionEnum.FreezeScope: return "the scope is frozen";
                default: return "it moves to the next manager";
            }
        }
    }
}
