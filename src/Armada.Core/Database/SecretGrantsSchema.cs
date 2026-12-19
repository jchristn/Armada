namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 276 (2.0.0, AG-8.4): secret_grants, who may be given a secret and where, and secret_grant_scopes, the vessels,
    /// registries and duties a grant is limited to. No row holds a value.
    /// </summary>
    internal static class SecretGrantsSchema
    {
        internal const int Version = 276;

        internal const string Table = "secret_grants";

        internal const string ScopesTable = "secret_grant_scopes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add secret grants and their scopes")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("grantee_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tool_server_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("workflow_profile_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("delivery_mode", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("variable_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("file_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("key_reach", SchemaColumnTypeEnum.Text),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("delegable", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("granted_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("granted_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source_grant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revoked_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("revoked_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revoked_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_used_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_secret_grants_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_secret_grants_employee", Table, false, "employee_id"))
            .CreateIndex(new SchemaIndex("idx_secret_grants_profile", Table, false, "workflow_profile_id"))
            .CreateIndex(new SchemaIndex("idx_secret_grants_secret", Table, false, "secret_id"))
            .CreateTable(new SchemaTable(ScopesTable, new[]
            {
                new SchemaColumn("grant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("value", SchemaColumnTypeEnum.Text, nullable: false)
            }, "grant_id", "kind", "value"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
