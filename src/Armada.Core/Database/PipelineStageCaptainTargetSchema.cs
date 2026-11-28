namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 148 (MULTIPLE_HARNESS_LOGINS_PLAN.md ML-5.5): the pipeline_stage_captain_targets child table, one
    /// optional captain target per pipeline stage (kind, captain_id, login_id, runtime, model, strategy, strict_match). A stage
    /// with no row has no target and routes by its persona, exactly as in 1.5.0.
    /// </summary>
    internal static class PipelineStageCaptainTargetSchema
    {
        internal const int Version = 148;

        internal const string Table = "pipeline_stage_captain_targets";

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add the pipeline stage captain target child table";
            string statement;
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                case DatabaseTypeEnum.Postgresql:
                    statement = Create("CREATE TABLE IF NOT EXISTS", "TEXT", "TEXT", "TEXT", "INTEGER");
                    break;
                case DatabaseTypeEnum.SqlServer:
                    statement = "IF OBJECT_ID('" + Table + "', 'U') IS NULL " + Create("CREATE TABLE", "NVARCHAR(450)", "NVARCHAR(64)", "NVARCHAR(1024)", "INT");
                    break;
                case DatabaseTypeEnum.Mysql:
                    statement = Create("CREATE TABLE IF NOT EXISTS", "VARCHAR(450)", "VARCHAR(64)", "VARCHAR(1024)", "INT");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }

            return new SchemaMigration(Version, description, new string[] { statement })
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.TableExists(provider, Table)
            };
        }

        private static string Create(string create, string idType, string enumType, string matchType, string intType)
        {
            return create + " " + Table + " ("
                + "stage_id " + idType + " NOT NULL PRIMARY KEY, "
                + "pipeline_id " + idType + " NOT NULL, "
                + "kind " + enumType + " NOT NULL, "
                + "captain_id " + matchType + " NULL, "
                + "login_id " + matchType + " NULL, "
                + "runtime " + enumType + " NULL, "
                + "model " + matchType + " NULL, "
                + "strategy " + enumType + " NULL, "
                + "strict_match " + intType + " NOT NULL DEFAULT 0, "
                + "FOREIGN KEY (stage_id) REFERENCES pipeline_stages(id) ON DELETE CASCADE);";
        }
    }
}
