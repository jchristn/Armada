namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 152 (R17-4.1, R17-4.4, R17-4.5, R17-4.7): stage time settings on pipeline stages, personas and captains;
    /// the stage's copied settings, budget clock and first-response timeout count on missions; the captains a stage was
    /// rerouted away from (<c>mission_captain_exclusions</c>, a relational child table, not a JSON blob); and the time to
    /// first response on each stage outcome. Every new column is nullable or defaulted, so a 1.6.0 database upgrades
    /// with nothing set and behaves as before.
    /// Defined once for both providers through <see cref="SchemaMigrationDefinition"/> (R17-7.1).
    /// </summary>
    internal static class StageTimeSettingsSchema
    {
        internal const int Version = 152;

        internal const string ExclusionsTable = "mission_captain_exclusions";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add stage time settings, the stage budget clock, captain exclusions and time to first response")
            .AddColumn("pipeline_stages", new SchemaColumn("first_response_timeout_ms", SchemaColumnTypeEnum.Integer))
            .AddColumn("pipeline_stages", new SchemaColumn("stage_budget_minutes", SchemaColumnTypeEnum.Integer))
            .AddColumn("pipeline_stages", new SchemaColumn("overrun_action", SchemaColumnTypeEnum.Text, length: 64))
            .AddColumn("personas", new SchemaColumn("first_response_timeout_ms", SchemaColumnTypeEnum.Integer))
            .AddColumn("personas", new SchemaColumn("stage_budget_minutes", SchemaColumnTypeEnum.Integer))
            .AddColumn("personas", new SchemaColumn("overrun_action", SchemaColumnTypeEnum.Text, length: 64))
            .AddColumn("captains", new SchemaColumn("first_response_timeout_ms", SchemaColumnTypeEnum.Integer))
            .AddColumn("captains", new SchemaColumn("stage_budget_minutes", SchemaColumnTypeEnum.Integer))
            .AddColumn("captains", new SchemaColumn("overrun_action", SchemaColumnTypeEnum.Text, length: 64))
            .AddColumn("missions", new SchemaColumn("stage_first_response_timeout_ms", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("stage_budget_minutes", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("stage_overrun_action", SchemaColumnTypeEnum.Text, length: 64))
            .AddColumn("missions", new SchemaColumn("stage_elapsed_ms", SchemaColumnTypeEnum.BigInteger))
            .AddColumn("missions", new SchemaColumn("stage_segment_started_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn("missions", new SchemaColumn("first_response_timeouts", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("stage_reroutes", SchemaColumnTypeEnum.Integer))
            .AddColumn("missions", new SchemaColumn("first_output_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn("stage_outcomes", new SchemaColumn("first_response_ms", SchemaColumnTypeEnum.BigInteger))
            .CreateTable(new SchemaTable(ExclusionsTable, new[]
            {
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text, nullable: false, length: 256),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false, length: 256),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text, length: 512),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "mission_id", "captain_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
