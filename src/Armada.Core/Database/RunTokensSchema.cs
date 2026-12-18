namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 170 (2.0.0, AG-2.1): run_tokens, the credential of one turn or mission. token_hash is the SHA-256 of the
    /// value; the value is never stored.
    /// </summary>
    internal static class RunTokensSchema
    {
        internal const int Version = 170;

        internal const string Table = "run_tokens";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add run tokens")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("scope", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("token_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("revoked_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("revoked_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_run_tokens_hash", Table, true, "token_hash"))
            .CreateIndex(new SchemaIndex("idx_run_tokens_mission", Table, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_run_tokens_turn", Table, false, "turn_id"))
            .CreateIndex(new SchemaIndex("idx_run_tokens_tenant_employee", Table, false, "tenant_id", "employee_id"))
            .CreateIndex(new SchemaIndex("idx_run_tokens_expires", Table, false, "expires_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
