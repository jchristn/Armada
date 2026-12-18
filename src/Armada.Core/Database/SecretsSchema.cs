namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 222 (2.0.0, AG-4.1, AG-4.2): secrets, the values the Admiral keeps encrypted under the master key, and
    /// secret_reveal_scopes, the secrets a tenant admin lets a personal token reveal. A value is never stored in the clear: a
    /// row holds its encrypted copy, a preview of its last characters when it is long enough, and for a peer's credential a
    /// hash to find it by.
    /// </summary>
    internal static class SecretsSchema
    {
        internal const int Version = 222;

        internal const string Table = "secrets";

        internal const string ScopesTable = "secret_reveal_scopes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the secret store and reveal scopes")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("encrypted_value", SchemaColumnTypeEnum.Text),
                new SchemaColumn("value_preview", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lookup_hash", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("value_set_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("value_set_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_revealed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_secrets_tenant_name", Table, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_secrets_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_secrets_lookup_hash", Table, false, "lookup_hash"))
            .CreateTable(new SchemaTable(ScopesTable, new[]
            {
                new SchemaColumn("credential_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scoped_by_user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scoped_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_revealed_utc", SchemaColumnTypeEnum.Timestamp)
            }, "credential_id", "secret_id"))
            .CreateIndex(new SchemaIndex("idx_secret_reveal_scopes_secret", ScopesTable, false, "secret_id"))
            .CreateIndex(new SchemaIndex("idx_secret_reveal_scopes_tenant", ScopesTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
