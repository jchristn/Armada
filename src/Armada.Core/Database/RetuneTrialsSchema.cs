namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 213 (2.0.0, AG-3.7): retune_trials, one row per trial or shadow run of a draft revision, with its counts, its
    /// outcome and the attribution columns of AG-2.26 that apply to it.
    /// </summary>
    internal static class RetuneTrialsSchema
    {
        internal const int Version = 213;

        internal const string Table = "retune_trials";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add retune trials and shadow runs")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("outcome", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revision_number", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("baseline_revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("origin", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("share_percent", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "20"),
                new SchemaColumn("window_missions", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "10"),
                new SchemaColumn("deadline_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("source_missions_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("pack_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("candidate_runs", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("candidate_passed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("baseline_runs", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("baseline_passed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("summary", SchemaColumnTypeEnum.Text),
                new SchemaColumn("started_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("started_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("stopped_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("stopped_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("finished_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_retune_trials_tenant", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_retune_trials_employee", Table, false, "employee_id", "state"))
            .CreateIndex(new SchemaIndex("idx_retune_trials_state", Table, false, "state"))
            .CreateIndex(new SchemaIndex("idx_retune_trials_voyage", Table, false, "voyage_id"))
            .CreateIndex(new SchemaIndex("idx_retune_trials_lineage", Table, false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
