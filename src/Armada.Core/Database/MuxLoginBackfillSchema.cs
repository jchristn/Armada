namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 145 (ML-2.6): fold the Mux captain option <c>configDirectory</c> (in <c>captains.runtime_options_json</c>)
    /// into runtime logins. One <c>runtime_logins</c> row (mode ConfigDirectory, status Unverified) is created per distinct
    /// tenant, launch host (<c>usage_capture_harbor_id</c>, null for the Admiral host) and directory among Mux captains that
    /// have no login yet, and those captains are bound to it. The option itself is left in place and is still read for
    /// one release (a bound Mux captain whose option names its login directory launches unchanged); it is deprecated in
    /// archive/DEPRECATION.md. A new login is named "Mux " plus the end of its directory and a short random suffix, so two
    /// directories never collide on the unique name index; operators can rename it. Idempotent: a directory that already
    /// has a Mux login on that host is reused, and bound captains are never rebound.
    /// </summary>
    internal static class MuxLoginBackfillSchema
    {
        internal const int Version = 145;

        private const string _Note = "Created by the 1.6.0 upgrade from the Mux config directory option of its captains.";

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Create a Mux runtime login per distinct captain config directory and bind those captains";
            string directory;
            string id;
            string name;
            string now;
            string falseValue = "0";
            string trueValue = "1";
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                    directory = "TRIM(COALESCE(json_extract(CASE WHEN json_valid(c.runtime_options_json) THEN c.runtime_options_json ELSE '{}' END, '$.configDirectory'), json_extract(CASE WHEN json_valid(c.runtime_options_json) THEN c.runtime_options_json ELSE '{}' END, '$.ConfigDirectory'), ''))";
                    id = "'rlg_' || lower(hex(randomblob(12)))";
                    name = "'Mux ' || substr(d.dir, -51) || ' ' || lower(hex(randomblob(4)))";
                    now = "strftime('%Y-%m-%dT%H:%M:%fZ', 'now')";
                    break;
                case DatabaseTypeEnum.Postgresql:
                    directory = "TRIM(COALESCE(CASE WHEN c.runtime_options_json LIKE '{%' THEN c.runtime_options_json::jsonb->>'configDirectory' END, CASE WHEN c.runtime_options_json LIKE '{%' THEN c.runtime_options_json::jsonb->>'ConfigDirectory' END, ''))";
                    id = "'rlg_' || substr(md5(random()::text || clock_timestamp()::text || d.dir), 1, 24)";
                    name = "'Mux ' || right(d.dir, 51) || ' ' || substr(md5(random()::text), 1, 8)";
                    now = "(NOW() AT TIME ZONE 'UTC')";
                    falseValue = "FALSE";
                    trueValue = "TRUE";
                    break;
                case DatabaseTypeEnum.SqlServer:
                    directory = "LTRIM(RTRIM(COALESCE(CASE WHEN ISJSON(c.runtime_options_json) = 1 THEN JSON_VALUE(c.runtime_options_json, '$.configDirectory') END, CASE WHEN ISJSON(c.runtime_options_json) = 1 THEN JSON_VALUE(c.runtime_options_json, '$.ConfigDirectory') END, '')))";
                    id = "'rlg_' + LOWER(LEFT(REPLACE(CONVERT(VARCHAR(36), NEWID()), '-', ''), 24))";
                    name = "'Mux ' + RIGHT(d.dir, 51) + ' ' + LOWER(LEFT(REPLACE(CONVERT(VARCHAR(36), NEWID()), '-', ''), 8))";
                    now = "SYSUTCDATETIME()";
                    break;
                case DatabaseTypeEnum.Mysql:
                    directory = "TRIM(COALESCE(CASE WHEN JSON_VALID(c.runtime_options_json) THEN JSON_UNQUOTE(JSON_EXTRACT(c.runtime_options_json, '$.configDirectory')) END, CASE WHEN JSON_VALID(c.runtime_options_json) THEN JSON_UNQUOTE(JSON_EXTRACT(c.runtime_options_json, '$.ConfigDirectory')) END, ''))";
                    id = "CONCAT('rlg_', LEFT(REPLACE(UUID(), '-', ''), 24))";
                    name = "CONCAT('Mux ', RIGHT(d.dir, 51), ' ', LEFT(MD5(CONCAT(RAND(), d.dir)), 8))";
                    now = "UTC_TIMESTAMP(6)";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }

            string hostKey = "COALESCE(d.harbor_id, '')";
            string sameTenant = "((r.tenant_id IS NULL AND d.tenant_id IS NULL) OR r.tenant_id = d.tenant_id)";
            string sameHost = "r.host_key = " + hostKey;

            // A derived table per (tenant, host, directory) so each distinct directory gets one new id.
            string distinct = "SELECT DISTINCT c.tenant_id AS tenant_id, c.usage_capture_harbor_id AS harbor_id, " + directory + " AS dir "
                + "FROM captains c WHERE c.runtime = 'Mux' AND c.login_id IS NULL AND c.runtime_options_json IS NOT NULL";

            string insert = "INSERT INTO runtime_logins (id, tenant_id, user_id, name, runtime, harbor_id, host_key, host_platform, mode, config_directory, has_api_key, "
                + "status, renewal_failure_streak, notes, active, created_utc, last_update_utc) "
                + "SELECT " + id + ", d.tenant_id, NULL, " + name + ", 'Mux', d.harbor_id, " + hostKey + ", 'Unknown', 'ConfigDirectory', d.dir, " + falseValue + ", "
                + "'Unverified', 0, '" + _Note + "', " + trueValue + ", " + now + ", " + now + " "
                + "FROM (" + distinct + ") d "
                + "WHERE d.dir <> '' AND LENGTH_FN(d.dir) <= 1024 "
                + "AND NOT EXISTS (SELECT 1 FROM runtime_logins r WHERE r.runtime = 'Mux' AND " + sameTenant + " AND " + sameHost + " AND r.config_directory = d.dir);";
            insert = insert.Replace("LENGTH_FN", provider == DatabaseTypeEnum.SqlServer ? "LEN" : (provider == DatabaseTypeEnum.Mysql ? "CHAR_LENGTH" : "LENGTH"));

            // Bind each unbound Mux captain to the login of its tenant, host and directory.
            string captainDirectory = directory.Replace("c.runtime_options_json", "captains.runtime_options_json");
            string bind = "UPDATE captains SET login_id = (SELECT MIN(r.id) FROM runtime_logins r WHERE r.runtime = 'Mux' AND r.mode = 'ConfigDirectory' "
                + "AND ((r.tenant_id IS NULL AND captains.tenant_id IS NULL) OR r.tenant_id = captains.tenant_id) "
                + "AND r.host_key = COALESCE(captains.usage_capture_harbor_id, '') AND r.config_directory = " + captainDirectory + ") "
                + "WHERE runtime = 'Mux' AND login_id IS NULL AND runtime_options_json IS NOT NULL "
                + "AND EXISTS (SELECT 1 FROM runtime_logins r WHERE r.runtime = 'Mux' AND r.mode = 'ConfigDirectory' "
                + "AND ((r.tenant_id IS NULL AND captains.tenant_id IS NULL) OR r.tenant_id = captains.tenant_id) "
                + "AND r.host_key = COALESCE(captains.usage_capture_harbor_id, '') AND r.config_directory = " + captainDirectory + ");";

            if (provider == DatabaseTypeEnum.Mysql)
            {
                // MySQL cannot read the table it updates in a subquery: join through a derived copy of the logins instead.
                bind = "UPDATE captains c JOIN (SELECT r.tenant_id, r.host_key, r.config_directory, MIN(r.id) AS id FROM runtime_logins r "
                    + "WHERE r.runtime = 'Mux' AND r.mode = 'ConfigDirectory' GROUP BY r.tenant_id, r.host_key, r.config_directory) l "
                    + "ON ((l.tenant_id IS NULL AND c.tenant_id IS NULL) OR l.tenant_id = c.tenant_id) AND l.host_key = COALESCE(c.usage_capture_harbor_id, '') "
                    + "AND l.config_directory = " + directory + " "
                    + "SET c.login_id = l.id WHERE c.runtime = 'Mux' AND c.login_id IS NULL AND c.runtime_options_json IS NOT NULL;";
            }

            return new SchemaMigration(Version, description, insert, bind);
        }
    }
}
