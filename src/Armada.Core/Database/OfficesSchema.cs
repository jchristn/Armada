namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 190 (2.0.0, AG-2.12): whose office a conversation is in, what it is about and whether the office may read it;
    /// office_members, who may talk to an executive and who may approve for it; and on a proposal the employee, the turn and
    /// the lineage that raised it. Flags are integers (0 or 1) on both providers.
    /// </summary>
    internal static class OfficesSchema
    {
        internal const int Version = 190;

        internal const string MembersTable = "office_members";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add office members, and the executive, focus and sharing of a conversation")
            .CreateTable(new SchemaTable(MembersTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("can_approve", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("added_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "user_id"))
            .CreateIndex(new SchemaIndex("idx_office_members_user", MembersTable, false, "tenant_id", "user_id"))
            .AddColumn("conversations", new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("conversations", new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text))
            .AddColumn("conversations", new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text))
            .AddColumn("conversations", new SchemaColumn("shared", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .CreateIndex(new SchemaIndex("idx_conversations_employee", "conversations", false, "tenant_id", "employee_id", "shared"))
            .AddColumn("proposals", new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("proposals", new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text))
            .AddColumn("proposals", new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_proposals_lineage", "proposals", false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
