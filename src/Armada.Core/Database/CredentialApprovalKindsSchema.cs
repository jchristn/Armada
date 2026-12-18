namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 178 (2.0.0, AG-2.4): credential_approval_kinds, the kinds of approval a person lent to a harness token of
    /// their own. One row for each kind, and for each vessel where the kind is narrowed. An empty vessel_id means any vessel,
    /// because a key column cannot be null. A token with no row may approve nothing.
    /// </summary>
    internal static class CredentialApprovalKindsSchema
    {
        internal const int Version = 178;

        internal const string Table = "credential_approval_kinds";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the approval kinds lent to a credential")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("credential_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("approval_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("lent_by_user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lent_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_used_utc", SchemaColumnTypeEnum.Timestamp)
            }, "credential_id", "approval_kind", "vessel_id"))
            .CreateIndex(new SchemaIndex("idx_credential_approval_kinds_tenant", Table, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
