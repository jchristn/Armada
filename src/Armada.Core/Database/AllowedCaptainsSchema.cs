namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 193 (2.0.0, AG-2.17): the captains of an allowed set. A set is written once, when work is dispatched, and
    /// voyages and missions name it by its id. A set without rows
    /// allows no captain.
    /// </summary>
    internal static class AllowedCaptainsSchema
    {
        internal const int Version = 193;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add allowed captains")
            .CreateTable(new SchemaTable("allowed_captains", new[]
            {
                new SchemaColumn("set_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "set_id", "captain_id"))
            .CreateIndex(new SchemaIndex("idx_allowed_captains_tenant", "allowed_captains", false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
