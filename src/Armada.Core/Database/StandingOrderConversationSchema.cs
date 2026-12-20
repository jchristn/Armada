namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 321 (2.0.0, AG-16.23): standing_orders.conversation_id, the conversation an employee set its own order in,
    /// where the order's wakes run so that the person there, and the chat thread the conversation came from, get each answer.
    /// Null, as for every order before it, runs them in the employee's own thread.
    /// </summary>
    internal static class StandingOrderConversationSchema
    {
        internal const int Version = 321;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the conversation of a standing order")
            .AddColumn(StandingOrdersSchema.OrdersTable, new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
