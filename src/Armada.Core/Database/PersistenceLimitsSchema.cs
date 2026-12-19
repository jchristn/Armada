namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 240 (2.0.0, AG-5.16): what a hosted tenant may have of standing orders, wakes per day and triggers. Null is
    /// unlimited, which is what every tenant of an upgraded database gets.
    /// </summary>
    internal static class PersistenceLimitsSchema
    {
        internal const int Version = 240;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the standing order, wake and trigger limits of a tenant")
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_standing_orders", SchemaColumnTypeEnum.Integer))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_wakes_per_day", SchemaColumnTypeEnum.Integer))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_triggers", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
