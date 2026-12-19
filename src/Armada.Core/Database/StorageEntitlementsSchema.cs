namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 247 (2.0.0, AG-6.17): the storage a hosted tenant's artifacts and scratch workspaces may use, and the tool
    /// servers it may register. Null in each is unlimited.
    /// </summary>
    internal static class StorageEntitlementsSchema
    {
        internal const int Version = 247;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add artifact and scratch storage and tool server entitlements")
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_artifact_storage_bytes", SchemaColumnTypeEnum.BigInteger))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_scratch_storage_bytes", SchemaColumnTypeEnum.BigInteger))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_tool_servers", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
