namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 138 (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-6.2): the stage_submissions table, which keeps the plans, verdicts and
    /// results captains submit through the submit tools, one row per accepted submission, keyed by mission and attempt.
    /// </summary>
    internal static class StageSubmissionTableSchema
    {
        internal const int Version = 138;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add stage_submissions for plans, verdicts and results submitted through the submit tools";
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                    return new SchemaMigration(Version, description,
                        "CREATE TABLE IF NOT EXISTS stage_submissions (id TEXT PRIMARY KEY, tenant_id TEXT NULL, mission_id TEXT NOT NULL, attempt_id TEXT NOT NULL, persona TEXT NOT NULL, kind TEXT NOT NULL, source TEXT NOT NULL, payload_json TEXT NOT NULL, created_utc TEXT NOT NULL);",
                        "CREATE INDEX IF NOT EXISTS idx_stage_submissions_mission_attempt ON stage_submissions(mission_id, attempt_id);");
                case DatabaseTypeEnum.Postgresql:
                    return new SchemaMigration(Version, description,
                        "CREATE TABLE IF NOT EXISTS stage_submissions (id TEXT PRIMARY KEY, tenant_id TEXT NULL, mission_id TEXT NOT NULL, attempt_id TEXT NOT NULL, persona TEXT NOT NULL, kind TEXT NOT NULL, source TEXT NOT NULL, payload_json TEXT NOT NULL, created_utc TIMESTAMP NOT NULL);",
                        "CREATE INDEX IF NOT EXISTS idx_stage_submissions_mission_attempt ON stage_submissions(mission_id, attempt_id);");
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }
        }
    }
}
