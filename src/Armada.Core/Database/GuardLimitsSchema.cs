namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 262 (2.0.0, AG-7.10 and AG-7.11): the guard limits that people set for a tenant, a team or a lineage, the
    /// exchanges counted for each pair of employees, and the states each subject has held.
    /// </summary>
    internal static class GuardLimitsSchema
    {
        internal const int Version = 262;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add guard limits and exchange counters")
            .CreateTable(new SchemaTable("guard_limits", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("scope_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("setting", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("enabled", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("limit_value", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("set_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("set_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_guard_limits_scope", "guard_limits", true, "scope_id", "setting"))
            .CreateIndex(new SchemaIndex("idx_guard_limits_tenant", "guard_limits", false, "tenant_id"))
            .CreateTable(new SchemaTable("guard_counters", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("guard", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("count_value", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("updated_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_guard_counters_subject", "guard_counters", false, "subject_key"))
            .CreateIndex(new SchemaIndex("idx_guard_counters_lineage", "guard_counters", false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_guard_counters_updated", "guard_counters", false, "updated_utc"))
            .CreateTable(new SchemaTable("guard_subject_states", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_guard_subject_states_created", "guard_subject_states", false, "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
