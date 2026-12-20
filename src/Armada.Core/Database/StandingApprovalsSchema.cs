namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 320 (2.0.0, AG-11.1): standing_approvals, a person's standing approval of the proposals for commands on hosts
    /// (O-26) that employees raise, one column for each kind of act it answers; and proposals.standing_approval_id, the one that
    /// approved a proposal.
    /// </summary>
    internal static class StandingApprovalsSchema
    {
        internal const int Version = 320;

        internal const string Table = "standing_approvals";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add standing approvals of commands on hosts")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("covers_store_command", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("covers_check_command", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("covers_fleet_action_command", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("granted_by_user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("granted_by_server_admin", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("revoked_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("revoked_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_used_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("use_count", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0")
            }))
            .CreateIndex(new SchemaIndex("idx_standing_approvals_tenant", Table, false, "tenant_id", "revoked_utc"))
            .AddColumn("proposals", new SchemaColumn("standing_approval_id", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
