namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 267 (2.0.0, AG-7.15): review_detections, what each review of a seeded change found. The detection rate and the false
    /// positive rate of the track record are counted from these rows.
    /// </summary>
    internal static class ReviewDetectionsSchema
    {
        internal const int Version = 267;

        internal const string Table = "review_detections";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add what reviews of seeded changes found")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("model_identity", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("run_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("pack_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("task_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                Count("reviewed"),
                Count("seeded_count"),
                Count("detected_count"),
                Count("false_finding_count"),
                Count("clean_flagged"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_review_detections_employee", Table, false, "tenant_id", "employee_id", "duty", "captain_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }

        private static SchemaColumn Count(string name)
        {
            return new SchemaColumn(name, SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0");
        }
    }
}
