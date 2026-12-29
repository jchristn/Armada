namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 322 (2.1.0): folders for the conversations of one person with one executive, and the folder and place of a
    /// conversation. Existing conversations stay outside folders. Flags are integers (0 or 1) on both providers.
    /// </summary>
    internal static class ConversationFoldersSchema
    {
        internal const int Version = 322;

        internal const string FoldersTable = "conversation_folders";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add folders for conversations, and the folder and place of a conversation")
            .CreateTable(new SchemaTable(FoldersTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("parent_folder_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("position", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("collapsed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_conversation_folders_owner", FoldersTable, false, "tenant_id", "user_id", "employee_id", "parent_folder_id", "position"))
            .AddColumn("conversations", new SchemaColumn("folder_id", SchemaColumnTypeEnum.Text))
            .AddColumn("conversations", new SchemaColumn("folder_position", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .CreateIndex(new SchemaIndex("idx_conversations_folder", "conversations", false, "tenant_id", "folder_id", "folder_position"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
