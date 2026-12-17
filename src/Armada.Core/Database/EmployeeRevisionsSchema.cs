namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 157 (2.0.0, AG-1.10): employee_revisions, one row per version of an employee's definition. The snapshot
    /// (definition_json) is written once and never queried by field, and content_hash is the SHA-256 of it.
    /// </summary>
    internal static class EmployeeRevisionsSchema
    {
        internal const int Version = 157;

        internal const string Table = "employee_revisions";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee revisions")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revision_number", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("origin", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("author_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("directed_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("evidence_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("definition_json", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("content_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("restored_revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_employee_revisions_employee_number", Table, true, "employee_id", "revision_number"))
            .CreateIndex(new SchemaIndex("idx_employee_revisions_tenant", Table, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
