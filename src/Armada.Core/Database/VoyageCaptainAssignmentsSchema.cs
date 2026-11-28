namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 149 (MULTIPLE_HARNESS_LOGINS_PLAN.md ML-5.3, ML-0.10): the voyage_captain_assignments child table (one
    /// ordered row per persona assignment: persona, captain_id, login_id, runtime, model, strategy, fallback_tier,
    /// strict_captain, prompt_variant), backfilled from voyages.captain_overrides_json. Routing reads the rows and falls
    /// back to the JSON column for a voyage with none; new voyages write only the rows. The JSON column is deprecated and
    /// dropped in a later release.
    /// </summary>
    internal static class VoyageCaptainAssignmentsSchema
    {
        internal const int Version = 149;

        internal const string Table = "voyage_captain_assignments";

        private const string _Columns = "voyage_id, assignment_order, persona, captain_id, fallback_tier, strict_captain, prompt_variant";

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add the voyage captain assignment child table and backfill it from captain_overrides_json";
            string create;
            string backfill;
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                    create = Create("CREATE TABLE IF NOT EXISTS", "TEXT", "TEXT", "TEXT", "INTEGER");
                    backfill = "INSERT INTO " + Table + " (" + _Columns + ") "
                        + "SELECT v.id, CAST(j.key AS INTEGER), COALESCE(json_extract(j.value, '$.Persona'), 'Worker'), json_extract(j.value, '$.CaptainId'), "
                        + "json_extract(j.value, '$.FallbackTier'), CASE WHEN json_extract(j.value, '$.StrictCaptain') = 1 THEN 1 ELSE 0 END, json_extract(j.value, '$.PromptVariant') "
                        + "FROM voyages v, json_each(CASE WHEN json_valid(v.captain_overrides_json) AND json_type(v.captain_overrides_json) = 'array' THEN v.captain_overrides_json ELSE '[]' END) j "
                        + "WHERE v.captain_overrides_json IS NOT NULL AND json_type(j.value) = 'object' "
                        + "AND NOT EXISTS (SELECT 1 FROM " + Table + " a WHERE a.voyage_id = v.id);";
                    break;
                case DatabaseTypeEnum.Postgresql:
                    create = Create("CREATE TABLE IF NOT EXISTS", "TEXT", "TEXT", "TEXT", "INTEGER");
                    backfill = "INSERT INTO " + Table + " (" + _Columns + ") "
                        + "SELECT v.id, (e.ord - 1)::INTEGER, COALESCE(e.value->>'Persona', 'Worker'), e.value->>'CaptainId', e.value->>'FallbackTier', "
                        + "CASE WHEN e.value->>'StrictCaptain' = 'true' THEN 1 ELSE 0 END, e.value->>'PromptVariant' "
                        + "FROM voyages v CROSS JOIN LATERAL jsonb_array_elements(CASE WHEN v.captain_overrides_json LIKE '[%' THEN v.captain_overrides_json::jsonb ELSE '[]'::jsonb END) WITH ORDINALITY AS e(value, ord) "
                        + "WHERE v.captain_overrides_json IS NOT NULL AND jsonb_typeof(e.value) = 'object' "
                        + "AND NOT EXISTS (SELECT 1 FROM " + Table + " a WHERE a.voyage_id = v.id);";
                    break;
                case DatabaseTypeEnum.SqlServer:
                    create = "IF OBJECT_ID('" + Table + "', 'U') IS NULL " + Create("CREATE TABLE", "NVARCHAR(450)", "NVARCHAR(64)", "NVARCHAR(1024)", "INT");
                    backfill = "INSERT INTO " + Table + " (" + _Columns + ") "
                        + "SELECT v.id, CAST(j.[key] AS INT), COALESCE(JSON_VALUE(j.[value], '$.Persona'), 'Worker'), JSON_VALUE(j.[value], '$.CaptainId'), "
                        + "JSON_VALUE(j.[value], '$.FallbackTier'), CASE WHEN JSON_VALUE(j.[value], '$.StrictCaptain') = 'true' THEN 1 ELSE 0 END, JSON_VALUE(j.[value], '$.PromptVariant') "
                        + "FROM voyages v CROSS APPLY OPENJSON(CASE WHEN ISJSON(v.captain_overrides_json) = 1 THEN v.captain_overrides_json ELSE '[]' END) j "
                        + "WHERE v.captain_overrides_json IS NOT NULL AND j.[type] = 5 "
                        + "AND NOT EXISTS (SELECT 1 FROM " + Table + " a WHERE a.voyage_id = v.id);";
                    break;
                case DatabaseTypeEnum.Mysql:
                    create = Create("CREATE TABLE IF NOT EXISTS", "VARCHAR(450)", "VARCHAR(64)", "VARCHAR(1024)", "INT");
                    backfill = "INSERT INTO " + Table + " (" + _Columns + ") "
                        + "SELECT v.id, j.ord - 1, COALESCE(j.persona, 'Worker'), j.captain_id, j.fallback_tier, CASE WHEN j.strict_captain = 'true' THEN 1 ELSE 0 END, j.prompt_variant "
                        + "FROM voyages v, JSON_TABLE(CASE WHEN JSON_VALID(v.captain_overrides_json) THEN v.captain_overrides_json ELSE '[]' END, '$[*]' COLUMNS ("
                        + "ord FOR ORDINALITY, persona VARCHAR(450) PATH '$.Persona', captain_id VARCHAR(1024) PATH '$.CaptainId', "
                        + "fallback_tier VARCHAR(64) PATH '$.FallbackTier', strict_captain VARCHAR(16) PATH '$.StrictCaptain', prompt_variant VARCHAR(64) PATH '$.PromptVariant')) AS j "
                        + "WHERE v.captain_overrides_json IS NOT NULL "
                        + "AND NOT EXISTS (SELECT 1 FROM " + Table + " a WHERE a.voyage_id = v.id);";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }

            return new SchemaMigration(Version, description, new string[] { create, backfill })
            {
                AlreadyAppliedCheckSql = SchemaColumnSql.TableExists(provider, Table)
            };
        }

        private static string Create(string create, string idType, string enumType, string matchType, string intType)
        {
            return create + " " + Table + " ("
                + "voyage_id " + idType + " NOT NULL, "
                + "assignment_order " + intType + " NOT NULL, "
                + "persona " + matchType + " NOT NULL, "
                + "captain_id " + matchType + " NULL, "
                + "login_id " + matchType + " NULL, "
                + "runtime " + enumType + " NULL, "
                + "model " + matchType + " NULL, "
                + "strategy " + enumType + " NULL, "
                + "fallback_tier " + enumType + " NULL, "
                + "strict_captain " + intType + " NOT NULL DEFAULT 0, "
                + "prompt_variant " + enumType + " NULL, "
                + "PRIMARY KEY (voyage_id, assignment_order), "
                + "FOREIGN KEY (voyage_id) REFERENCES voyages(id) ON DELETE CASCADE);";
        }
    }
}
