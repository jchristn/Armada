namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The conversations whose auto-approve was on, and what the upgrade tells their owners (AG-2.14). The switch is not
    /// converted: an authority says the same thing exactly. The upgrade step and the upgrade check share it. Building it only
    /// reads. Read-only after it is built.
    /// </summary>
    internal sealed class ConversationAutoApprovePlan
    {
        /// <summary>
        /// One line for each conversation.
        /// </summary>
        internal List<UpgradeFinding> Findings { get; } = new List<UpgradeFinding>();

        /// <summary>
        /// The notice for the owner of each conversation.
        /// </summary>
        internal List<ArmadaEvent> Notices { get; } = new List<ArmadaEvent>();

        private ConversationAutoApprovePlan()
        {
        }

        /// <summary>
        /// Build the plan from a database of 1.x or 2.0.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan; empty when no switch was on.</returns>
        /// <exception cref="ArgumentNullException">The context is missing.</exception>
        internal static async Task<ConversationAutoApprovePlan> ReadAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ConversationAutoApprovePlan plan = new ConversationAutoApprovePlan();
            foreach (string table in new[] { "conversations", "ask_threads" })
            {
                if (!await context.ColumnExistsAsync(table, "auto_approve", token).ConfigureAwait(false)) continue;
                await context.QueryAsync("SELECT id, tenant_id, user_id, title, auto_approve FROM " + table + " ORDER BY created_utc, id", reader =>
                {
                    if (BlackBoxSqlDialect.ReadBool(reader.GetValue(4), false)) plan.Add(reader.GetString(0), Text(reader.GetValue(1)), Text(reader.GetValue(2)), Text(reader.GetValue(3)) ?? reader.GetString(0));
                    return true;
                }, token).ConfigureAwait(false);
            }

            return plan;
        }

        private static string? Text(object value)
        {
            return BlackBoxSqlDialect.ReadString(value);
        }

        private void Add(string id, string? tenantId, string? userId, string title)
        {
            const string text = "Auto-approve was on. It is gone, so the executive now asks before it acts. To let it act without asking again, grant it an authority: "
                + "Dispatch on any vessel reaches what dispatching under auto-approve did, and a narrower grant is safer.";
            Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.AutoApprove, UpgradeFindingSeverityEnum.Warning, "conversation " + title, text));
            Notices.Add(new ArmadaEvent(ActInsideLimitsStep.NoticeEvent, "Conversation \"" + title + "\": " + text) { TenantId = tenantId, UserId = userId, EntityType = "conversation", EntityId = id });
        }
    }
}
