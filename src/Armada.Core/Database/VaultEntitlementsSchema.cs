namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 272 (2.0.0, AG-8.22): how many secrets and registries a hosted tenant may have. Null in each is unlimited.
    /// </summary>
    internal static class VaultEntitlementsSchema
    {
        internal const int Version = 272;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add secret and registry entitlements")
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_secrets", SchemaColumnTypeEnum.Integer))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_registries", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
