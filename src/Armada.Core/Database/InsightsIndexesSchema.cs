namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 304 (2.0.0, AG-9.2): what the rollup reads by a tenant and a day, or by the mission a review is about.
    /// </summary>
    internal static class InsightsIndexesSchema
    {
        internal const int Version = 304;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the indexes of the Insights rollup")
            .CreateIndex(new SchemaIndex("idx_stage_outcomes_reviewed", "stage_outcomes", false, "reviewed_mission_id"))
            .CreateIndex(new SchemaIndex("idx_missions_tenant_completed", "missions", false, "tenant_id", "completed_utc"))
            .CreateIndex(new SchemaIndex("idx_missions_vessel_branch", "missions", false, "vessel_id", "branch_name"))
            .CreateIndex(new SchemaIndex("idx_findings_tenant_updated", "findings", false, "tenant_id", "last_update_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
