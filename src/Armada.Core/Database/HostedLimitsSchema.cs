namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 198 (2.0.0, AG-2.23): how many employees and executives a tenant may have. Null is unlimited, which is what
    /// every tenant of an upgraded database gets.
    /// </summary>
    internal static class HostedLimitsSchema
    {
        internal const int Version = 198;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the employee limits of a tenant")
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_employees", SchemaColumnTypeEnum.Integer))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_executives", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
