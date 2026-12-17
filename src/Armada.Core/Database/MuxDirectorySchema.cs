namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 163 (2.0.0, AG-1.5): the Mux config directories left in captain options become runtime logins. See
    /// <see cref="MuxDirectoryStep"/>.
    /// </summary>
    internal static class MuxDirectorySchema
    {
        internal const int Version = 163;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Turn the Mux config directories left in captain options into runtime logins")
            .DataStep(new MuxDirectoryStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
