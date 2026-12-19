namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 284 (2.0.0, AG-8.11): release_approvals, what a person is asked about a version or a withdrawal, and release_approval_lines, the alternatives, changes, packages and files on the card.
    /// </summary>
    internal static class ReleaseApprovalsSchema
    {
        internal const int Version = 284;

        internal const string Table = "release_approvals";

        internal const string LinesTable = "release_approval_lines";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add release approvals")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("current_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("proposed_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("proposed_bump", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("commit_hash", SchemaColumnTypeEnum.Text),
                new SchemaColumn("change_set_hash", SchemaColumnTypeEnum.Text),
                new SchemaColumn("first_release", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("permanence_note", SchemaColumnTypeEnum.Text),
                new SchemaColumn("requested_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("requested_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("approved_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answered_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answered_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("comment", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_release_approvals_release", Table, false, "release_id"))
            .CreateIndex(new SchemaIndex("idx_release_approvals_tenant", Table, false, "tenant_id", "state", "created_utc"))
            .CreateTable(new SchemaTable(LinesTable, new[]
            {
                new SchemaColumn("approval_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("ordinal", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("label", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("detail", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reference", SchemaColumnTypeEnum.Text)
            }, "approval_id", "ordinal"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
