namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 184 (AG-2.25): agent_audit, one row per call of an employee or a peer.
    /// </summary>
    internal static class AgentAuditSchema
    {
        /// <summary>
        /// Schema version.
        /// </summary>
        internal const int Version = 184;

        /// <summary>
        /// The table.
        /// </summary>
        internal const string Table = "agent_audit";

        /// <summary>
        /// The migration. Ids of other records are plain text, because an audit row outlives what it names.
        /// </summary>
        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the agent audit")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, length: 64, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("peer_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("run_token_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tool", SchemaColumnTypeEnum.Text, nullable: false, length: 128),
                new SchemaColumn("read_only", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("decision", SchemaColumnTypeEnum.Text, nullable: false, length: 32),
                new SchemaColumn("authority_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("proposal_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("result", SchemaColumnTypeEnum.Text, nullable: false, length: 32),
                new SchemaColumn("error_code", SchemaColumnTypeEnum.Text, length: 128),
                new SchemaColumn("subject_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("summary", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duration_ms", SchemaColumnTypeEnum.BigInteger),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_agent_audit_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_audit_employee_created", Table, false, "employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_audit_lineage", Table, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_agent_audit_turn", Table, false, "turn_id"))
            .CreateIndex(new SchemaIndex("idx_agent_audit_mission", Table, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_agent_audit_created", Table, false, "created_utc"));

        /// <summary>
        /// Build the migration for a provider.
        /// </summary>
        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
