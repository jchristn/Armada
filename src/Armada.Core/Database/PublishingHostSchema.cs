namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 278 (2.0.0, AG-8.8): whether a Harbor is a publishing host, which work that receives no secret stays away from.
    /// </summary>
    internal static class PublishingHostSchema
    {
        internal const int Version = 278;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the publishing host mark of a Harbor")
            .AddColumn("harbors", new SchemaColumn("publishing_host", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
