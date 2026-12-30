namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 323 (2.1.0): the questions employees ask in conversations. open_conversation_id holds the conversation while a
    /// set is open and is null afterwards, so its unique index allows one open set for each conversation on both providers.
    /// Flags are integers (0 or 1).
    /// </summary>
    internal static class ConversationQuestionsSchema
    {
        internal const int Version = 323;

        internal const string Table = "conversation_question_sets";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the questions employees ask in conversations")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("open_conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("questions_json", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("answers_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answer_message_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answer_filed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("closed_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("closed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_conversation_question_sets_open", Table, true, "open_conversation_id"))
            .CreateIndex(new SchemaIndex("idx_conversation_question_sets_message", Table, false, "tenant_id", "message_id"))
            .CreateIndex(new SchemaIndex("idx_conversation_question_sets_conversation", Table, false, "tenant_id", "conversation_id"))
            .CreateIndex(new SchemaIndex("idx_conversation_question_sets_state", Table, false, "state", "answer_filed"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
