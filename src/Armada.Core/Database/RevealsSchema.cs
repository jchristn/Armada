namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 174 (2.0.0, AG-2.8): reveals, one row for each time a person was shown a stored secret.
    /// </summary>
    internal static class RevealsSchema
    {
        internal const int Version = 174;

        internal const string Table = "reveals";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the record of reveals")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revealed_by_user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("owner_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("client", SchemaColumnTypeEnum.Text),
                new SchemaColumn("address", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_reveals_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_reveals_owner_created", Table, false, "owner_user_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
