namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 263 (2.0.0, AG-7.12): what a guard event was about, the escalation it raised and the acts that led to it.
    /// </summary>
    internal static class GuardEventChainSchema
    {
        internal const int Version = 263;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the chain of acts to guard events")
            .AddColumn("guard_events", new SchemaColumn("subject", SchemaColumnTypeEnum.Text))
            .AddColumn("guard_events", new SchemaColumn("other_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("guard_events", new SchemaColumn("escalation_id", SchemaColumnTypeEnum.Text))
            .AddColumn("guard_events", new SchemaColumn("chain", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
