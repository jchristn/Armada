namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// PostgreSQL implementation of runtime login persistence. Thread safe.
    /// </summary>
    public class RuntimeLoginMethods : IRuntimeLoginMethods
    {
        #region Private-Members

        private readonly string _ConnectionString;
        private readonly SemaphoreSlim? _WriteLock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RuntimeLoginMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteLock = null;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLogin> CreateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "INSERT INTO runtime_logins (" + RuntimeLoginQueryBuilder.Columns + ") VALUES (" + RuntimeLoginQueryBuilder.Values + ");",
                    cmd => Bind(cmd, login), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return login;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE id = @id;",
                cmd => PostgresqlCommandHelper.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    PostgresqlCommandHelper.Add(cmd, "@id", id);
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadByNameAsync(string? tenantId, string? harborId, AgentRuntimeEnum runtime, string name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            string tenantCondition = tenantId == null ? "tenant_id IS NULL" : "tenant_id = @tenant_id";
            List<RuntimeLogin> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE " + tenantCondition + " AND host_key = @host_key AND runtime = @runtime AND LOWER(name) = @name ORDER BY created_utc, id;",
                cmd =>
                {
                    if (tenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    PostgresqlCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(harborId));
                    PostgresqlCommandHelper.Add(cmd, "@runtime", runtime.ToString());
                    PostgresqlCommandHelper.Add(cmd, "@name", name.Trim().ToLowerInvariant());
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin> UpdateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE runtime_logins SET " + RuntimeLoginQueryBuilder.UpdateSet + " WHERE id = @id;",
                    cmd => Bind(cmd, login), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return login;
        }

        /// <inheritdoc />
        public async Task<int> MarkHarborUnreachableAsync(string harborId, string? statusDetail, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(harborId)) throw new ArgumentNullException(nameof(harborId));
            int changed = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                changed = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE runtime_logins SET status = @status, status_detail = @status_detail, last_update_utc = @now WHERE harbor_id = @harbor_id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@status", RuntimeLoginStatusEnum.Unreachable.ToString());
                        PostgresqlCommandHelper.Add(cmd, "@status_detail", statusDetail);
                        PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        PostgresqlCommandHelper.Add(cmd, "@harbor_id", harborId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE id = @id;",
                    cmd => PostgresqlCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                await PostgresqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        PostgresqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins WHERE id = @id;",
                    cmd => PostgresqlCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
                return count > 0;
            }
        }

        /// <inheritdoc />
        public async Task<List<RuntimeLogin>> EnumerateAsync(string? tenantId, CancellationToken token = default)
        {
            string where = tenantId == null ? String.Empty : " WHERE tenant_id = @tenant_id";
            return await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins" + where + " ORDER BY name, id;",
                cmd =>
                {
                    if (tenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<RuntimeLogin>> EnumeratePageAsync(EnumerationQuery query, RuntimeLoginFilter filter, ScopedEnumerationFilter scope, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(filter, scope);
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            if (scope == null) throw new ArgumentNullException(nameof(scope));
            ScopedEnumerationSqlQuery sql = RuntimeLoginQueryBuilder.Build(query, filter, scope);
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins" + sql.Where + ";",
                    cmd => PostgresqlCommandHelper.Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
                List<RuntimeLogin> rows = await PostgresqlCommandHelper.QueryAsync(conn,
                    "SELECT * FROM runtime_logins" + sql.Where + sql.OrderBy + PostgresqlCommandHelper.Page(query.Offset, query.Limit) + ";",
                    cmd => PostgresqlCommandHelper.Bind(cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
                return EnumerationResult<RuntimeLogin>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<int> CountCaptainsAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            using (NpgsqlConnection conn = new NpgsqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await PostgresqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM captains WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
                return (int)count;
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountCaptainsByLoginAsync(string? tenantId, CancellationToken token = default)
        {
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            List<KeyValuePair<string, int>> rows = await PostgresqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT login_id, COUNT(*) AS captain_count FROM captains WHERE login_id IS NOT NULL" + tenantCondition + " GROUP BY login_id;",
                cmd =>
                {
                    if (tenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                },
                reader => new KeyValuePair<string, int>(reader["login_id"].ToString()!, Convert.ToInt32(reader["captain_count"])), token).ConfigureAwait(false);
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> row in rows) counts[row.Key] = row.Value;
            return counts;
        }

        /// <inheritdoc />
        public async Task<int> ReassignCaptainsAsync(string? tenantId, string loginId, string? replacementLoginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            int changed = 0;
            await PostgresqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (NpgsqlConnection conn, NpgsqlTransaction tx) =>
            {
                changed = await PostgresqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE captains SET login_id = @replacement, last_update_utc = @now WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        PostgresqlCommandHelper.Add(cmd, "@replacement", String.IsNullOrWhiteSpace(replacementLoginId) ? null : replacementLoginId);
                        PostgresqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        PostgresqlCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) PostgresqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        #endregion

        #region Private-Methods

        private static void Bind(NpgsqlCommand cmd, RuntimeLogin login)
        {
            PostgresqlCommandHelper.Add(cmd, "@id", login.Id);
            PostgresqlCommandHelper.Add(cmd, "@tenant_id", login.TenantId);
            PostgresqlCommandHelper.Add(cmd, "@user_id", login.UserId);
            PostgresqlCommandHelper.Add(cmd, "@name", login.Name);
            PostgresqlCommandHelper.Add(cmd, "@runtime", login.Runtime.ToString());
            PostgresqlCommandHelper.Add(cmd, "@harbor_id", login.HarborId);
            PostgresqlCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(login.HarborId));
            PostgresqlCommandHelper.Add(cmd, "@host_platform", login.HostPlatform.ToString());
            PostgresqlCommandHelper.Add(cmd, "@mode", login.Mode.ToString());
            PostgresqlCommandHelper.Add(cmd, "@config_directory", login.ConfigDirectory);
            PostgresqlCommandHelper.Add(cmd, "@has_api_key", login.HasApiKey);
            PostgresqlCommandHelper.Add(cmd, "@api_key_preview", login.ApiKeyPreview);
            PostgresqlCommandHelper.AddDate(cmd, "@api_key_updated_utc", login.ApiKeyUpdatedUtc);
            PostgresqlCommandHelper.Add(cmd, "@account_email", login.AccountEmail);
            PostgresqlCommandHelper.Add(cmd, "@account_organization", login.AccountOrganization);
            PostgresqlCommandHelper.Add(cmd, "@account_plan", login.AccountPlan);
            PostgresqlCommandHelper.Add(cmd, "@status", login.Status.ToString());
            PostgresqlCommandHelper.Add(cmd, "@status_detail", login.StatusDetail);
            PostgresqlCommandHelper.AddDate(cmd, "@login_expires_utc", login.LoginExpiresUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_verified_utc", login.LastVerifiedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_renewed_utc", login.LastRenewedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_renewal_attempt_utc", login.LastRenewalAttemptUtc);
            PostgresqlCommandHelper.Add(cmd, "@last_renewal_outcome", login.LastRenewalOutcome.HasValue ? login.LastRenewalOutcome.Value.ToString() : null);
            PostgresqlCommandHelper.Add(cmd, "@renewal_failure_streak", login.RenewalFailureStreak);
            PostgresqlCommandHelper.Add(cmd, "@max_concurrent_missions", login.MaxConcurrentMissions);
            PostgresqlCommandHelper.Add(cmd, "@notes", login.Notes);
            PostgresqlCommandHelper.Add(cmd, "@active", login.Active);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", login.CreatedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", login.LastUpdateUtc);
        }

        private static RuntimeLogin FromReader(NpgsqlDataReader reader)
        {
            RuntimeLogin login = new RuntimeLogin();
            login.Id = reader["id"].ToString()!;
            login.TenantId = PostgresqlCommandHelper.ReadString(reader["tenant_id"]);
            login.UserId = PostgresqlCommandHelper.ReadString(reader["user_id"]);
            login.Name = reader["name"].ToString()!;
            login.Runtime = PostgresqlCommandHelper.ReadEnum(reader["runtime"], AgentRuntimeEnum.ClaudeCode);
            login.HarborId = PostgresqlCommandHelper.ReadString(reader["harbor_id"]);
            login.HostPlatform = PostgresqlCommandHelper.ReadEnum(reader["host_platform"], HostPlatformEnum.Unknown);
            login.Mode = PostgresqlCommandHelper.ReadEnum(reader["mode"], RuntimeLoginModeEnum.ConfigDirectory);
            login.ConfigDirectory = PostgresqlCommandHelper.ReadString(reader["config_directory"]);
            login.HasApiKey = PostgresqlCommandHelper.ReadBool(reader["has_api_key"], false);
            login.ApiKeyPreview = PostgresqlCommandHelper.ReadString(reader["api_key_preview"]);
            login.ApiKeyUpdatedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["api_key_updated_utc"]);
            login.AccountEmail = PostgresqlCommandHelper.ReadString(reader["account_email"]);
            login.AccountOrganization = PostgresqlCommandHelper.ReadString(reader["account_organization"]);
            login.AccountPlan = PostgresqlCommandHelper.ReadString(reader["account_plan"]);
            login.Status = PostgresqlCommandHelper.ReadEnum(reader["status"], RuntimeLoginStatusEnum.Unverified);
            login.StatusDetail = PostgresqlCommandHelper.ReadString(reader["status_detail"]);
            login.LoginExpiresUtc = PostgresqlCommandHelper.ReadNullableDate(reader["login_expires_utc"]);
            login.LastVerifiedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["last_verified_utc"]);
            login.LastRenewedUtc = PostgresqlCommandHelper.ReadNullableDate(reader["last_renewed_utc"]);
            login.LastRenewalAttemptUtc = PostgresqlCommandHelper.ReadNullableDate(reader["last_renewal_attempt_utc"]);
            string? renewalOutcome = PostgresqlCommandHelper.ReadString(reader["last_renewal_outcome"]);
            login.LastRenewalOutcome = renewalOutcome != null && Enum.TryParse<RuntimeLoginRenewalOutcomeEnum>(renewalOutcome, true, out RuntimeLoginRenewalOutcomeEnum parsedOutcome) ? parsedOutcome : null;
            login.RenewalFailureStreak = PostgresqlCommandHelper.ReadInt(reader["renewal_failure_streak"], 0);
            login.MaxConcurrentMissions = PostgresqlCommandHelper.ReadNullableInt(reader["max_concurrent_missions"]);
            login.Notes = PostgresqlCommandHelper.ReadString(reader["notes"]);
            login.Active = PostgresqlCommandHelper.ReadBool(reader["active"], true);
            login.CreatedUtc = PostgresqlCommandHelper.ReadDate(reader["created_utc"]);
            login.LastUpdateUtc = PostgresqlCommandHelper.ReadDate(reader["last_update_utc"]);
            return login;
        }

        #endregion
    }
}
