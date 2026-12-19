namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 315 (2.0.0, AG-16.4): chat_people, the chat accounts people linked to their Armada accounts, and
    /// chat_link_codes, the hashes of the one-time codes they link them with.
    /// </summary>
    internal static class ChatPeopleSchema
    {
        internal const int Version = 315;

        internal const string Table = "chat_people";

        internal const string CodesTable = "chat_link_codes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add linked chat accounts")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("connection_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("account_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("account_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("name_checked_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("direct_channel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_seen_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_people_account", Table, true, "connection_id", "account_id"))
            .CreateIndex(new SchemaIndex("idx_chat_people_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_people_user", Table, false, "user_id"))
            .CreateTable(new SchemaTable(CodesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("connection_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("code_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_link_codes_hash", CodesTable, true, "connection_id", "code_hash"))
            .CreateIndex(new SchemaIndex("idx_chat_link_codes_user", CodesTable, false, "user_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
