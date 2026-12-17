namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Migration 160 (2.0.0, for AG-1.5): captain_allowed_duties, the duties a captain may take. A captain with no row takes
    /// any duty, as a captain with no allowed personas did.
    /// </summary>
    internal static class CaptainAllowedDutiesSchema
    {
        internal const int Version = 160;

        internal const string Table = "captain_allowed_duties";

        /// <summary>
        /// Clears the duties of the captain @id once its row is gone. The table has no foreign key, so a delete of a captain
        /// runs this after its own statement.
        /// </summary>
        internal const string ClearDeletedSql = "DELETE FROM captain_allowed_duties WHERE captain_id = @id AND NOT EXISTS (SELECT 1 FROM captains WHERE id = @id);";

        /// <summary>The duties of a captain row as a JSON array, for a SELECT from captains on SQLite.</summary>
        internal const string SelectSqlite = "COALESCE((SELECT json_group_array(d.duty) FROM captain_allowed_duties d WHERE d.captain_id=captains.id),'[]') AS allowed_duties_json";

        /// <summary>The duties of a captain row as a JSON array, for a SELECT from captains on PostgreSQL.</summary>
        internal const string SelectPostgresql = "COALESCE((SELECT json_agg(d.duty)::text FROM captain_allowed_duties d WHERE d.captain_id=captains.id),'[]') AS allowed_duties_json";

        /// <summary>Stores the duties in @allowed_duties for the captain @id on SQLite.</summary>
        internal const string InsertSqlite = " INSERT INTO captain_allowed_duties (captain_id, duty, tenant_id) SELECT @id, value, @tenant_id FROM json_each(@allowed_duties) WHERE " + _SameSessionSqlite + ";";

        /// <summary>Stores the duties in @allowed_duties for the captain @id on PostgreSQL.</summary>
        internal const string InsertPostgresql = " INSERT INTO captain_allowed_duties (captain_id, duty, tenant_id) SELECT @id, value, @tenant_id FROM jsonb_array_elements_text(CAST(@allowed_duties AS JSONB)) WHERE " + _SameSessionPostgresql + ";";

        /// <summary>Replaces the duties of the captain @id on SQLite, when the update of its row applied.</summary>
        internal const string ReplaceSqlite = " DELETE FROM captain_allowed_duties WHERE captain_id = @id AND " + _SameSessionSqlite + ";" + InsertSqlite;

        /// <summary>Replaces the duties of the captain @id on PostgreSQL, when the update of its row applied.</summary>
        internal const string ReplacePostgresql = " DELETE FROM captain_allowed_duties WHERE captain_id = @id AND " + _SameSessionPostgresql + ";" + InsertPostgresql;

        private const string _SameSessionSqlite = "EXISTS (SELECT 1 FROM captains c WHERE c.id = @id AND ((c.current_session_id IS NULL AND @current_session_id IS NULL) OR c.current_session_id = @current_session_id))";

        private const string _SameSessionPostgresql = "EXISTS (SELECT 1 FROM captains c WHERE c.id = @id AND ((c.current_session_id IS NULL AND CAST(@current_session_id AS TEXT) IS NULL) OR c.current_session_id = @current_session_id))";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the duties a captain may take")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text)
            }, "captain_id", "duty"))
            .CreateIndex(new SchemaIndex("idx_captain_allowed_duties_tenant", Table, false, "tenant_id"));

        /// <summary>
        /// The duties of a captain as the JSON array the statements above store.
        /// </summary>
        internal static string Write(Captain captain)
        {
            return JsonSerializer.Serialize(captain.AllowedDuties);
        }

        /// <summary>
        /// Read the duties of a captain row. A stored duty this version does not know keeps the captain limited: it counts
        /// as General.
        /// </summary>
        internal static void Read(DbDataReader reader, Captain captain)
        {
            List<string> stored = JsonSerializer.Deserialize<List<string>>(CaptainTargetColumns.Text(reader, "allowed_duties_json") ?? "[]") ?? new List<string>();
            captain.AllowedDuties = stored.Select(name => Enum.TryParse<DutyEnum>(name, true, out DutyEnum duty) ? duty : DutyEnum.General).OrderBy(duty => duty).ToList();
        }

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
