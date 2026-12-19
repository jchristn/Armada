namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 255 (2.0.0, AG-7.18): carries stored signals over as events (see <see cref="SignalCarryStep"/>). The closing
    /// phase then drops the signals table.
    /// </summary>
    internal static class SignalCarrySchema
    {
        internal const int Version = 255;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Carry signals over as events")
            .DataStep(new SignalCarryStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
