namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 302 (2.0.0, AG-9.2): one row per closed lineage, with what it took and how it ended.
    /// </summary>
    internal static class LineageSummariesSchema
    {
        internal const int Version = 302;

        internal const string Table = "lineage_summaries";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the summaries of closed lineages")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("root_lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("is_root", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("root_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("root_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("outcome", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employees", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("highest_hop", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("greatest_depth", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("turns", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("missions", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("missions_failed", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("rework_rounds", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("findings", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("guard_trips", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("human_acts", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("acts_beyond_release", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("landed", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("tokens", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("coordination_tokens", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("cost_micros", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("unpriced_tokens", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("opened_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("closed_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("rolled_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_lineage_summaries_lineage", Table, true, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_lineage_summaries_tenant_closed", Table, false, "tenant_id", "closed_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
