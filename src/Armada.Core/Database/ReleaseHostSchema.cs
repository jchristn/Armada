namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 296 (2.0.0, AG-8.22): the Harbor that a release is built and published on, or null for the Admiral's own computer.
    /// </summary>
    internal static class ReleaseHostSchema
    {
        internal const int Version = 296;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the host of a release")
            .AddColumn("release_runs", new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
