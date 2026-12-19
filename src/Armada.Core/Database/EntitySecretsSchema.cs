namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 271 (2.0.0, AG-8.3): the API key of a model endpoint and the GitHub token of a vessel are secrets of the vault.
    /// The closing phase drops the columns that held them in the clear, once each value opens from the vault again
    /// (<see cref="SchemaRemovals"/>).
    /// </summary>
    internal static class EntitySecretsSchema
    {
        internal const int Version = 271;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Move endpoint keys and vessel tokens into the vault")
            .AddColumn("model_endpoints", new SchemaColumn("api_key_secret_id", SchemaColumnTypeEnum.Text))
            .AddColumn("vessels", new SchemaColumn("github_token_secret_id", SchemaColumnTypeEnum.Text))
            .DataStep(new EntitySecretsStep())
            .CreateIndex(new SchemaIndex("idx_model_endpoints_api_key_secret", "model_endpoints", false, "api_key_secret_id"))
            .CreateIndex(new SchemaIndex("idx_vessels_github_token_secret", "vessels", false, "github_token_secret_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
