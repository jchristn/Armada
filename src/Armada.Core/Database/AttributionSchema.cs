namespace Armada.Core.Database
{
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 185 (AG-2.26): who did the work and under whom, on token usage, stage outcomes, selection decisions,
    /// events and Harbor jobs, with the part of it that a mission holds for the rows written about it.
    /// </summary>
    internal static class AttributionSchema
    {
        /// <summary>
        /// Schema version.
        /// </summary>
        internal const int Version = 185;

        /// <summary>
        /// Tables that gain every attribution column.
        /// </summary>
        internal static readonly string[] Tables = new[] { "token_usage", "events", "harbor_jobs", "captain_selection_decisions" };

        /// <summary>
        /// The migration.
        /// </summary>
        internal static readonly SchemaMigrationDefinition Definition = Define();

        /// <summary>
        /// Build the migration for a provider.
        /// </summary>
        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }

        private static SchemaMigrationDefinition Define()
        {
            SchemaMigrationDefinition definition = new SchemaMigrationDefinition(Version, "Add the attribution columns and fill them in where a mission's employee is known");
            foreach (string column in new[] { "executive_id", "objective_id", "trigger_kind" })
                definition.AddColumn("missions", new SchemaColumn(column, SchemaColumnTypeEnum.Text));
            foreach (string column in AttributionColumns.AddedToStageOutcomes)
                definition.AddColumn("stage_outcomes", new SchemaColumn(column, SchemaColumnTypeEnum.Text));
            foreach (string table in Tables)
            {
                foreach (string column in AttributionColumns.All)
                {
                    bool decision = table == "captain_selection_decisions" && column == AttributionColumns.TriggerColumn;
                    definition.AddColumn(table, new SchemaColumn(decision ? AttributionColumns.DecisionTriggerColumn : column, SchemaColumnTypeEnum.Text));
                }
            }

            return definition
                .DataStep(new AttributionDataStep())
                .CreateIndex(new SchemaIndex("idx_token_usage_employee_created", "token_usage", false, "employee_id", "created_utc"))
                .CreateIndex(new SchemaIndex("idx_token_usage_lineage", "token_usage", false, "lineage_id"))
                .CreateIndex(new SchemaIndex("idx_stage_outcomes_lineage", "stage_outcomes", false, "lineage_id"));
        }
    }
}
