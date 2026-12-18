namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 188 (2.0.0, AG-2.29): a person's language, set from the first client they sign in with. Null until then,
    /// which employees read as English.
    /// </summary>
    internal static class UserLocaleSchema
    {
        internal const int Version = 188;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the language of a user")
            .AddColumn("users", new SchemaColumn("locale", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
