namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 194 (2.0.0, AG-2.24): an employee has a command policy and rules of its own, and a command prompt remembers
    /// whose organization it came from, the call it was for, and when its run was parked.
    /// </summary>
    internal static class CommandPolicySchema
    {
        internal const int Version = 194;

        private const string _Requests = "cli_permission_requests";
        private const string _Rules = "cli_permission_rules";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Give employees a command policy and let command prompts wait without a process")
            .AddColumn("employees", new SchemaColumn("cli_permission_policy", SchemaColumnTypeEnum.Text))
            .AddColumn(_Rules, new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Requests, new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Requests, new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text))
            .AddColumn(_Requests, new SchemaColumn("input_key", SchemaColumnTypeEnum.Text))
            .AddColumn(_Requests, new SchemaColumn("parked_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn(_Requests, new SchemaColumn("applied_utc", SchemaColumnTypeEnum.Timestamp))
            .CreateIndex(new SchemaIndex("idx_cli_permission_rules_employee", _Rules, false, "employee_id"))
            .CreateIndex(new SchemaIndex("idx_cli_permission_requests_executive", _Requests, false, "executive_id", "status"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
