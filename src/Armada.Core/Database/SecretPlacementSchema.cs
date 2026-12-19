namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 270 (2.0.0, AG-8.1, AG-8.2): where a secret's value is (the Admiral, one Harbor's host, or a provider), when
    /// it expires, and secret_value_changes, who replaced a value and when. A change row never holds a value. Reveals gain the
    /// Harbor that showed a value to the person at that machine.
    /// </summary>
    internal static class SecretPlacementSchema
    {
        internal const int Version = 270;

        internal const string ChangesTable = "secret_value_changes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add where a secret lives, its expiry and its history")
            .AddColumn(SecretsSchema.Table, new SchemaColumn("provider", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Stored'"))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("reference_key", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("reference_field", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("expiry_stage", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'None'"))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_lifetime_seconds", SchemaColumnTypeEnum.Integer))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_arguments", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_revoke_command", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_revoke_arguments", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_subject_provider", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_subject_key", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_audience", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_scope", SchemaColumnTypeEnum.Text))
            .AddColumn(SecretsSchema.Table, new SchemaColumn("lease_revocation_url", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_secrets_harbor", SecretsSchema.Table, false, "harbor_id"))
            .CreateIndex(new SchemaIndex("idx_secrets_expires", SecretsSchema.Table, false, "tenant_id", "expires_utc"))
            .CreateTable(new SchemaTable(ChangesTable, new[]
            {
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("change_number", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("set_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("set_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "secret_id", "change_number"))
            .CreateIndex(new SchemaIndex("idx_secret_value_changes_tenant", ChangesTable, false, "tenant_id", "set_utc"))
            .AddColumn(RevealsSchema.Table, new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text))
            .DataStep(new SecretHistoryStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
