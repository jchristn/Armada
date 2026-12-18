namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 199 (2.0.0, AG-2.23): account_notices, one row for each change of an administrator's account that came from
    /// outside its tenant. The row holds the account back until held_until_utc, and names who must be told by email.
    /// </summary>
    internal static class AccountNoticesSchema
    {
        internal const int Version = 199;

        internal const string Table = "account_notices";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the notices of accounts changed from outside their tenant")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("email", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("change", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("changed_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("by_sign_up_service", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("recipients", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("held_until_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("sent_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_account_notices_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_account_notices_user_held", Table, false, "user_id", "held_until_utc"))
            .CreateIndex(new SchemaIndex("idx_account_notices_sent", Table, false, "sent_utc", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
