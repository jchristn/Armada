namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 253 (2.0.0, AG-7.1 to AG-7.3): findings with their history, and the findings a stage submission made.
    /// </summary>
    internal static class FindingsSchema
    {
        internal const int Version = 253;

        internal const string FindingsTable = "findings";

        internal const string EventsTable = "finding_events";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add findings and their history")
            .CreateTable(new SchemaTable(FindingsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("severity", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scenario", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("required_fix", SchemaColumnTypeEnum.Text),
                new SchemaColumn("evidence", SchemaColumnTypeEnum.Text),
                new SchemaColumn("file_path", SchemaColumnTypeEnum.Text),
                new SchemaColumn("line_number", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("subject_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("subject_slice", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("subject_artifact_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_employee_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("addressee_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("addressee_employee_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("addressee_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("disposition", SchemaColumnTypeEnum.Text),
                new SchemaColumn("disposition_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("commit_hash", SchemaColumnTypeEnum.Text),
                new SchemaColumn("deferred_objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duplicate_of_finding_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("disposed_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("disposed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("verification", SchemaColumnTypeEnum.Text),
                new SchemaColumn("verification_evidence", SchemaColumnTypeEnum.Text),
                new SchemaColumn("verified_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("dispute_upheld", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("upheld", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("amendment_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("closed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_findings_tenant_created", FindingsTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_findings_lineage", FindingsTable, false, "lineage_id", "state"))
            .CreateIndex(new SchemaIndex("idx_findings_voyage", FindingsTable, false, "voyage_id", "state"))
            .CreateIndex(new SchemaIndex("idx_findings_addressee", FindingsTable, false, "addressee_employee_id", "state"))
            .CreateIndex(new SchemaIndex("idx_findings_author", FindingsTable, false, "author_employee_id", "state"))
            .CreateIndex(new SchemaIndex("idx_findings_amendment", FindingsTable, false, "amendment_mission_id"))
            .CreateIndex(new SchemaIndex("idx_findings_source_key", FindingsTable, true, "source_key"))
            .CreateTable(new SchemaTable(EventsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("finding_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sequence", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("act", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("disposition", SchemaColumnTypeEnum.Text),
                new SchemaColumn("text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("actor_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("actor_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_finding_events_finding", EventsTable, true, "finding_id", "sequence"))
            .AddColumn("stage_submissions", new SchemaColumn("finding_ids_json", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
