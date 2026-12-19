namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 291 (2.0.0, AG-8.16): propagations and their target repositories, and the lineage a fleet action target runs in.
    /// </summary>
    internal static class PropagationsSchema
    {
        internal const int Version = 291;

        internal const string Table = "propagations";

        internal const string PackagesTable = "propagation_packages";

        internal const string TargetsTable = "propagation_targets";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add propagations")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("source_vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("source_vessel_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("cause_lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("root_lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("hop", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("depth", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("batch_width", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_count", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("left_for_person_count", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateTable(new SchemaTable(PackagesTable, new[]
            {
                new SchemaColumn("propagation_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package_name", SchemaColumnTypeEnum.Text, nullable: false)
            }, "propagation_id", "package_name"))
            .CreateTable(new SchemaTable(TargetsTable, new[]
            {
                new SchemaColumn("propagation_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("position", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("batch", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("hold_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("uses", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("fleet_action_run_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }, "propagation_id", "vessel_id"))
            .AddColumn("fleet_action_run_targets", new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_propagations_release", Table, true, "release_id"))
            .CreateIndex(new SchemaIndex("idx_propagations_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_propagations_state", Table, false, "state", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_propagations_root_lineage", Table, false, "root_lineage_id"))
            .CreateIndex(new SchemaIndex("idx_propagation_targets_lineage", TargetsTable, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_propagation_targets_tenant_vessel", TargetsTable, false, "tenant_id", "vessel_id"))
            .CreateIndex(new SchemaIndex("idx_fleet_action_run_targets_lineage", "fleet_action_run_targets", false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
