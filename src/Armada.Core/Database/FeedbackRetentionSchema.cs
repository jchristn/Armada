namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 266 (2.0.0, AG-7.17): how many days a tenant's findings and messages are kept. Null is the server's retention,
    /// which is what every tenant of an upgraded database gets.
    /// </summary>
    internal static class FeedbackRetentionSchema
    {
        internal const int Version = 266;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the retention of findings and messages to a tenant's entitlements")
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("finding_retention_days", SchemaColumnTypeEnum.Integer))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("message_retention_days", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
