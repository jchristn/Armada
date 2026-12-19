namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 227 (2.0.0, AG-4.12 and AG-4.20): peers, the outside callers of A2A, with the employees and duties each may ask
    /// for; the peer a task came from; and the peer limits of a tenant.
    /// </summary>
    internal static class A2APeersSchema
    {
        internal const int Version = 227;

        internal const string PeersTable = "a2a_peers";

        internal const string ScopesTable = "a2a_peer_scopes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add peers, their scopes, the peer of a task and the peer limits of a tenant")
            .CreateTable(new SchemaTable(PeersTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("credential_preview", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tasks_per_hour", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "60"),
                new SchemaColumn("tasks_at_once", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "5"),
                new SchemaColumn("tasks_per_day", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "500"),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_seen_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_a2a_peers_name", PeersTable, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_a2a_peers_secret", PeersTable, true, "secret_id"))
            .CreateIndex(new SchemaIndex("idx_a2a_peers_tenant", PeersTable, false, "tenant_id", "created_utc"))
            .CreateTable(new SchemaTable(ScopesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("peer_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("value", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_a2a_peer_scopes_peer", ScopesTable, true, "peer_id", "kind", "value"))
            .AddColumn(AgentTasksSchema.TasksTable, new SchemaColumn("caller_peer_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_caller_peer", AgentTasksSchema.TasksTable, false, "caller_peer_id", "created_utc"))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_peers", SchemaColumnTypeEnum.Integer))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_peer_tasks_per_hour", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
