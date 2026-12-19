namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 287 (2.0.0, AG-8.10, AG-8.12): release_packages, the files a release built, with the hashes the Judge passed and the registry each goes to.
    /// </summary>
    internal static class ReleasePackagesSchema
    {
        internal const int Version = 287;

        internal const string Table = "release_packages";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the packages of a release")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("ordinal", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("registry_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("file_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("artifact_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sha256", SchemaColumnTypeEnum.Text),
                new SchemaColumn("digest", SchemaColumnTypeEnum.Text),
                new SchemaColumn("size_bytes", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("publish_intent_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("verified", SchemaColumnTypeEnum.Integer, nullable: false)
            }, "release_id", "ordinal"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
