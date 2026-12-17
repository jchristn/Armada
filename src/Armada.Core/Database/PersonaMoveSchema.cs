namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 162 (2.0.0, AG-1.5): personas become employees. See <see cref="PersonaMoveStep"/>.
    /// </summary>
    internal static class PersonaMoveSchema
    {
        internal const int Version = 162;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Move personas, their references and the captains' allowed personas to employees and duties")
            .DataStep(new PersonaMoveStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
