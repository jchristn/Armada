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
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List what employees did through Armada's tools.
    /// </summary>
    [Description("List what employees did, with the authority or approval behind each act")]
    public class AuditAgentsCommand : EmployeeCommandBase<AuditAgentsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AuditAgentsSettings settings, CancellationToken cancellationToken)
        {
            AgentActDecisionEnum decision = AgentActDecisionEnum.Allowed;
            if (!String.IsNullOrWhiteSpace(settings.Decision) && (!Enum.TryParse(settings.Decision.Trim(), true, out decision) || !Enum.IsDefined(decision)))
                throw new ArgumentException("Unknown --decision " + settings.Decision + ". Use one of: " + String.Join(", ", Enum.GetNames<AgentActDecisionEnum>()) + ".");
            if (settings.Hours.HasValue && settings.Hours.Value < 1) throw new ArgumentException("--hours must be 1 or more.");
            AgentActQuery query = new AgentActQuery
            {
                EmployeeId = String.IsNullOrWhiteSpace(settings.Employee) ? null : (await ReadEmployeeAsync(settings.Employee).ConfigureAwait(false))?.Id,
                LineageId = settings.Lineage,
                MissionId = settings.Mission,
                Tool = settings.Tool,
                Decision = String.IsNullOrWhiteSpace(settings.Decision) ? null : decision,
                CreatedAfter = settings.Hours.HasValue ? DateTime.UtcNow.AddHours(-settings.Hours.Value) : null,
                IncludeReads = settings.Reads,
                MaxResults = settings.MaxResults,
                Skip = settings.Skip,
                ContinuationToken = settings.ContinuationToken
            };
            EnumerationResult<AgentAct>? page = await PostAsync<EnumerationResult<AgentAct>>("/api/v1/audit/agents/enumerate", query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No acts.[/]");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Agent acts (" + page.TotalRecords + ")", null);
            foreach (string column in new[] { "Time (UTC)", "Employee", "Tool", "Decision", "Result", "Behind it", "Lineage" }) table.AddColumn(column);
            foreach (AgentAct act in page.Objects)
                table.AddRow(act.CreatedUtc.ToString("yyyy-MM-dd HH:mm"), Markup.Escape(act.EmployeeId ?? act.PeerId ?? "-"), Markup.Escape(act.Tool), act.Decision.ToString(),
                    act.Result + (act.ErrorCode == null ? "" : " " + Markup.Escape(act.ErrorCode)), Markup.Escape(act.ProposalId ?? act.AuthorityItemId ?? "-"), Markup.Escape(act.LineageId ?? "-"));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
