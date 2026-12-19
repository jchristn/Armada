namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 305 (2.0.0, AG-9.1): gives the missions written before their organization, objective and trigger were stored
    /// those values, and the rows about them too. It adds no column.
    /// </summary>
    internal static class AttributionBackfillSchema
    {
        internal const int Version = 305;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Fill in the organization, the objective and the trigger of earlier work").DataStep(new AttributionBackfillDataStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
