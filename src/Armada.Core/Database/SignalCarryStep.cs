namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Carries stored signals over as events (AG-7.18). Job failures and mission outcomes were written beside an event already,
    /// and heartbeats said nothing, so those are left out. Everything else is carried: progress lines, assignments, launches and
    /// recoveries that failed, escalations, and what people sent. Running it again changes nothing. Stateless and thread safe.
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
        internal const string Carried = "(s.type IN ('Assignment', 'Progress', 'Mail', 'Nudge') "
            + "OR (s.type IN ('Error', 'Completion') AND COALESCE(s.payload, '') NOT LIKE 'Mission failed: %' AND COALESCE(s.payload, '') NOT LIKE 'Landing failed: %' "
            + "AND COALESCE(s.payload, '') NOT LIKE 'Mission cancelled: %' AND COALESCE(s.payload, '') NOT LIKE 'Mission completed: %' AND COALESCE(s.payload, '') NOT LIKE 'Pull request open: %' "
            + "AND COALESCE(s.payload, '') NOT LIKE 'Work produced: %' AND COALESCE(s.payload, '') NOT LIKE '{\"JobId\":%'))";

        /// <summary>
        /// The id of the event that holds a signal.
        /// </summary>
        internal const string EventId = "'evt_' || s.id";

        /// <summary>
        /// The signals that have no event yet, on the alias s.
        /// </summary>
        internal const string Waiting = Carried + " AND NOT EXISTS (SELECT 1 FROM events e WHERE e.id = " + EventId + ")";

        // What Armada wrote as an error is told apart by how its text began.
        private const string _EventType = "CASE WHEN s.type = 'Assignment' AND s.payload LIKE 'Auto-recovery attempt %' THEN 'captain.recovery_attempted' "
            + "WHEN s.type = 'Assignment' THEN 'mission.assigned' WHEN s.type = 'Progress' THEN 'captain.progress' "
            + "WHEN s.type = 'Error' AND s.payload LIKE 'Failed to launch agent: %' THEN 'mission.launch_failed' "
            + "WHEN s.type = 'Error' AND s.payload LIKE 'Mission % failed%' THEN 'mission.failed' "
            + "WHEN s.type = 'Error' AND s.payload LIKE 'Escalation: %' THEN 'escalation.fired' ELSE 'signal.sent' END";

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync("signals", token).ConfigureAwait(false)) return;
            int carried = await context.ExecuteAsync("INSERT INTO events (id, tenant_id, user_id, event_type, entity_type, entity_id, captain_id, message, created_utc) "
                + "SELECT " + EventId + ", s.tenant_id, s.user_id, " + _EventType + ", "
                + "'captain', COALESCE(s.to_captain_id, s.from_captain_id), COALESCE(s.to_captain_id, s.from_captain_id), COALESCE(s.payload, ''), s.created_utc "
                + "FROM signals s WHERE " + Waiting, token).ConfigureAwait(false);
            UpgradeReportDetail done = new UpgradeReportDetail();
            done.Counts.Add(new UpgradeCount("signals carried over as events", carried));
            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }
    }
}
