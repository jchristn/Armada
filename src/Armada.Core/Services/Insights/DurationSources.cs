namespace Armada.Core.Services.Insights
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// The durations that Insights states as a median and a 90th percentile.
    /// </summary>
    internal static class DurationSources
    {
        internal static DurationSource AttentionWait(bool sqlite)
        {
            return new DurationSource(Attention("x.counts_as_attention = 1 AND x.waited_ms IS NOT NULL"), "x.waited_ms") { Split = "x.item_kind" };
        }

        internal static DurationSource AttentionHandling(bool sqlite)
        {
            return new DurationSource(Attention("x.counts_as_attention = 1 AND x.open_ms IS NOT NULL"), "x.open_ms") { Split = "x.item_kind" };
        }

        internal static DurationSource Disposition(bool sqlite)
        {
            return new DurationSource(new RollupSource("", "findings x", "x.disposed_utc") { Executive = null, Employee = "x.addressee_employee_id", Vessel = "x.vessel_id" }, RollupSources.Milliseconds(sqlite, "x.created_utc", "x.disposed_utc")) { Split = "x.disposition", Kept = InsightRowsEnum.Findings };
        }

        internal static DurationSource EscalationAnswer(bool sqlite)
        {
            return new DurationSource(new RollupSource("", "escalations x LEFT JOIN missions m ON m.id = x.mission_id", "x.answered_utc") { Duty = "x.duty", Captain = "m.captain_id", Login = "x.login_id", Vessel = "m.vessel_id", Revision = "x.revision_id" },
                RollupSources.Milliseconds(sqlite, "x.created_utc", "x.answered_utc")) { Split = "x.level", Kept = InsightRowsEnum.Messages };
        }

        internal static DurationSource WakeLag(bool sqlite)
        {
            return new DurationSource(new RollupSource("", "wakes x", "x.ended_utc") { Duty = "x.duty", Login = "x.login_id", Revision = "x.revision_id", Where = "x.started_utc IS NOT NULL" }, RollupSources.Milliseconds(sqlite, "x.due_utc", "x.started_utc")) { Split = "x.source", Kept = InsightRowsEnum.Wakes };
        }

        internal static DurationSource RemoteLatency(bool sqlite)
        {
            return new DurationSource(new RollupSource("", "agent_tasks x", "x.completed_utc") { Duty = "x.duty", Login = "x.login_id", Vessel = "x.vessel_id", Revision = "x.revision_id", Where = "(x.caller_kind = 'Peer' OR x.remote_task_id IS NOT NULL)" },
                RollupSources.Milliseconds(sqlite, "x.created_utc", "x.completed_utc")) { Split = "CASE WHEN x.remote_task_id IS NULL THEN 'Inbound' ELSE 'Outbound' END" };
        }

        internal static DurationSource ObjectiveLead(bool sqlite)
        {
            return new DurationSource(new RollupSource("", "objectives x LEFT JOIN lineages l ON l.id = x.lineage_id", "x.completed_utc") { Executive = null, Employee = "l.root_employee_id" }, RollupSources.Milliseconds(sqlite, "x.created_utc", "x.completed_utc"));
        }

        internal static DurationSource ReleaseLead(bool sqlite)
        {
            return new DurationSource(new RollupSource("", "release_runs x", "x.completed_utc") { Executive = null, Vessel = "x.vessel_id", Where = "x.dry_run = 0 AND x.state = 'Completed'" }, RollupSources.Milliseconds(sqlite, "x.created_utc", "x.completed_utc")) { Split = "x.vessel_id" };
        }

        // From a change that landed to the first release of its repository that started after it and went live.
        internal static DurationSource LandedToReleased(bool sqlite)
        {
            string landed = String.Format(CultureInfo.InvariantCulture, RollupSources.LandedWhere, RollupSources.No(sqlite));
            return new DurationSource(new RollupSource("", RollupSources.LandedChange + " JOIN release_runs q ON q.vessel_id = f.vessel_id", "q.completed_utc")
            {
                Tenant = "q.tenant_id", Duty = "x.duty", Captain = "x.captain_id", Vessel = "x.vessel_id", Revision = "x.revision_id",
                Where = landed + " AND q.dry_run = 0 AND q.state = 'Completed' AND f.completed_utc <= q.created_utc AND NOT EXISTS (SELECT 1 FROM release_runs p WHERE p.vessel_id = q.vessel_id AND p.state = 'Completed' AND p.dry_run = 0 AND p.created_utc < q.created_utc AND f.completed_utc <= p.created_utc)"
            }, RollupSources.Milliseconds(sqlite, "f.completed_utc", "q.completed_utc")) { Kept = InsightRowsEnum.Work };
        }

        private static RollupSource Attention(string where)
        {
            return new RollupSource("", "attention_events x LEFT JOIN missions m ON m.id = x.mission_id", "x.created_utc") { Duty = "m.duty", Captain = "m.captain_id", Vessel = "m.vessel_id", Where = where };
        }
    }
}
