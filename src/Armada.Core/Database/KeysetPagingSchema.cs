namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 166 (2.0.0, AG-1.19): indexes for the two growing lists whose order no index served. The probe runs of a
    /// tenant had an index on the tenant or on the time but not on both, and stage outcomes read across tenants had none on the
    /// end time. The other growing lists already have one that starts with their filter and then their time.
    /// </summary>
    internal static class KeysetPagingSchema
    {
        internal const int Version = 166;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Index model probe runs and stage outcomes in list order")
            .CreateIndex(new SchemaIndex("idx_model_probe_runs_tenant_created_id", "model_probe_runs", false, "tenant_id", "created_utc", "id"))
            .CreateIndex(new SchemaIndex("idx_stage_outcomes_ended_id", "stage_outcomes", false, "ended_utc", "id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
