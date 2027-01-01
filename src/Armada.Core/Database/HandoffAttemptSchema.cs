namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 137 (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-6.9): the attempt id on handoff artifacts, so the artifact written
    /// at stage completion and the stage outcome recorded after the exit find the same row by attempt instead of comparing
    /// output and diff lengths. Rows stored earlier keep a null attempt id.
    /// </summary>
    internal static class HandoffAttemptSchema
    {
        internal const int Version = 137;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add the attempt id to handoff artifacts";
            string[] statements;
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                    statements = new string[]
                    {
                        "ALTER TABLE handoff_artifacts ADD COLUMN attempt_id TEXT NULL;",
                        "CREATE INDEX IF NOT EXISTS idx_handoff_artifacts_mission_attempt ON handoff_artifacts(mission_id, attempt_id);"
                    };
                    break;
                case DatabaseTypeEnum.Postgresql:
                    statements = new string[]
                    {
                        "ALTER TABLE handoff_artifacts ADD COLUMN IF NOT EXISTS attempt_id TEXT NULL;",
                        "CREATE INDEX IF NOT EXISTS idx_handoff_artifacts_mission_attempt ON handoff_artifacts(mission_id, attempt_id);"
                    };
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }

            return new SchemaMigration(Version, description, statements) { AlreadyAppliedCheckSql = AlreadyAppliedCheck(provider) };
        }

        private static string AlreadyAppliedCheck(DatabaseTypeEnum provider)
        {
            if (provider == DatabaseTypeEnum.Sqlite)
                return "SELECT COUNT(*) FROM pragma_table_info('handoff_artifacts') WHERE name = 'attempt_id'";
            string schema = "table_schema = current_schema()";
            return "SELECT COUNT(*) FROM information_schema.columns WHERE table_name = 'handoff_artifacts' AND column_name = 'attempt_id' AND " + schema;
        }
    }
}
