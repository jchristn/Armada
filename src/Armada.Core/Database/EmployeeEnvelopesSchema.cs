namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 241 (2.0.0, AG-6.1): employee_envelopes, the largest task an employee does reliably, per duty and tier
    /// or per captain target. One row per employee and scope key (the duty, tier and target written as one key).
    /// </summary>
    internal static class EmployeeEnvelopesSchema
    {
        internal const int Version = 241;

        internal const string Table = "employee_envelopes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee envelopes")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tier", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_runtime", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_model", SchemaColumnTypeEnum.Text),
                new SchemaColumn("max_files", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_steps", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_context_tokens", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("capabilities", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("set_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("set_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "scope_key"))
            .CreateIndex(new SchemaIndex("idx_employee_envelopes_tenant", Table, false, "tenant_id", "employee_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
