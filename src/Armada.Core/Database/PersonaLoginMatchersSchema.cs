namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 147 (archive/MULTIPLE_HARNESS_LOGINS_PLAN.md ML-5.4): captain_id and login_id matcher columns on the persona
    /// captain priority and escalation ladder child tables (persona_captain_priorities, persona_escalation_rungs), and
    /// the persona selection strategy (personas.selection_strategy). Every column is nullable; rows stored earlier match
    /// every captain and login and keep the server strategy, exactly as in 1.5.0.
    /// </summary>
    internal static class PersonaLoginMatchersSchema
    {
        internal const int Version = 147;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add captain and login matchers to persona captain priorities and escalation rungs, and the persona selection strategy";
            string match = SchemaColumnSql.Text(provider, 1024);
            string[] statements = new string[]
            {
                SchemaColumnSql.AddColumn(provider, "persona_captain_priorities", "captain_id", match),
                SchemaColumnSql.AddColumn(provider, "persona_captain_priorities", "login_id", match),
                SchemaColumnSql.AddColumn(provider, "persona_escalation_rungs", "captain_id", match),
                SchemaColumnSql.AddColumn(provider, "persona_escalation_rungs", "login_id", match),
                SchemaColumnSql.AddColumn(provider, "personas", "selection_strategy", SchemaColumnSql.Text(provider, 64))
            };
            return new SchemaMigration(Version, description, statements)
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.ColumnExists(provider, "personas", "selection_strategy")
            };
        }
    }
}
