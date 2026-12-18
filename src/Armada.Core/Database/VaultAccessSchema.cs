namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 223 (2.0.0, AG-4.2, AG-4.3): the token a reveal was made with and the admin who scoped it, on reveals, and
    /// outbound_allowed_networks, the private addresses a tenant admin lets the Admiral reach on a tenant's behalf.
    /// </summary>
    internal static class VaultAccessSchema
    {
        internal const int Version = 223;

        internal const string AllowedNetworksTable = "outbound_allowed_networks";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add reveal tokens and outbound allowed networks")
            .AddColumn(RevealsSchema.Table, new SchemaColumn("token_id", SchemaColumnTypeEnum.Text))
            .AddColumn(RevealsSchema.Table, new SchemaColumn("scoped_by_user_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_reveals_revealed_by_created", RevealsSchema.Table, false, "revealed_by_user_id", "created_utc"))
            .CreateTable(new SchemaTable(AllowedNetworksTable, new[]
            {
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("network", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("added_by_user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "tenant_id", "network"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
