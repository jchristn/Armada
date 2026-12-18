namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 204 (2.0.0, AG-2.21): inbox_snoozes, the items a person put off and until when. One row for each person and
    /// item. The thing behind the item is untouched, and everyone else still sees it.
    /// </summary>
    internal static class InboxSnoozesSchema
    {
        internal const int Version = 204;

        internal const string Table = "inbox_snoozes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the inbox items a person put off")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("entity_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("until_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "user_id", "entity_id", "kind"))
            .CreateIndex(new SchemaIndex("idx_inbox_snoozes_until", Table, false, "until_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
