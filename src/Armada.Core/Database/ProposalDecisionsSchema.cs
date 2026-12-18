namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 203 (2.0.0, AG-2.14, AG-2.21): what a proposal waits for, what it is based on, who answered it and how, and the
    /// mission whose landing it asks for. A proposal of a run outside a conversation names none, so conversation_id may be
    /// null. The unique origin_key keeps one proposal for each landing.
    /// </summary>
    internal static class ProposalDecisionsSchema
    {
        internal const int Version = 203;

        private const string _Table = "proposals";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Store what a proposal waits for, what it is based on and how it was answered")
            .DataStep(new NullableColumnStep(_Table, "conversation_id"))
            .AddColumn(_Table, new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("authority_reason", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("missing_kind", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("reason_text", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("basis_kind", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("basis_reference", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("basis_value", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(_Table, new SchemaColumn("decided_client", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("decided_credential_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("decision_reason", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("granted_item_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("origin_key", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("diff_text", SchemaColumnTypeEnum.Text))
            .AddColumn(_Table, new SchemaColumn("files_changed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(_Table, new SchemaColumn("lines_added", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(_Table, new SchemaColumn("lines_removed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .CreateIndex(new SchemaIndex("idx_proposals_origin", _Table, true, "origin_key"))
            .CreateIndex(new SchemaIndex("idx_proposals_tenant_status", _Table, false, "tenant_id", "status", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_proposals_mission", _Table, false, "mission_id", "status"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
