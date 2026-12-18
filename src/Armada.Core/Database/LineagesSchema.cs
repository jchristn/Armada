namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 180 (2.0.0, AG-2.19): lineages, the people each one runs for, and the lineage, hop and depth of missions and
    /// voyages. missions.depth is the place in the tree of parent missions, so the depth in the lineage is lineage_depth.
    /// </summary>
    internal static class LineagesSchema
    {
        internal const int Version = 180;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add lineages")
            .CreateTable(new SchemaTable("lineages", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("root_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("root_reference", SchemaColumnTypeEnum.Text),
                new SchemaColumn("root_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("root_lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("caused_by_lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("origin_hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("origin_depth", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("turn_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("mission_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("highest_hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("greatest_depth", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_activity_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("closed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("closed_by_user_id", SchemaColumnTypeEnum.Text)
            }))
            .CreateIndex(new SchemaIndex("idx_lineages_tenant_closed", "lineages", false, "tenant_id", "closed_utc"))
            .CreateIndex(new SchemaIndex("idx_lineages_root_employee_created", "lineages", false, "root_employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_lineages_root_lineage", "lineages", false, "root_lineage_id"))
            .CreateIndex(new SchemaIndex("idx_lineages_caused_by", "lineages", false, "caused_by_lineage_id"))
            .CreateIndex(new SchemaIndex("idx_lineages_root_reference", "lineages", false, "root_reference"))
            .CreateTable(new SchemaTable("lineage_people", new[]
            {
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("added_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "lineage_id", "user_id"))
            .CreateIndex(new SchemaIndex("idx_lineage_people_user", "lineage_people", false, "user_id"))
            .AddColumn("missions", new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .AddColumn("missions", new SchemaColumn("hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("missions", new SchemaColumn("lineage_depth", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("voyages", new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .AddColumn("voyages", new SchemaColumn("hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("voyages", new SchemaColumn("lineage_depth", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .CreateIndex(new SchemaIndex("idx_missions_lineage", "missions", false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_voyages_lineage", "voyages", false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
