namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 264 (2.0.0, AG-7.16): the budgets that people set. The table is empty after an installation and after an
    /// upgrade. A freeze and a guard event name the budget that caused them.
    /// </summary>
    internal static class BudgetsSchema
    {
        internal const int Version = 264;

        internal const string Table = "budgets";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add budgets, and the budget behind a freeze and a guard event")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("measure", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("period", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("limit_micros", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("action", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("set_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("warned_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_budgets_key", Table, true, "tenant_id", "scope_kind", "scope_id", "measure", "login_id", "period", "action"))
            .AddColumn("freezes", new SchemaColumn("budget_id", SchemaColumnTypeEnum.Text))
            .AddColumn("guard_events", new SchemaColumn("budget_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_freezes_budget", "freezes", false, "budget_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
