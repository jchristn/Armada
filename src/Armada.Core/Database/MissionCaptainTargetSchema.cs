namespace Armada.Core.Database
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 146 (archive/MULTIPLE_HARNESS_LOGINS_PLAN.md ML-5.2, ML-5.8, ML-5.10): the mission's captain target as typed
    /// columns on missions (captain_target_kind, _captain_id, _login_id, _runtime, _model, _strategy, _strict, _source)
    /// and the escalated-from login (escalated_from_login_id); the explained target, strategy and chosen login on
    /// captain_selection_decisions; and the login and loss reason on captain_selection_candidates. Every column is
    /// nullable; rows stored earlier read as no target, the server strategy and no login, exactly as in 1.5.0.
    /// </summary>
    internal static class MissionCaptainTargetSchema
    {
        internal const int Version = 146;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add typed captain target columns to missions and explained targets and logins to captain selection decisions";
            string id = SchemaColumnSql.Text(provider, 256);
            string shortText = SchemaColumnSql.Text(provider, 64);
            string model = SchemaColumnSql.Text(provider, 1024);
            string reason = SchemaColumnSql.Text(provider, 512);
            string integer = SchemaColumnSql.Integer(provider);
            List<string> statements = new List<string>
            {
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_kind", shortText),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_captain_id", id),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_login_id", id),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_runtime", shortText),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_model", model),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_strategy", shortText),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_strict", integer),
                SchemaColumnSql.AddColumn(provider, "missions", "captain_target_source", shortText),
                SchemaColumnSql.AddColumn(provider, "missions", "escalated_from_login_id", id),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_kind", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_captain_id", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_login_id", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_runtime", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_model", model),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_strict", integer),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "target_source", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "effective_strategy", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "strategy_source", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "selected_login_id", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "selected_band", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "selected_available_percent", SchemaColumnSql.Percent(provider)),
                SchemaColumnSql.AddColumn(provider, "captain_selection_decisions", "selected_routing_bucket", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_candidates", "login_id", shortText),
                SchemaColumnSql.AddColumn(provider, "captain_selection_candidates", "loss_reason_code", reason)
            };
            return new SchemaMigration(Version, description, statements.ToArray())
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.ColumnExists(provider, "captain_selection_candidates", "loss_reason_code")
            };
        }
    }
}
