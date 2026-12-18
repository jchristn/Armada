namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 173 (2.0.0, AG-2.6): credentials are found by the hash of their value and gain a kind, a scope, an expiry,
    /// the client that opened a session, an encrypted copy and the hash of a device's elevation secret. The closing phase
    /// drops <c>bearer_token</c> (<see cref="SchemaRemovals"/>).
    /// </summary>
    internal static class CredentialHashSchema
    {
        internal const int Version = 173;

        internal const string Table = "credentials";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Find credentials by the hash of their value")
            .AddColumn(Table, new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Personal'"))
            .AddColumn(Table, new SchemaColumn("scope", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(Table, new SchemaColumn("client", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("token_hash", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("encrypted_token", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("elevation_secret_hash", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("issued_before_upgrade", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(Table, new SchemaColumn("last_used_utc", SchemaColumnTypeEnum.Timestamp))
            .DataStep(new CredentialHashStep())
            .CreateIndex(new SchemaIndex("idx_credentials_token_hash", Table, true, "token_hash"))
            .CreateIndex(new SchemaIndex("idx_credentials_kind_expires", Table, false, "kind", "expires_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
