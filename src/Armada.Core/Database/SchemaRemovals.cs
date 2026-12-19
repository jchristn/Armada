namespace Armada.Core.Database
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// The declared removals from the schema (AG-1.4, AG-1.6). <see cref="All"/> is the one list the closing phase
    /// (<see cref="SchemaClosingPhase"/>) drops at the end of an upgrade, after every migration and every verification.
    /// To remove a table or a column, add a line here: never drop it in a numbered migration, because a database that
    /// already recorded the migration would skip it. <c>Database.MigrationHygiene</c> reads its exceptions from this class
    /// and <c>Database.SchemaSource</c> compares with the shipped schema less <see cref="All"/>.
    /// </summary>
    internal static class SchemaRemovals
    {
        private const string _Rebuilt = "Every row was copied to the rebuilt table in the same transaction.";

        /// <summary>
        /// What the closing phase drops, in order. A table comes after the tables that refer to it. Names are the names
        /// after every rename.
        /// </summary>
        internal static readonly IReadOnlyList<SchemaRemoval> All = new List<SchemaRemoval>
        {
            SchemaRemoval.OfColumn("voyages", "captain_overrides_json", "AG-1.6", "The rows of voyage_captain_assignments replaced it.", "Migration 149, which every release the upgrade starts from has run, copied each entry to its own row."),
            SchemaRemoval.OfColumn("voyages", "auto_push", "AG-1.6", "The landing mode of the voyage or its vessel decides.", "Nothing read the column."),
            SchemaRemoval.OfColumn("voyages", "auto_create_pull_requests", "AG-1.6", "The landing mode of the voyage or its vessel decides.", "Nothing read the column."),
            SchemaRemoval.OfTable("persona_captain_priorities", "AG-1.6", "An employee holds its captain priorities.", "Every list equals the one of the persona's employee.", PersonaMoveVerification.Instance),
            SchemaRemoval.OfTable("persona_escalation_rungs", "AG-1.6", "An employee holds its ladder.", "Every ladder equals the one of the persona's employee.", PersonaMoveVerification.Instance),
            SchemaRemoval.OfTable("personas", "AG-1.6", "Employees replaced personas.", "Every persona has an employee with the same definition, and every row that names one has its id.", PersonaMoveVerification.Instance),
            SchemaRemoval.OfColumn("captains", "allowed_personas", "AG-1.6", "A captain is restricted to duties.", "Every restricted captain has the duties its list stands for, and at least one.", CaptainDutiesVerification.Instance),
            SchemaRemoval.OfColumn("captains", "preferred_persona", "AG-1.6", "An employee names the captains it prefers.", "The upgrade report lists every value."),
            SchemaRemoval.OfTable("tenant_create_requests", "AG-2.27", "The table idempotency_keys replaced it for every creating call.", "A row only mattered for the 24 hours in which a creation could be repeated, and could hold the credential the creation answered with."),
            SchemaRemoval.OfColumn("credentials", "bearer_token", "AG-2.6", "A credential is found by its hash.", "Every credential has the hash of its token and an encrypted copy, except the retired default token.", CredentialHashVerification.Instance),
            SchemaRemoval.OfColumn("vessels", "auto_approve", "AG-2.24", "Command rules replaced the switch.", "Every vessel whose switch was set has a rule for every command.", AutoApproveVerification.Instance),
            SchemaRemoval.OfColumn("conversations", "auto_approve", "AG-2.14", "The authority of the executive replaced the switch.", "The upgrade told the owner of every conversation whose switch was on.", ConversationAutoApproveVerification.Instance),
            SchemaRemoval.OfTable("planning_session_messages", "AG-3.17", "A conversation on a vessel replaced planning sessions.", "Every message is in the conversation that kept its session's id.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfTable("planning_sessions", "AG-3.17", "A conversation on a vessel replaced planning sessions.", "Every session has an archived conversation with its id, owned by the person who held it.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfTable("objective_refinement_messages", "AG-3.17", "A conversation focused on an objective replaced refinement sessions.", "Every message is in the conversation that kept its session's id.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfTable("objective_refinement_sessions", "AG-3.17", "A conversation focused on an objective replaced refinement sessions.", "Every session has an archived conversation with its id, owned by the person who held it.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfColumn("voyages", "source_planning_session_id", "AG-3.17", "A voyage names the conversation it came from.", "Every value is in source_conversation_id.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfColumn("voyages", "source_planning_message_id", "AG-3.17", "A voyage names the message it came from.", "Every value is in source_message_id."),
            SchemaRemoval.OfColumn("objectives", "planning_session_ids_json", "AG-3.17", "An objective lists its conversations.", "Every id is in conversation_ids_json.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfColumn("objectives", "refinement_session_ids_json", "AG-3.17", "An objective lists its conversations.", "Every id is in conversation_ids_json.", PlanningCarryVerification.Instance),
            SchemaRemoval.OfTable("signals", "AG-7.18", "Events and messages replaced signals.", "Every signal that no event repeats is an event. Job failures and mission outcomes were written beside an event.", SignalCarryVerification.Instance),
            SchemaRemoval.OfColumn("model_endpoints", "api_key", "AG-8.3", "The key is a secret of the vault.", "The secret each endpoint names opens to the value the column holds.", EntitySecretsVerification.Instance),
            SchemaRemoval.OfColumn("vessels", "github_token_override", "AG-8.3", "The token is a secret of the vault.", "The secret each vessel names opens to the value the column holds.", EntitySecretsVerification.Instance),
            SchemaRemoval.OfColumn("workflow_profiles", "required_secrets_json", "AG-8.23", "The inputs of a profile are structured references.", "Every profile's converted inputs equal what its column says.", WorkflowInputsVerification.Instance)
        };

        /// <summary>
        /// Columns, as table.column, that a migration of 2.0 let be empty. Nothing is lost by it.
        /// </summary>
        internal static readonly IReadOnlyList<string> Loosened = new List<string>
        {
            // AG-2.22: work that an employee started outside a conversation is tracked too (migration 202).
            "tracked_work.conversation_id"
        };

        /// <summary>
        /// Removals made by migrations up to 155. Those migrations never change, so this list is closed.
        /// </summary>
        internal static readonly IReadOnlyList<ShippedSchemaRemoval> Shipped = new List<ShippedSchemaRemoval>
        {
            new ShippedSchemaRemoval(8, DatabaseTypeEnum.Sqlite, SchemaRemoval.OfColumn("captains", "max_parallelism", "Migration 8", "Captains ran one mission each.", "Nothing read the column.")),
            Copy("fleets_old"),
            Copy("vessels_old"),
            Copy("captains_old"),
            Copy("voyages_old"),
            Copy("missions_old"),
            Copy("docks_old"),
            Copy("signals_old"),
            Copy("events_old"),
            Copy("merge_entries_old"),
            new ShippedSchemaRemoval(113, DatabaseTypeEnum.Sqlite, SchemaRemoval.OfColumn("captains", "usage_capture_enabled_legacy", "Migration 113", "SQLite cannot make a column nullable in place.", "The old flag was discarded on purpose: its false values were defaults, not choices.")),
            new ShippedSchemaRemoval(121, null, SchemaRemoval.OfColumn("vessels", "allow_concurrent_missions", "Migration 121", "Numeric limits replaced the flag.", "Migration 117 moved the flag into max_parallel_voyages and max_parallel_missions_per_voyage.")),
            new ShippedSchemaRemoval(121, null, SchemaRemoval.OfColumn("captains", "current_mission_id", "Migration 121", "A captain can run more than one mission.", "Missions name their captain.")),
            new ShippedSchemaRemoval(121, null, SchemaRemoval.OfColumn("captains", "current_dock_id", "Migration 121", "A captain can hold more than one dock.", "Docks name their captain."))
        };

        private static ShippedSchemaRemoval Copy(string table)
        {
            return new ShippedSchemaRemoval(15, DatabaseTypeEnum.Sqlite, SchemaRemoval.OfTable(table, "Migration 15", "The old copy of a table rebuilt with tenant keys.", _Rebuilt));
        }
    }
}
