namespace Armada.Onboarding.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Ordered schema migrations for both providers. A migration that has shipped never changes; add a new one.
    /// </summary>
    public static class OnboardingSchema
    {
        // Any number that nothing else in the database locks.
        private const string _MigrationLock = "7895202000";

        #region Public-Methods

        /// <summary>
        /// Migrations in order: version and statements. <c>{BLOB}</c> is replaced with the provider's binary type.
        /// </summary>
        /// <returns>Migrations.</returns>
        public static List<SchemaMigration> Migrations()
        {
            List<SchemaMigration> list = new List<SchemaMigration>();
            list.Add(new SchemaMigration(1, "Initial onboarding schema", new List<string>
            {
                "CREATE TABLE IF NOT EXISTS accounts (id TEXT PRIMARY KEY, tenant_id TEXT NOT NULL, tenant_name TEXT NOT NULL, admiral_id TEXT NOT NULL, owner_user_id TEXT NULL, owner_email TEXT NOT NULL, plan_name TEXT NOT NULL, state TEXT NOT NULL, state_reason TEXT NULL, staff_hold INTEGER NOT NULL, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_accounts_tenant ON accounts (admiral_id, tenant_id)",
                "CREATE INDEX IF NOT EXISTS idx_accounts_owner_email ON accounts (owner_email)",
                "CREATE TABLE IF NOT EXISTS account_users (tenant_id TEXT NOT NULL, user_id TEXT NOT NULL, email TEXT NOT NULL, account_id TEXT NULL, last_seen_utc TEXT NOT NULL, PRIMARY KEY (tenant_id, user_id))",
                "CREATE INDEX IF NOT EXISTS idx_account_users_email ON account_users (email)",
                "CREATE TABLE IF NOT EXISTS admirals (id TEXT PRIMARY KEY, name TEXT NOT NULL, base_url TEXT NOT NULL, region TEXT NULL, credential_reference TEXT NOT NULL, accepting_signups INTEGER NOT NULL, created_utc TEXT NOT NULL)",
                "CREATE TABLE IF NOT EXISTS pending_signups (id TEXT PRIMARY KEY, email TEXT NOT NULL, first_name TEXT NULL, last_name TEXT NULL, tenant_name TEXT NOT NULL, password_encrypted TEXT NULL, code_id TEXT NULL, code_redeemed INTEGER NOT NULL, plan_name TEXT NOT NULL, verification_token_hash TEXT NULL, expires_utc TEXT NOT NULL, idempotency_key TEXT NOT NULL, attempts BIGINT NOT NULL, status TEXT NOT NULL, last_error TEXT NULL, verified_utc TEXT NULL, claim_utc TEXT NULL, account_id TEXT NULL, ip_address TEXT NULL, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL)",
                "CREATE INDEX IF NOT EXISTS idx_pending_signups_email ON pending_signups (email)",
                "CREATE INDEX IF NOT EXISTS idx_pending_signups_token ON pending_signups (verification_token_hash)",
                "CREATE TABLE IF NOT EXISTS signup_codes (id TEXT PRIMARY KEY, code_hash TEXT NOT NULL, label TEXT NULL, plan_name TEXT NULL, max_uses BIGINT NULL, uses BIGINT NOT NULL, expires_utc TEXT NULL, active INTEGER NOT NULL, created_utc TEXT NOT NULL, created_by TEXT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_signup_codes_hash ON signup_codes (code_hash)",
                "CREATE TABLE IF NOT EXISTS plans (name TEXT PRIMARY KEY, display_name TEXT NULL, description TEXT NULL, monthly_price_cents BIGINT NOT NULL, currency TEXT NOT NULL, provider_price_id TEXT NULL, public INTEGER NOT NULL, max_users BIGINT NULL, max_captains BIGINT NULL, max_harbors BIGINT NULL, max_vessels BIGINT NULL, max_concurrent_missions BIGINT NULL, retention_days BIGINT NULL, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL)",
                "CREATE TABLE IF NOT EXISTS subscriptions (id TEXT PRIMARY KEY, account_id TEXT NOT NULL, plan_name TEXT NOT NULL, provider_customer_id TEXT NULL, provider_subscription_id TEXT NULL, status TEXT NOT NULL, current_period_end_utc TEXT NULL, cancel_at_period_end INTEGER NOT NULL, past_due_since_utc TEXT NULL, last_reminder_utc TEXT NULL, provider_updated_utc TEXT NULL, billing_name TEXT NULL, billing_email TEXT NULL, billing_line1 TEXT NULL, billing_line2 TEXT NULL, billing_city TEXT NULL, billing_state TEXT NULL, billing_postal_code TEXT NULL, billing_country TEXT NULL, billing_tax_id TEXT NULL, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_subscriptions_account ON subscriptions (account_id)",
                "CREATE INDEX IF NOT EXISTS idx_subscriptions_provider ON subscriptions (provider_subscription_id)",
                "CREATE INDEX IF NOT EXISTS idx_subscriptions_customer ON subscriptions (provider_customer_id)",
                "CREATE TABLE IF NOT EXISTS invoices (id TEXT PRIMARY KEY, account_id TEXT NOT NULL, provider_invoice_id TEXT NOT NULL, number TEXT NULL, status TEXT NOT NULL, amount_due_cents BIGINT NOT NULL, amount_paid_cents BIGINT NOT NULL, currency TEXT NOT NULL, created_utc TEXT NOT NULL, period_start_utc TEXT NULL, period_end_utc TEXT NULL, pdf_url TEXT NULL, hosted_url TEXT NULL, provider_updated_utc TEXT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_invoices_provider ON invoices (provider_invoice_id)",
                "CREATE INDEX IF NOT EXISTS idx_invoices_account ON invoices (account_id)",
                "CREATE TABLE IF NOT EXISTS support_cases (id TEXT PRIMARY KEY, account_id TEXT NULL, tenant_id TEXT NULL, user_id TEXT NULL, user_email TEXT NOT NULL, category TEXT NOT NULL, subject TEXT NOT NULL, description TEXT NULL, status TEXT NOT NULL, assigned_to TEXT NULL, diagnostics TEXT NULL, created_utc TEXT NOT NULL, last_update_utc TEXT NOT NULL)",
                "CREATE INDEX IF NOT EXISTS idx_support_cases_tenant ON support_cases (tenant_id)",
                "CREATE TABLE IF NOT EXISTS support_messages (id TEXT PRIMARY KEY, case_id TEXT NOT NULL, author TEXT NOT NULL, from_staff INTEGER NOT NULL, internal INTEGER NOT NULL, body TEXT NOT NULL, created_utc TEXT NOT NULL)",
                "CREATE INDEX IF NOT EXISTS idx_support_messages_case ON support_messages (case_id)",
                "CREATE TABLE IF NOT EXISTS support_attachments (id TEXT PRIMARY KEY, case_id TEXT NOT NULL, file_name TEXT NOT NULL, content_type TEXT NOT NULL, size_bytes BIGINT NOT NULL, uploaded_by TEXT NULL, data {BLOB} NOT NULL, created_utc TEXT NOT NULL)",
                "CREATE INDEX IF NOT EXISTS idx_support_attachments_case ON support_attachments (case_id)",
                "CREATE TABLE IF NOT EXISTS deletion_requests (id TEXT PRIMARY KEY, account_id TEXT NOT NULL, tenant_id TEXT NOT NULL, requested_by TEXT NOT NULL, requested_utc TEXT NOT NULL, purge_after_utc TEXT NOT NULL, cancelled INTEGER NOT NULL, cancelled_utc TEXT NULL, completed INTEGER NOT NULL, completed_utc TEXT NULL, receipt TEXT NULL, attempts BIGINT NOT NULL, last_error TEXT NULL)",
                "CREATE INDEX IF NOT EXISTS idx_deletion_requests_account ON deletion_requests (account_id)",
                "CREATE TABLE IF NOT EXISTS audit_log (id TEXT PRIMARY KEY, account_id TEXT NULL, actor_type TEXT NOT NULL, actor_id TEXT NULL, actor_email TEXT NULL, action TEXT NOT NULL, detail TEXT NULL, ip_address TEXT NULL, created_utc TEXT NOT NULL)",
                "CREATE INDEX IF NOT EXISTS idx_audit_log_account ON audit_log (account_id, created_utc)",
                "CREATE TABLE IF NOT EXISTS staff_users (id TEXT PRIMARY KEY, email TEXT NOT NULL, name TEXT NULL, password_hash TEXT NOT NULL, role TEXT NOT NULL, active INTEGER NOT NULL, created_utc TEXT NOT NULL, last_login_utc TEXT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_staff_users_email ON staff_users (email)",
                "CREATE TABLE IF NOT EXISTS sessions (id TEXT PRIMARY KEY, token_hash TEXT NOT NULL, kind TEXT NOT NULL, user_id TEXT NULL, tenant_id TEXT NULL, tenant_name TEXT NULL, email TEXT NULL, first_name TEXT NULL, last_name TEXT NULL, is_tenant_admin INTEGER NOT NULL, account_id TEXT NULL, admiral_id TEXT NULL, admiral_token TEXT NULL, restricted INTEGER NOT NULL, state_reason TEXT NULL, staff_user_id TEXT NULL, csrf_token TEXT NOT NULL, ip_address TEXT NULL, created_utc TEXT NOT NULL, last_seen_utc TEXT NOT NULL, expires_utc TEXT NOT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_sessions_token ON sessions (token_hash)",
                "CREATE INDEX IF NOT EXISTS idx_sessions_user ON sessions (tenant_id, user_id)",
                "CREATE TABLE IF NOT EXISTS invitations (id TEXT PRIMARY KEY, account_id TEXT NOT NULL, tenant_id TEXT NOT NULL, email TEXT NOT NULL, first_name TEXT NULL, last_name TEXT NULL, is_tenant_admin INTEGER NOT NULL, token_hash TEXT NOT NULL, created_by TEXT NULL, created_utc TEXT NOT NULL, expires_utc TEXT NOT NULL, accepted_utc TEXT NULL, revoked_utc TEXT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_invitations_token ON invitations (token_hash)",
                "CREATE INDEX IF NOT EXISTS idx_invitations_account ON invitations (account_id)",
                "CREATE TABLE IF NOT EXISTS one_time_tokens (id TEXT PRIMARY KEY, purpose TEXT NOT NULL, token_hash TEXT NOT NULL, tenant_id TEXT NOT NULL, user_id TEXT NOT NULL, email TEXT NOT NULL, new_email TEXT NULL, expires_utc TEXT NOT NULL, used_utc TEXT NULL, created_utc TEXT NOT NULL)",
                "CREATE UNIQUE INDEX IF NOT EXISTS idx_one_time_tokens_hash ON one_time_tokens (token_hash)",
                "CREATE TABLE IF NOT EXISTS payment_events (event_id TEXT PRIMARY KEY, kind TEXT NOT NULL, received_utc TEXT NOT NULL)",
                "CREATE TABLE IF NOT EXISTS job_leases (name TEXT PRIMARY KEY, holder TEXT NOT NULL, expires_utc TEXT NOT NULL)",
                "CREATE TABLE IF NOT EXISTS service_keys (name TEXT PRIMARY KEY, value TEXT NOT NULL, created_utc TEXT NOT NULL)"
            }));
            list.Add(new SchemaMigration(2, "Employee limits of a plan", new List<string>
            {
                "ALTER TABLE plans ADD COLUMN max_employees BIGINT NULL",
                "ALTER TABLE plans ADD COLUMN max_executives BIGINT NULL"
            }));
            list.Add(new SchemaMigration(3, "Storage and tool server limits of a plan", new List<string>
            {
                "ALTER TABLE plans ADD COLUMN max_artifact_storage_bytes BIGINT NULL",
                "ALTER TABLE plans ADD COLUMN max_scratch_storage_bytes BIGINT NULL",
                "ALTER TABLE plans ADD COLUMN max_tool_servers BIGINT NULL"
            }));
            list.Add(new SchemaMigration(4, "Vault limits of a plan", new List<string>
            {
                "ALTER TABLE plans ADD COLUMN max_secrets BIGINT NULL",
                "ALTER TABLE plans ADD COLUMN max_registries BIGINT NULL"
            }));
            list.Add(new SchemaMigration(5, "Standing order, wake and trigger limits of a plan", new List<string>
            {
                "ALTER TABLE plans ADD COLUMN max_standing_orders BIGINT NULL",
                "ALTER TABLE plans ADD COLUMN max_wakes_per_day BIGINT NULL",
                "ALTER TABLE plans ADD COLUMN max_triggers BIGINT NULL"
            }));
            return list;
        }

        /// <summary>
        /// Apply every migration not yet applied.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Versions applied by this call.</returns>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public static async Task<List<int>> MigrateAsync(SqlRunner runner, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(runner);
            if (runner.Type == Enums.DatabaseTypeEnum.Sqlite)
            {
                await runner.ExecuteAsync("PRAGMA journal_mode = WAL", null, token).ConfigureAwait(false);
                return await ApplyAsync(runner, token).ConfigureAwait(false);
            }

            // Two replicas start together: the second waits for the first and then finds nothing left to do.
            using (DbConnection gate = await runner.OpenAsync(token).ConfigureAwait(false))
            {
                await RunOnAsync(runner, gate, "SELECT pg_advisory_lock(" + _MigrationLock + ")", token).ConfigureAwait(false);
                try
                {
                    return await ApplyAsync(runner, token).ConfigureAwait(false);
                }
                finally
                {
                    await RunOnAsync(runner, gate, "SELECT pg_advisory_unlock(" + _MigrationLock + ")", CancellationToken.None).ConfigureAwait(false);
                }
            }
        }

        #endregion

        #region Private-Methods

        private static async Task RunOnAsync(SqlRunner runner, DbConnection connection, string sql, CancellationToken token)
        {
            using (DbCommand command = runner.CreateCommand(connection, sql, null))
            {
                await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        private static async Task<List<int>> ApplyAsync(SqlRunner runner, CancellationToken token)
        {
            await runner.ExecuteAsync("CREATE TABLE IF NOT EXISTS schema_versions (version BIGINT PRIMARY KEY, description TEXT NOT NULL, applied_utc TEXT NOT NULL)", null, token).ConfigureAwait(false);
            HashSet<long> applied = new HashSet<long>(await runner.QueryAsync("SELECT version FROM schema_versions", null, r => Row.Long(r, "version"), token).ConfigureAwait(false));
            List<int> done = new List<int>();
            foreach (SchemaMigration migration in Migrations())
            {
                token.ThrowIfCancellationRequested();
                if (applied.Contains(migration.Version)) continue;
                using (DbConnection connection = await runner.OpenAsync(token).ConfigureAwait(false))
                using (DbTransaction transaction = await connection.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    foreach (string statement in migration.Statements)
                    {
                        string sql = statement.Replace("{BLOB}", runner.Dialect.BlobType, StringComparison.Ordinal);
                        using (DbCommand command = runner.CreateCommand(connection, sql, null, transaction))
                        {
                            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        }
                    }

                    Dictionary<string, object?> p = new Dictionary<string, object?> { { "version", (long)migration.Version }, { "description", migration.Description }, { "applied", DateTime.UtcNow } };
                    using (DbCommand record = runner.CreateCommand(connection, "INSERT INTO schema_versions (version, description, applied_utc) VALUES (@version, @description, @applied) ON CONFLICT (version) DO NOTHING", p, transaction))
                    {
                        await record.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    }

                    await transaction.CommitAsync(token).ConfigureAwait(false);
                }

                done.Add(migration.Version);
            }

            return done;
        }

        #endregion
    }
}
