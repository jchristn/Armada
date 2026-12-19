namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 283 (2.0.0, AG-8.13): publish_intents, the claim on a version that is made before a push. claim_key is unique while the claim stands and null once it is abandoned, so one version is pushed by one release. publish_intent_parts holds the parts of a publish that has several.
    /// </summary>
    internal static class PublishIntentsSchema
    {
        internal const int Version = 283;

        internal const string Table = "publish_intents";

        internal const string PartsTable = "publish_intent_parts";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add publish intents")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("registry_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("package", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("version", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("claim_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("already_published", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("expected_digest", SchemaColumnTypeEnum.Text),
                new SchemaColumn("registry_digest", SchemaColumnTypeEnum.Text),
                new SchemaColumn("push_started_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("pushed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("confirmed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("attempts", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_publish_intents_claim", Table, true, "claim_key"))
            .CreateIndex(new SchemaIndex("idx_publish_intents_release", Table, false, "release_id"))
            .CreateIndex(new SchemaIndex("idx_publish_intents_tenant", Table, false, "tenant_id", "created_utc"))
            .CreateTable(new SchemaTable(PartsTable, new[]
            {
                new SchemaColumn("intent_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("ordinal", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("digest", SchemaColumnTypeEnum.Text),
                new SchemaColumn("pushed_utc", SchemaColumnTypeEnum.Timestamp)
            }, "intent_id", "ordinal"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
