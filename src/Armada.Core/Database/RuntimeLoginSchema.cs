namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 144 (archive/MULTIPLE_HARNESS_LOGINS_PLAN.md ML-1.3): the runtime_logins table, one row per vendor account on one
    /// host for one harness, and captains.login_id, the login a captain runs as. Additive with no backfill: existing
    /// captains keep a null login_id and stay on the host default login. The write-only API key is never stored; only
    /// has_api_key, api_key_preview and api_key_updated_utc are. host_key is the Harbor id, or the empty string for the
    /// Admiral host, so the unique (tenant_id, host_key, runtime, name) index treats the Admiral host as one value on
    /// every provider (a null harbor_id would compare as distinct on SQLite and PostgreSQL).
    /// </summary>
    internal static class RuntimeLoginSchema
    {
        internal const int Version = 144;

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            const string description = "Add runtime_logins and captains.login_id for multiple harness logins";
            string[] statements;
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                    statements = new string[]
                    {
                        "CREATE TABLE IF NOT EXISTS runtime_logins (id TEXT PRIMARY KEY, tenant_id TEXT NULL, user_id TEXT NULL, name TEXT NOT NULL, runtime TEXT NOT NULL, harbor_id TEXT NULL, host_key TEXT NOT NULL DEFAULT '', host_platform TEXT NOT NULL DEFAULT 'Unknown', mode TEXT NOT NULL, config_directory TEXT NULL, has_api_key INTEGER NOT NULL DEFAULT 0, api_key_preview TEXT NULL, api_key_updated_utc TEXT NULL, account_email TEXT NULL, account_organization TEXT NULL, account_plan TEXT NULL, status TEXT NOT NULL, status_detail TEXT NULL, login_expires_utc TEXT NULL, last_verified_utc TEXT NULL, last_renewed_utc TEXT NULL, last_renewal_attempt_utc TEXT NULL, last_renewal_outcome TEXT NULL, renewal_failure_streak INTEGER NOT NULL DEFAULT 0, max_concurrent_missions INTEGER NULL, notes TEXT NULL, active INTEGER NOT NULL DEFAULT 1, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL);",
                        "CREATE INDEX IF NOT EXISTS idx_runtime_logins_tenant_runtime ON runtime_logins(tenant_id, runtime);",
                        "CREATE INDEX IF NOT EXISTS idx_runtime_logins_tenant_harbor ON runtime_logins(tenant_id, harbor_id);",
                        "CREATE UNIQUE INDEX IF NOT EXISTS idx_runtime_logins_tenant_host_runtime_name ON runtime_logins(tenant_id, host_key, runtime, name);",
                        "ALTER TABLE captains ADD COLUMN login_id TEXT NULL;",
                        "CREATE INDEX IF NOT EXISTS idx_captains_login_id ON captains(login_id);"
                    };
                    break;
                case DatabaseTypeEnum.Postgresql:
                    statements = new string[]
                    {
                        "CREATE TABLE IF NOT EXISTS runtime_logins (id TEXT PRIMARY KEY, tenant_id TEXT NULL, user_id TEXT NULL, name TEXT NOT NULL, runtime TEXT NOT NULL, harbor_id TEXT NULL, host_key TEXT NOT NULL DEFAULT '', host_platform TEXT NOT NULL DEFAULT 'Unknown', mode TEXT NOT NULL, config_directory TEXT NULL, has_api_key BOOLEAN NOT NULL DEFAULT FALSE, api_key_preview TEXT NULL, api_key_updated_utc TIMESTAMP NULL, account_email TEXT NULL, account_organization TEXT NULL, account_plan TEXT NULL, status TEXT NOT NULL, status_detail TEXT NULL, login_expires_utc TIMESTAMP NULL, last_verified_utc TIMESTAMP NULL, last_renewed_utc TIMESTAMP NULL, last_renewal_attempt_utc TIMESTAMP NULL, last_renewal_outcome TEXT NULL, renewal_failure_streak INTEGER NOT NULL DEFAULT 0, max_concurrent_missions INTEGER NULL, notes TEXT NULL, active BOOLEAN NOT NULL DEFAULT TRUE, created_utc TIMESTAMP NOT NULL, last_update_utc TIMESTAMP NOT NULL);",
                        "CREATE INDEX IF NOT EXISTS idx_runtime_logins_tenant_runtime ON runtime_logins(tenant_id, runtime);",
                        "CREATE INDEX IF NOT EXISTS idx_runtime_logins_tenant_harbor ON runtime_logins(tenant_id, harbor_id);",
                        "CREATE UNIQUE INDEX IF NOT EXISTS idx_runtime_logins_tenant_host_runtime_name ON runtime_logins(tenant_id, host_key, runtime, name);",
                        "ALTER TABLE captains ADD COLUMN IF NOT EXISTS login_id TEXT NULL;",
                        "CREATE INDEX IF NOT EXISTS idx_captains_login_id ON captains(login_id);"
                    };
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }

            return new SchemaMigration(Version, description, statements) { AlreadyAppliedCheckSql = AlreadyAppliedCheck(provider) };
        }

        private static string AlreadyAppliedCheck(DatabaseTypeEnum provider)
        {
            if (provider == DatabaseTypeEnum.Sqlite)
                return "SELECT COUNT(*) FROM pragma_table_info('captains') WHERE name = 'login_id'";
            string schema = "table_schema = current_schema()";
            return "SELECT COUNT(*) FROM information_schema.columns WHERE table_name = 'captains' AND column_name = 'login_id' AND " + schema;
        }
    }
}
