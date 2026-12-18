namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 175 (2.0.0, AG-2.6): one_time_codes, the sign-in and enrollment codes that work once. Only hashes.
    /// </summary>
    internal static class OneTimeCodesSchema
    {
        internal const int Version = 175;

        internal const string Table = "one_time_codes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add one-time codes")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("credential_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope", SchemaColumnTypeEnum.Text),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("code_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("used_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_one_time_codes_hash", Table, true, "code_hash"))
            .CreateIndex(new SchemaIndex("idx_one_time_codes_user", Table, false, "user_id", "kind"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
