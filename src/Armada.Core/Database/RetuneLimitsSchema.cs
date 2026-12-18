namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 214 (2.0.0, AG-3.6, AG-3.7, AG-3.16): what a person locked against retuning (employee_locks), the battery
    /// packs a person approved to judge a retune (evaluation_set_approvals), the count per period and the trial rule of a
    /// Retune authority item, and the daily shadow replays a hosted tenant may run.
    /// </summary>
    internal static class RetuneLimitsSchema
    {
        internal const int Version = 214;

        internal const string LocksTable = "employee_locks";

        internal const string ApprovalsTable = "evaluation_set_approvals";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add retune locks, evaluation sets and retune limits")
            .CreateTable(new SchemaTable(LocksTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("field", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("locked_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "field"))
            .CreateIndex(new SchemaIndex("idx_employee_locks_tenant", LocksTable, false, "tenant_id"))
            .CreateTable(new SchemaTable(ApprovalsTable, new[]
            {
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("pack_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("approved_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "tenant_id", "pack_id"))
            .AddColumn("employee_authority_items", new SchemaColumn("retune_limit", SchemaColumnTypeEnum.Integer))
            .AddColumn("employee_authority_items", new SchemaColumn("retune_period_hours", SchemaColumnTypeEnum.Integer))
            .AddColumn("employee_authority_items", new SchemaColumn("trial_required", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(HostedTenancySchema.EntitlementsTable, new SchemaColumn("max_shadow_replays_per_day", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
