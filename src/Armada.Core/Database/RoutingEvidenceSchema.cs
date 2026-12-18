namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 243 (2.0.0, AG-6.5): a selection decision records who chose, the fit result, the selected captain's tier and the
    /// size band of the work; a stage outcome records the captain's tier and the size band, which the first-pass rate by tier
    /// and size band reads.
    /// </summary>
    internal static class RoutingEvidenceSchema
    {
        internal const int Version = 243;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Record who chose a captain, the fit, the tier and the size band")
            .AddColumn("captain_selection_decisions", new SchemaColumn("chooser", SchemaColumnTypeEnum.Text))
            .AddColumn("captain_selection_decisions", new SchemaColumn("fit_result", SchemaColumnTypeEnum.Text))
            .AddColumn("captain_selection_decisions", new SchemaColumn("selected_tier", SchemaColumnTypeEnum.Text))
            .AddColumn("captain_selection_decisions", new SchemaColumn("size_band", SchemaColumnTypeEnum.Text))
            .AddColumn("stage_outcomes", new SchemaColumn("captain_tier", SchemaColumnTypeEnum.Text))
            .AddColumn("stage_outcomes", new SchemaColumn("size_band", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
