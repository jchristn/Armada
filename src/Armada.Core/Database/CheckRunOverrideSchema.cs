namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 279 (2.0.0, AG-8.6): whether a check ran a command that its starter gave instead of the profile's. Such a check
    /// receives no secrets, and a retry runs the same command again. Null on runs of before 2.0.0.
    /// </summary>
    internal static class CheckRunOverrideSchema
    {
        internal const int Version = 279;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Say which check runs had a command override")
            .AddColumn("check_runs", new SchemaColumn("command_overridden", SchemaColumnTypeEnum.Integer, nullable: true));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
