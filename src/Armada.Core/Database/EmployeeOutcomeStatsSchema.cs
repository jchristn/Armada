namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 159 (2.0.0, for AG-1.14): employee_outcome_stats, the track record of an employee per duty, captain, model
    /// and revision. A key part that is not known is an empty string, because a key column cannot be null. profile_key is the
    /// model's identity key (ModelProfileRules.IdentityKey) and model is its name for display. The counts are exact. The
    /// weights are the same sums with each outcome halved every half_life_days up to weighted_at_utc, from which a reader
    /// ages them to the present.
    /// </summary>
    internal static class EmployeeOutcomeStatsSchema
    {
        internal const int Version = 159;

        internal const string Table = "employee_outcome_stats";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee outcome stats")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("profile_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("model", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sample_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("success_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("no_op_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("tool_valid_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("repair_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("judged_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("judge_pass_count", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("sample_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("success_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("no_op_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("tool_valid_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("repair_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("judged_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("judge_pass_weight", SchemaColumnTypeEnum.Decimal, nullable: false, defaultSql: "0"),
                new SchemaColumn("half_life_days", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("weighted_at_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("first_outcome_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_outcome_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "duty", "captain_id", "profile_key", "revision_id"))
            .CreateIndex(new SchemaIndex("idx_employee_outcome_stats_tenant_duty", Table, false, "tenant_id", "duty"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
