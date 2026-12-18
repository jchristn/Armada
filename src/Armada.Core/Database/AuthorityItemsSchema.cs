namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 177 (2.0.0, AG-2.2): employee_authority_items, one row for each authority of an employee, and as child rows
    /// what each reaches. Both carry the tenant, so that purging a tenant removes them. Flags are integers (0 or 1) on both
    /// providers. A revoked item stays, as the record of what the employee held.
    /// </summary>
    internal static class AuthorityItemsSchema
    {
        internal const int Version = 177;

        internal const string ItemsTable = "employee_authority_items";

        internal const string ScopesTable = "employee_authority_scopes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee authority items and their scopes")
            .CreateTable(new SchemaTable(ItemsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("delegable", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("parallel_limit", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("headcount_limit", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("depth_limit", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("granted_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("granted_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("revoked_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("revoked_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("stopped_notice_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateTable(new SchemaTable(ScopesTable, new[]
            {
                new SchemaColumn("item_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_value", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false)
            }, "item_id", "scope_kind", "scope_value"))
            .CreateIndex(new SchemaIndex("idx_employee_authority_items_employee", ItemsTable, false, "tenant_id", "employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_employee_authority_items_grantor", ItemsTable, false, "granted_by_user_id"))
            .CreateIndex(new SchemaIndex("idx_employee_authority_scopes_tenant", ScopesTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
