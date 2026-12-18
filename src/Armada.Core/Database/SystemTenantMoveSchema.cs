namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 210 (2.0.0): what the 1.x API key created as system@armada in the tenant ten_system moves to the tenant
    /// default, where the people who sign in work. See <see cref="SystemTenantMoveStep"/>.
    /// </summary>
    internal static class SystemTenantMoveSchema
    {
        internal const int Version = 210;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Move the records of the 1.x API key from ten_system to default")
            .DataStep(new SystemTenantMoveStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
