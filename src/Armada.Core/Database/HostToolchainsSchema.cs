namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 294 (2.0.0, AG-8.17): host_toolchains, the tools that publishing relies on, as each host reports them.
    /// </summary>
    internal static class HostToolchainsSchema
    {
        internal const int Version = 294;

        internal const string Table = "host_toolchains";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add host toolchains")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("host_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tool", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("host_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("available", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("tool_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("probed_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "host_id", "tool"))
            .CreateIndex(new SchemaIndex("idx_host_toolchains_tenant", Table, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
