namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// The manager that took a proposal on for its team (migration 209). The employee that asked is on the proposal already.
    /// </summary>
    internal static class ProposalTakenOnSchema
    {
        internal const int Version = 209;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Store which manager took a proposal on for its team")
            .AddColumn("proposals", new SchemaColumn("decided_by_employee_id", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
