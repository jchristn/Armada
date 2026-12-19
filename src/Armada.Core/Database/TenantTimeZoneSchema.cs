namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 303 (2.0.0, AG-9.2): the time zone in which the days of a tenant begin. Null is UTC.
    /// </summary>
    internal static class TenantTimeZoneSchema
    {
        internal const int Version = 303;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the time zone of a tenant")
            .AddColumn("tenants", new SchemaColumn("time_zone", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
