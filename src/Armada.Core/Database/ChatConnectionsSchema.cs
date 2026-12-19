namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 313 (2.0.0, AG-16.2): chat_connections, the workspaces of Slack and the Teams apps Armada reads and posts
    /// in, with the lease of the one Admiral that holds each.
    /// </summary>
    internal static class ChatConnectionsSchema
    {
        internal const int Version = 313;

        internal const string Table = "chat_connections";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add chat connections")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("provider", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("delivery", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("enabled", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("last_error", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_error_code", SchemaColumnTypeEnum.Text),
                new SchemaColumn("workspace_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("workspace_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("app_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("bot_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("app_secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("service_url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("missing_permissions", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lease_owner", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lease_until_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("connected_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_event_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_connections_tenant_name", Table, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_chat_connections_enabled", Table, false, "enabled"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
