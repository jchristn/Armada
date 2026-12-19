namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 244 (2.0.0, AG-6.6): a voyage records the pipeline it ran, which suggest_pipeline ranks by; and a pipeline composed
    /// for one voyage is stored as a pipeline marked composed, with who composed it and the voyage it ran, outside the catalog
    /// until a person saves it.
    /// </summary>
    internal static class ComposedPipelinesSchema
    {
        internal const int Version = 244;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Record the pipeline of a voyage, and pipelines composed for one voyage")
            .AddColumn("voyages", new SchemaColumn("pipeline_id", SchemaColumnTypeEnum.Text))
            .AddColumn("pipelines", new SchemaColumn("is_composed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("pipelines", new SchemaColumn("composed_by_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("pipelines", new SchemaColumn("composed_for_voyage_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_voyages_pipeline", "voyages", false, "pipeline_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
