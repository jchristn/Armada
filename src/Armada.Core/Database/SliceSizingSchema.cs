namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 153 (R17-5.1, R17-5.2, R17-5.4): the slice cap on pipelines and the voyage's copy of it
    /// (<c>max_architect_slices</c>), and what the size probe measured for each Architect mission
    /// (<c>mission_size_probes</c>, one row per Architect mission), and the size of the instructions each stage was last
    /// launched with (R17-5.6, <c>missions.prompt_chars</c> and <c>prompt_tokens</c>). Every new column is nullable, so a
    /// 1.6.0 database upgrades with no cap set and the probe's recommendation applies to new voyages only.
    /// </summary>
    internal static class SliceSizingSchema
    {
        internal const int Version = 153;

        internal const string ProbesTable = "mission_size_probes";

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add the Architect slice cap, the size probe and the stage prompt size";
            string integer = SchemaColumnSql.Integer(provider);
            string shortText = SchemaColumnSql.Text(provider, 64);
            string id = SchemaColumnSql.Text(provider, 256);
            string bigint = provider == DatabaseTypeEnum.Postgresql ? "BIGINT" : "INTEGER";
            string timestamp = provider == DatabaseTypeEnum.Postgresql ? "TIMESTAMP" : "TEXT";
            List<string> statements = new List<string>();
            statements.Add(SchemaColumnSql.AddColumn(provider, "pipelines", "max_architect_slices", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "voyages", "max_architect_slices", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "prompt_chars", integer));
            statements.Add(SchemaColumnSql.AddColumn(provider, "missions", "prompt_tokens", bigint));
            statements.Add("CREATE TABLE IF NOT EXISTS " + ProbesTable + " ("
                + "mission_id " + id + " NOT NULL PRIMARY KEY, "
                + "size_class " + shortText + " NOT NULL, "
                + "recommended_cap " + integer + " NOT NULL, "
                + "slice_cap " + integer + " NULL, "
                + "cap_source " + shortText + " NOT NULL, "
                + "named_files " + integer + " NOT NULL, "
                + "new_files " + integer + " NOT NULL, "
                + "covered_lines " + integer + " NOT NULL, "
                + "repository_files " + integer + " NOT NULL, "
                + "recent_diff_lines " + integer + " NULL, "
                + "recent_diff_samples " + integer + " NOT NULL, "
                + "evidence " + SchemaColumnSql.Text(provider, 4000) + " NULL, "
                + "probe_ms " + bigint + " NOT NULL, "
                + "cap_bounces " + integer + " NOT NULL, "
                + "created_utc " + timestamp + " NOT NULL);");
            return new SchemaMigration(Version, description, statements.ToArray())
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.TableExists(provider, ProbesTable)
            };
        }
    }
}
