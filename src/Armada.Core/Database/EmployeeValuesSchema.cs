namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 165 (2.0.0, AG-1.9): stored values that say persona, or escalation for the captain ladder, take their new
    /// names, and every row that names an employee gets its duty. <see cref="EmployeeValuesDataStep"/> does the rewrite.
    /// </summary>
    internal static class EmployeeValuesSchema
    {
        internal const int Version = 165;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Rewrite the stored persona and captain escalation values and fill in the duties")
            .DataStep(new EmployeeValuesDataStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
