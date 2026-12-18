namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The data step of migration 205 (AG-2.14): reports the conversations whose auto-approve was on and tells their owners, and
    /// closes every open proposal whose tool 2.0 no longer has. A second run writes no second notice. Stateless and thread
    /// safe.
    /// </summary>
    internal sealed class ActInsideLimitsStep : ISchemaDataStep
    {
        internal const string NoticeEvent = "conversation.auto_approve_removed";

        internal const string GoneReason = "Armada no longer has this tool. Ask the executive again.";

        /// <inheritdoc />
        public string Name => "report conversations with auto-approve and close proposals whose tool is gone";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            DateTime now = DateTime.UtcNow;
            ConversationAutoApprovePlan plan = await ConversationAutoApprovePlan.ReadAsync(context, token).ConfigureAwait(false);
            foreach (ArmadaEvent notice in plan.Notices)
            {
                await context.ExecuteAsync("INSERT INTO events (id, tenant_id, user_id, event_type, entity_type, entity_id, message, created_utc) "
                    + "SELECT @id, @tenant_id, @user_id, @event_type, @entity_type, @entity_id, @message, @now "
                    + "WHERE NOT EXISTS (SELECT 1 FROM events WHERE event_type = @event_type AND entity_id = @entity_id)", command =>
                {
                    SchemaStepContext.Add(command, "@id", notice.Id);
                    SchemaStepContext.Add(command, "@tenant_id", notice.TenantId);
                    SchemaStepContext.Add(command, "@user_id", notice.UserId);
                    SchemaStepContext.Add(command, "@event_type", notice.EventType);
                    SchemaStepContext.Add(command, "@entity_type", notice.EntityType);
                    SchemaStepContext.Add(command, "@entity_id", notice.EntityId);
                    SchemaStepContext.Add(command, "@message", notice.Message);
                    context.AddDate(command, "@now", now);
                }, token).ConfigureAwait(false);
            }

            HashSet<string> tools = new HashSet<string>(McpToolAuthorizationRegistry.GetDeclaredTools(), StringComparer.Ordinal);
            List<string> named = await context.ReadColumnAsync("SELECT DISTINCT tool_name FROM proposals WHERE status = 'Pending'", token).ConfigureAwait(false);
            long closed = 0;
            foreach (string tool in named.Where(t => !tools.Contains(t)))
            {
                closed += await context.ExecuteAsync("UPDATE proposals SET status = @status, decision_reason = @reason, decided_utc = @now, last_update_utc = @now WHERE status = 'Pending' AND tool_name = @tool", command =>
                {
                    SchemaStepContext.Add(command, "@status", ProposalStatusEnum.Stale.ToString());
                    SchemaStepContext.Add(command, "@reason", GoneReason);
                    SchemaStepContext.Add(command, "@tool", tool);
                    context.AddDate(command, "@now", now);
                }, token).ConfigureAwait(false);
            }

            UpgradeReportDetail done = new UpgradeReportDetail { Findings = plan.Findings };
            done.Counts.Add(new UpgradeCount("open proposals closed because their tool is gone", closed));

            // The check before the upgrade does not see this column: its table had another name then.
            if (await context.ColumnExistsAsync("conversations", "auto_approve", token).ConfigureAwait(false)) done.Dropped.Add("column conversations.auto_approve");
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }
    }
}
