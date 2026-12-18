namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 192 (2.0.0, AG-2.17 and AG-2.18): which employee asked for a voyage or a mission, the captains it may use
    /// and whether its landing is held. A mission also keeps who released its landing and when that was proposed.
    /// </summary>
    internal static class DispatchTermsSchema
    {
        internal const int Version = 192;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add dispatch terms")
            .AddColumn("voyages", new SchemaColumn("requested_by_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("voyages", new SchemaColumn("allowed_captain_set_id", SchemaColumnTypeEnum.Text))
            .AddColumn("voyages", new SchemaColumn("landing_held", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("missions", new SchemaColumn("requested_by_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("missions", new SchemaColumn("allowed_captain_set_id", SchemaColumnTypeEnum.Text))
            .AddColumn("missions", new SchemaColumn("landing_held", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn("missions", new SchemaColumn("landing_released_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn("missions", new SchemaColumn("landing_released_by", SchemaColumnTypeEnum.Text))
            .AddColumn("missions", new SchemaColumn("landing_proposed_utc", SchemaColumnTypeEnum.Timestamp))
            .CreateIndex(new SchemaIndex("idx_missions_requested_by_status", "missions", false, "requested_by_employee_id", "status"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
