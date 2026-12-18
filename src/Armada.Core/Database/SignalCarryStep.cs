namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Carries stored signals over as events (AG-7.18). Job failures and mission outcomes were written beside an event already,
    /// and heartbeats said nothing, so only progress lines, assignments and what people sent are carried. Running it again
    /// changes nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class SignalCarryStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name => "carry signals over as events";

        /// <inheritdoc />
        public int Revision => 1;

        /// <summary>
        /// The signals that are carried, on the alias s.
        /// </summary>
        internal const string Carried = "s.type IN ('Assignment', 'Progress', 'Mail', 'Nudge')";

        /// <summary>
        /// The id of the event that holds a signal.
        /// </summary>
        internal const string EventId = "'evt_' || s.id";

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync("signals", token).ConfigureAwait(false)) return;
            int carried = await context.ExecuteAsync("INSERT INTO events (id, tenant_id, user_id, event_type, entity_type, entity_id, captain_id, message, created_utc) "
                + "SELECT " + EventId + ", s.tenant_id, s.user_id, CASE s.type WHEN 'Assignment' THEN 'mission.assigned' WHEN 'Progress' THEN 'captain.progress' ELSE 'signal.sent' END, "
                + "'captain', COALESCE(s.to_captain_id, s.from_captain_id), COALESCE(s.to_captain_id, s.from_captain_id), COALESCE(s.payload, ''), s.created_utc "
                + "FROM signals s WHERE " + Carried + " AND NOT EXISTS (SELECT 1 FROM events e WHERE e.id = " + EventId + ")", token).ConfigureAwait(false);
            UpgradeReportDetail done = new UpgradeReportDetail();
            done.Counts.Add(new UpgradeCount("signals carried over as events", carried));
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }
    }
}
