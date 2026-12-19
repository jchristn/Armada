namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 261 (2.0.0, AG-7.8): what a waiting mission waits for, since when, and what became of its dock.
    /// </summary>
    internal static class MissionWaitsSchema
    {
        internal const int Version = 261;

        internal const string WaitsTable = "mission_waits";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the waits of missions")
            .CreateTable(new SchemaTable(WaitsTable, new[]
            {
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("status", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reference_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("since_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("dock_reclaimed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("manager_told_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_mission_waits_since", WaitsTable, false, "since_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
