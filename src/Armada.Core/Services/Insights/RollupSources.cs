namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// Every measure the daily rollups keep and the rows it is counted from. A measure is always computed from stored rows,
    /// never from a metric, so a number can be opened into the rows behind it.
    /// </summary>
    internal static class RollupSources
    {
        // The rows of one finished stage belong to the reviewed attempt: the last one that ended before the review.
        private const string _ReviewedAttempt = "stage_outcomes j JOIN stage_outcomes x ON x.id = (SELECT r.id FROM stage_outcomes r WHERE r.mission_id = j.reviewed_mission_id AND r.created_utc <= j.created_utc AND r.id <> j.id ORDER BY r.attempt DESC, r.id DESC LIMIT 1)";

        // A task that crossed the boundary of the tenant: from a peer, or to a remote agent.
        internal const string RemoteTask = "(x.caller_kind = 'Peer' OR x.remote_task_id IS NOT NULL)";

        // Only the first review of a work item says whether it passed with no rework.
        private const string _FirstVerdict = "j.is_evaluation = {0} AND COALESCE(j.judge_verdict, '') NOT IN ('', 'None') AND NOT EXISTS (SELECT 1 FROM stage_outcomes e WHERE e.reviewed_mission_id = j.reviewed_mission_id AND COALESCE(e.judge_verdict, '') NOT IN ('', 'None') AND (e.created_utc < j.created_utc OR (e.created_utc = j.created_utc AND e.id < j.id)))";

        // The last stage of a branch lands it, and the change belongs to the first stage that committed something.
        internal const string LandedChange = "missions f JOIN missions x ON x.id = COALESCE((SELECT b.id FROM missions b WHERE b.vessel_id = f.vessel_id AND b.branch_name = f.branch_name AND b.commit_hash IS NOT NULL AND (b.start_commit IS NULL OR b.commit_hash <> b.start_commit) ORDER BY b.created_utc, b.id LIMIT 1), f.id)";

        internal const string LandedWhere = "f.status = 'Complete' AND f.is_evaluation = {0} AND f.vessel_id IS NOT NULL AND f.branch_name IS NOT NULL AND (f.workspace_kind IS NULL OR f.workspace_kind = 'Dock') AND x.commit_hash IS NOT NULL AND (x.start_commit IS NULL OR x.commit_hash <> x.start_commit) "
            + "AND NOT EXISTS (SELECT 1 FROM missions n WHERE n.depends_on_mission_id = f.id AND n.branch_name = f.branch_name) AND NOT EXISTS (SELECT 1 FROM events v WHERE v.entity_type = 'mission' AND v.entity_id = f.id AND v.event_type = '" + WorkspaceEvents.FinishedWithoutLanding + "')";

        /// <summary>
        /// The sources, in the dialect of a provider.
        /// </summary>
        /// <param name="sqlite">True for SQLite, false for PostgreSQL.</param>
        /// <returns>The sources.</returns>
        internal static IReadOnlyList<RollupSource> All(bool sqlite)
        {
            string no = No(sqlite);
            return new List<RollupSource>
            {
                Work(InsightMeasures.MissionsFinished, "missions x", "x.completed_utc", "x.status", "COUNT(*)", "x.is_evaluation = " + no + " AND x.status IN ('Complete','Failed','Cancelled','LandingFailed')", false),
                Work(InsightMeasures.MissionsVerified, _ReviewedAttempt, "j.created_utc", "CASE WHEN UPPER(j.judge_verdict) = 'PASS' THEN 'FirstPass' ELSE 'Rework' END", "COUNT(*)", String.Format(CultureInfo.InvariantCulture, _FirstVerdict, no), true, "j.tenant_id"),
                Work(InsightMeasures.ReworkItems, "missions x", "x.completed_utc", "CASE WHEN x.rework_round = 0 THEN 'None' WHEN x.rework_round >= @limit THEN 'AtLimit' ELSE 'Below' END", "COUNT(*)", Reviewed(no), false),
                Work(InsightMeasures.ReworkRounds, "missions x", "x.completed_utc", null, "SUM(x.rework_round)", Reviewed(no), false),
                Work(InsightMeasures.Landed, LandedChange, "f.completed_utc", null, "COUNT(*)", String.Format(CultureInfo.InvariantCulture, LandedWhere, no), false, "f.tenant_id"),
                new RollupSource(InsightMeasures.Releases, "release_runs x", "x.completed_utc") { Executive = null, Vessel = "x.vessel_id", Breakdown = "x.state", Where = "x.dry_run = 0 AND x.state IN ('Completed','Failed','Cancelled')" },
                new RollupSource(InsightMeasures.Dependents, "propagation_targets t JOIN propagations x ON x.id = t.propagation_id", "t.created_utc") { Vessel = "t.vessel_id", Breakdown = "t.state" },
                new RollupSource(InsightMeasures.Objectives, "objectives x LEFT JOIN lineages l ON l.id = x.lineage_id", "x.completed_utc") { Executive = null, Employee = "l.root_employee_id" },
                Finding(InsightMeasures.FindingsRaised, "x.author_employee_id", "CASE WHEN x.upheld = 1 THEN 'Upheld' WHEN x.upheld = 0 THEN 'NotUpheld' ELSE 'Unsettled' END", null),
                Finding(InsightMeasures.FindingsReceived, "x.addressee_employee_id", "COALESCE(x.disposition, 'Open')", "x.addressee_employee_id IS NOT NULL"),
                Finding(InsightMeasures.FindingsUpheld, "x.addressee_employee_id", null, "x.addressee_employee_id IS NOT NULL AND x.upheld = 1"),
                Finding(InsightMeasures.FindingsDisputed, "x.author_employee_id", null, "EXISTS (SELECT 1 FROM finding_events e WHERE e.finding_id = x.id AND e.act = 'Reopened')"),
                Battery(InsightMeasures.DefectsSeeded, "SUM(x.seeded_count)"),
                Battery(InsightMeasures.DefectsDetected, "SUM(x.detected_count)"),
                new RollupSource(InsightMeasures.Escalations, "escalations x LEFT JOIN missions m ON m.id = x.mission_id", "x.created_utc") { Duty = "x.duty", Captain = "m.captain_id", Vessel = "m.vessel_id", Login = "x.login_id", Revision = "x.revision_id", Breakdown = "x.level" },
                new RollupSource(InsightMeasures.GuardTrips, "guard_events x", "x.created_utc") { Executive = null, Breakdown = "x.guard" },
                new RollupSource(InsightMeasures.LineagesFrozen, "freezes x JOIN lineages l ON l.id = x.scope_id", "x.created_utc") { Executive = null, Employee = "l.root_employee_id", Breakdown = "x.guard", Where = "x.scope_kind = 'Lineage' AND x.placed_by_kind = 'Guard'" },
                new RollupSource(InsightMeasures.GuardReleases, "freezes x LEFT JOIN lineages l ON l.id = x.scope_id AND x.scope_kind = 'Lineage'", "x.released_utc")
                {
                    Executive = null, Employee = "l.root_employee_id", Where = "x.placed_by_kind = 'Guard'",
                    Breakdown = "CASE WHEN EXISTS (SELECT 1 FROM guard_limits g WHERE g.scope_id IN (x.scope_id, l.root_lineage_id) AND g.set_utc >= x.released_utc) OR (l.closed_by_user_id IS NOT NULL AND l.closed_utc >= x.released_utc) THEN 'Changed' ELSE 'Unchanged' END"
                },
                new RollupSource(InsightMeasures.Wakes, "wakes x", "x.ended_utc") { Duty = "x.duty", Login = "x.login_id", Revision = "x.revision_id", Breakdown = "COALESCE(x.outcome, 'Unreported')" },
                new RollupSource(InsightMeasures.SlicesPlanned, "plan_slices x", "x.created_utc") { Duty = "x.duty", Login = "x.login_id", Revision = "x.revision_id", Breakdown = "COALESCE(x.fit_result, 'NotEstimated')" },
                new RollupSource(InsightMeasures.SlicesLowerTier, "plan_slices x JOIN missions m ON m.id = x.mission_id", "x.created_utc")
                {
                    Duty = "x.duty", Login = "x.login_id", Vessel = "m.vessel_id", Revision = "x.revision_id", Where = "x.tier IN ('Economy','Standard') AND m.status IN ('Complete','Failed','Cancelled','LandingFailed')",
                    Breakdown = "x.tier || ':' || CASE WHEN COALESCE(m.tier_up_count, 0) > 0 THEN 'TieredUp' WHEN m.status <> 'Complete' THEN 'Failed' WHEN m.rework_round > 0 THEN 'Reworked' ELSE 'FirstPass' END"
                },
                Work(InsightMeasures.SeatMs, "stage_outcomes x", "x.ended_utc", "'Stage'", "SUM(x.duration_ms)", null, true),
                new RollupSource(InsightMeasures.SeatMs, "turns x", "x.ended_utc") { Executive = null, Captain = "x.captain_id", Revision = "x.revision_id", Breakdown = "'Turn'", Amount = "SUM(" + Milliseconds(sqlite, "x.started_utc", "x.ended_utc") + ")", Where = "x.started_utc IS NOT NULL" },
                new RollupSource(InsightMeasures.WaitMs, "mission_wait_intervals w JOIN missions x ON x.id = w.mission_id", "w.ended_utc")
                {
                    Tenant = "w.tenant_id", Duty = "x.duty", Captain = "x.captain_id", Vessel = "x.vessel_id", Revision = "x.revision_id", Breakdown = "w.gate", Amount = "SUM(" + Milliseconds(sqlite, "w.started_utc", "w.ended_utc") + ")"
                },
                new RollupSource(InsightMeasures.Attention, "attention_events x LEFT JOIN missions m ON m.id = x.mission_id", "x.created_utc") { Duty = "m.duty", Captain = "m.captain_id", Vessel = "m.vessel_id", Breakdown = "x.item_kind", Where = "x.counts_as_attention = 1" },
                new RollupSource(InsightMeasures.HarnessApprovals, "attention_events x LEFT JOIN missions m ON m.id = x.mission_id", "x.created_utc") { Duty = "m.duty", Captain = "m.captain_id", Vessel = "m.vessel_id", Breakdown = "x.item_kind", Where = "x.counts_as_attention = 0" },
                new RollupSource(InsightMeasures.Consults, "consults x", "x.created_utc") { Duty = "x.duty", Login = "x.login_id", Revision = "x.revision_id", Breakdown = "x.state" },
                new RollupSource(InsightMeasures.Messages, "agent_messages x", "x.created_utc") { Duty = "x.duty", Login = "x.login_id", Revision = "x.revision_id" },
                new RollupSource(InsightMeasures.RemoteTasks, "agent_tasks x", "x.created_utc") { Duty = "x.duty", Login = "x.login_id", Vessel = "x.vessel_id", Revision = "x.revision_id", Breakdown = "CASE WHEN x.remote_task_id IS NULL THEN 'Inbound:' ELSE 'Outbound:' END || x.state", Where = RemoteTask },
                new RollupSource(InsightMeasures.Retunes, "employee_revisions x", "x.created_utc") { Executive = null, Revision = "x.id", Breakdown = "x.origin", Where = "x.revision_number > 1" },
                new RollupSource(InsightMeasures.Trials, "retune_trials x", "x.finished_utc") { Revision = "x.revision_id", Breakdown = "COALESCE(x.outcome, 'Inconclusive')" },
                new RollupSource(InsightMeasures.PublishIntents, "publish_intents x", "x.created_utc") { Executive = null, Vessel = "x.vessel_id", Breakdown = "x.state" },
                new RollupSource(InsightMeasures.OutwardPosts, "outward_posts x", "x.created_utc") { Vessel = "x.vessel_id", Revision = "x.revision_id", Breakdown = "x.kind" },
                new RollupSource(InsightMeasures.LineagesClosed, "lineage_summaries x", "x.closed_utc") { Employee = "x.root_employee_id", Breakdown = "CASE WHEN x.acts_beyond_release = 0 THEN 'Autonomous:' ELSE 'Attended:' END || x.root_kind", Where = "x.is_root = 1" }
            };
        }

        /// <summary>
        /// Milliseconds from one time to a later one.
        /// </summary>
        /// <param name="sqlite">True for SQLite, false for PostgreSQL.</param>
        /// <param name="start">Earlier column.</param>
        /// <param name="end">Later column.</param>
        /// <returns>SQL of a whole number, never negative.</returns>
        internal static string Milliseconds(bool sqlite, string start, string end)
        {
            string span = sqlite ? "(julianday(" + end + ") - julianday(" + start + ")) * 86400000.0" : "EXTRACT(EPOCH FROM (" + end + " - " + start + ")) * 1000";
            return "CASE WHEN " + end + " < " + start + " THEN 0 ELSE CAST(ROUND(" + span + ") AS BIGINT) END";
        }

        /// <summary>
        /// The executive a row names, "unattributed" when it was written before attribution, or null.
        /// </summary>
        /// <param name="prefix">Prefix of the columns.</param>
        /// <returns>SQL.</returns>
        internal static string AttributedExecutive(string prefix)
        {
            return "CASE WHEN " + prefix + "executive_id IS NULL AND " + prefix + "employee_id IS NULL AND COALESCE(" + prefix + "trigger_kind, 'Unattributed') = 'Unattributed' THEN '" + InsightScopes.Unattributed + "' ELSE " + prefix + "executive_id END";
        }

        // False in a boolean column.
        internal static string No(bool sqlite)
        {
            return sqlite ? "0" : "FALSE";
        }

        private static string Reviewed(string no)
        {
            return "x.is_evaluation = " + no + " AND x.status IN ('Complete','Failed','Cancelled','LandingFailed') AND EXISTS (SELECT 1 FROM stage_outcomes j WHERE j.reviewed_mission_id = x.id AND COALESCE(j.judge_verdict, '') NOT IN ('', 'None'))";
        }

        private static RollupSource Work(string measure, string from, string time, string? breakdown, string amount, string? where, bool login, string tenant = "x.tenant_id")
        {
            return new RollupSource(measure, from, time)
            {
                Executive = AttributedExecutive("x."), Tenant = tenant, Duty = "x.duty", Captain = "x.captain_id", Login = login ? "x.login_id" : null, Vessel = "x.vessel_id", Revision = "x.revision_id", Breakdown = breakdown, Amount = amount, Where = where
            };
        }

        private static RollupSource Finding(string measure, string employee, string? breakdown, string? where)
        {
            return new RollupSource(measure, "findings x", "x.created_utc") { Executive = null, Employee = employee, Vessel = "x.vessel_id", Breakdown = breakdown, Where = where };
        }

        private static RollupSource Battery(string measure, string amount)
        {
            return new RollupSource(measure, "review_detections x", "x.created_utc") { Executive = null, Duty = "x.duty", Captain = "x.captain_id", Revision = "x.revision_id", Amount = amount, Where = "x.reviewed = 1" };
        }
    }
}
