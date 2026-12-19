namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 226 (2.0.0, AG-4.6): the keys that sign a tenant's Agent Cards. The private key is a secret in the vault, the public
    /// key is published, and a rotated key stays valid until its end.
    /// </summary>
    internal static class A2ASigningKeysSchema
    {
        internal const int Version = 226;

        internal const string KeysTable = "a2a_signing_keys";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add A2A card signing keys")
            .CreateTable(new SchemaTable(KeysTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("algorithm", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("public_jwk", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("retired_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("valid_until_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_a2a_signing_keys_tenant", KeysTable, false, "tenant_id", "state"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
