namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 202 (2.0.0, AG-2.22): work that an employee started is followed with or without a conversation, and what
    /// was last seen of it is stored, so a restart goes on where the Admiral stopped.
    /// </summary>
    internal static class LineageTrackingSchema
    {
        internal const int Version = 202;

        internal const string Table = "tracked_work";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Track the work of employees with or without a conversation")
            .DataStep(new TrackedWorkDataStep())
            .AddColumn(Table, new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("snapshot_json", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("milestones_json", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_tracked_work_employee", Table, false, "employee_id", "state"))
            .CreateIndex(new SchemaIndex("idx_tracked_work_lineage", Table, false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
