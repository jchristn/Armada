namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 311 (2.0.0, AG-5.13): the cost a harness last reported for a whole session, so a turn that continues it is
    /// charged only what it added.
    /// </summary>
    internal static class SessionCostSchema
    {
        internal const int Version = 311;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the reported cost to run sessions")
            .AddColumn(SessionContinuitySchema.Table, new SchemaColumn("reported_cost_usd", SchemaColumnTypeEnum.Decimal));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
