namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 326 (2.2.0, FX-01): a dock whose release was asked for but not confirmed keeps when that was, why a leased dock
    /// may go, how often it was tried and what went wrong. Null in every dock that is not being released, as in every row before it.
    /// </summary>
    internal static class DockReclaimSchema
    {
        internal const int Version = 326;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the pending release of docks")
            .AddColumn("docks", new SchemaColumn("reclaim_requested_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn("docks", new SchemaColumn("reclaim_reason", SchemaColumnTypeEnum.Text))
            .AddColumn("docks", new SchemaColumn("reclaim_attempts", SchemaColumnTypeEnum.Integer))
            .AddColumn("docks", new SchemaColumn("reclaim_last_error", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
