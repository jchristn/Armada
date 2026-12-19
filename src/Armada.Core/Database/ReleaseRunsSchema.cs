namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 286 (2.0.0, AG-8.10): release_runs, the pipeline of one release, beside the release record it fills.
    /// </summary>
    internal static class ReleaseRunsSchema
    {
        internal const int Version = 286;

        internal const string Table = "release_runs";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add release pipelines")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("verifier_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("stage", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("dry_run", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("branch_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("base_commit", SchemaColumnTypeEnum.Text),
                new SchemaColumn("release_commit", SchemaColumnTypeEnum.Text),
                new SchemaColumn("verified_commit", SchemaColumnTypeEnum.Text),
                new SchemaColumn("change_set_hash", SchemaColumnTypeEnum.Text),
                new SchemaColumn("previous_tag", SchemaColumnTypeEnum.Text),
                new SchemaColumn("previous_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("proposed_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("proposal_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("approved_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("approved_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("approval_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("prepare_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("verify_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("publish_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("publish_registry_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("stage_entered_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("publish_attempts", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("publish_consent", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("confirm_attempts", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("next_check_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("blocked_condition", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tag_pushed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_release_runs_state", Table, false, "state", "next_check_utc"))
            .CreateIndex(new SchemaIndex("idx_release_runs_tenant", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_release_runs_prepare", Table, false, "prepare_mission_id"))
            .CreateIndex(new SchemaIndex("idx_release_runs_verify", Table, false, "verify_mission_id"))
            .CreateIndex(new SchemaIndex("idx_release_runs_publish", Table, false, "publish_mission_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
