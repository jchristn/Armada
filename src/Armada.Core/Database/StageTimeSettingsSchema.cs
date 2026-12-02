namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 152 (R17-4.1, R17-4.4, R17-4.5, R17-4.7): stage time settings on pipeline stages, personas and captains;
    /// the stage's copied settings, budget clock and first-response timeout count on missions; the captains a stage was
    /// rerouted away from (<c>mission_captain_exclusions</c>, a relational child table, not a JSON blob); and the time to
    /// first response on each stage outcome. Every new column is nullable or defaulted, so a 1.6.0 database upgrades
    /// with nothing set and behaves as before.
    /// </summary>
    internal static class StageTimeSettingsSchema
    {
        internal const int Version = 152;

        internal const string ExclusionsTable = "mission_captain_exclusions";

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add stage time settings, the stage budget clock, captain exclusions and time to first response";
            string integer = SchemaColumnSql.Integer(provider);
            string shortText = SchemaColumnSql.Text(provider, 64);
            string id = SchemaColumnSql.Text(provider, 256);
            string bigint = provider == DatabaseTypeEnum.Postgresql ? "BIGINT" : "INTEGER";
            string timestamp = provider == DatabaseTypeEnum.Postgresql ? "TIMESTAMP" : "TEXT";
            List<string> statements = new List<string>();
            foreach (string table in new[] { "pipeline_stages", "personas", "captains" })
            {
                statements.Add(SchemaColumnSql.AddColumn(provider, table, "first_response_timeout_ms", integer));
                statements.Add(SchemaColumnSql.AddColumn(provider, table, "stage_budget_minutes", integer));
                statements.Add(SchemaColumnSql.AddColumn(provider, table, "overrun_action", shortText));
            }
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "stage_first_response_timeout_ms", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "stage_budget_minutes", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "stage_overrun_action", shortText));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "stage_elapsed_ms", bigint));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "stage_segment_started_utc", timestamp));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "first_response_timeouts", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "stage_reroutes", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "first_output_utc", timestamp));
            statements.Add(SchemaColumnSql.AddColumn(provider, "stage_outcomes", "first_response_ms", bigint));
            statements.Add("CREATE TABLE IF NOT EXISTS " + ExclusionsTable + " ("
                + "mission_id " + id + " NOT NULL, "
                + "captain_id " + id + " NOT NULL, "
                + "reason " + SchemaColumnSql.Text(provider, 512) + " NULL, "
                + "created_utc " + timestamp + " NOT NULL, "
                + "PRIMARY KEY (mission_id, captain_id));");
            return new SchemaMigration(Version, description, statements.ToArray())
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.TableExists(provider, ExclusionsTable)
            };
        }
    }
}
