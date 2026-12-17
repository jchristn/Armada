namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// SQLite implementation of runtime login persistence. Writes hold the database's write gate. Thread safe.
    /// </summary>
    public class RuntimeLoginMethods : IRuntimeLoginMethods
    {
        #region Private-Members

        private readonly string _ConnectionString;
        private readonly SqliteWriteGate _WriteGate;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RuntimeLoginMethods(SqliteDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            if (driver == null) throw new ArgumentNullException(nameof(driver));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (logging == null) throw new ArgumentNullException(nameof(logging));
            _ConnectionString = driver.ConnectionString;
            _WriteGate = driver.WriteGate;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLogin> CreateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx,
                    "INSERT INTO runtime_logins (" + RuntimeLoginQueryBuilder.Columns + ") VALUES (" + RuntimeLoginQueryBuilder.Values + ");",
                    cmd => Bind(cmd, login), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return login;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE id = @id;",
                cmd => SqliteCommandHelper.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@id", id);
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadByNameAsync(string? tenantId, string? harborId, AgentRuntimeEnum runtime, string name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            string tenantCondition = tenantId == null ? "tenant_id IS NULL" : "tenant_id = @tenant_id";
            List<RuntimeLogin> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE " + tenantCondition + " AND host_key = @host_key AND runtime = @runtime AND LOWER(name) = @name ORDER BY created_utc, id;",
                cmd =>
                {
                    if (tenantId != null) SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqliteCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(harborId));
                    SqliteCommandHelper.Add(cmd, "@runtime", runtime.ToString());
                    SqliteCommandHelper.Add(cmd, "@name", name.Trim().ToLowerInvariant());
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin> UpdateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx,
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
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                changed = await SqliteCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE runtime_logins SET status = @status, status_detail = @status_detail, last_update_utc = @now WHERE harbor_id = @harbor_id;",
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@status", RuntimeLoginStatusEnum.Unreachable.ToString());
                        SqliteCommandHelper.Add(cmd, "@status_detail", statusDetail);
                        SqliteCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        SqliteCommandHelper.Add(cmd, "@harbor_id", harborId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE id = @id;",
                    cmd => SqliteCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                await SqliteCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        SqliteCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await SqliteCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins WHERE id = @id;",
                    cmd => SqliteCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
                return count > 0;
            }
        }

        /// <inheritdoc />
        public async Task<List<RuntimeLogin>> EnumerateAsync(string? tenantId, CancellationToken token = default)
        {
            string where = tenantId == null ? String.Empty : " WHERE tenant_id = @tenant_id";
            return await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins" + where + " ORDER BY name, id;",
                cmd =>
                {
                    if (tenantId != null) SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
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
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await SqliteCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins" + sql.Where + ";",
                    cmd => SqliteCommandHelper.Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
                List<RuntimeLogin> rows = await SqliteCommandHelper.QueryAsync(conn,
                    "SELECT * FROM runtime_logins" + sql.Where + sql.OrderBy + SqliteCommandHelper.Page(query.Offset, query.Limit) + ";",
                    cmd => SqliteCommandHelper.Bind(cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
                return EnumerationResult<RuntimeLogin>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<int> CountCaptainsAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await SqliteCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM captains WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
                return (int)count;
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountCaptainsByLoginAsync(string? tenantId, CancellationToken token = default)
        {
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            List<KeyValuePair<string, int>> rows = await SqliteCommandHelper.QueryAsync(_ConnectionString,
                "SELECT login_id, COUNT(*) AS captain_count FROM captains WHERE login_id IS NOT NULL" + tenantCondition + " GROUP BY login_id;",
                cmd =>
                {
                    if (tenantId != null) SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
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
            await SqliteCommandHelper.WriteAsync(_ConnectionString, _WriteGate, async (SqliteConnection conn, SqliteTransaction tx) =>
            {
                changed = await SqliteCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE captains SET login_id = @replacement, last_update_utc = @now WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        SqliteCommandHelper.Add(cmd, "@replacement", String.IsNullOrWhiteSpace(replacementLoginId) ? null : replacementLoginId);
                        SqliteCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        SqliteCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) SqliteCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        #endregion

        #region Private-Methods

        private static void Bind(SqliteCommand cmd, RuntimeLogin login)
        {
            SqliteCommandHelper.Add(cmd, "@id", login.Id);
            SqliteCommandHelper.Add(cmd, "@tenant_id", login.TenantId);
            SqliteCommandHelper.Add(cmd, "@user_id", login.UserId);
            SqliteCommandHelper.Add(cmd, "@name", login.Name);
            SqliteCommandHelper.Add(cmd, "@runtime", login.Runtime.ToString());
            SqliteCommandHelper.Add(cmd, "@harbor_id", login.HarborId);
            SqliteCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(login.HarborId));
            SqliteCommandHelper.Add(cmd, "@host_platform", login.HostPlatform.ToString());
            SqliteCommandHelper.Add(cmd, "@mode", login.Mode.ToString());
            SqliteCommandHelper.Add(cmd, "@config_directory", login.ConfigDirectory);
            SqliteCommandHelper.Add(cmd, "@has_api_key", login.HasApiKey);
            SqliteCommandHelper.Add(cmd, "@api_key_preview", login.ApiKeyPreview);
            SqliteCommandHelper.AddDate(cmd, "@api_key_updated_utc", login.ApiKeyUpdatedUtc);
            SqliteCommandHelper.Add(cmd, "@account_email", login.AccountEmail);
            SqliteCommandHelper.Add(cmd, "@account_organization", login.AccountOrganization);
            SqliteCommandHelper.Add(cmd, "@account_plan", login.AccountPlan);
            SqliteCommandHelper.Add(cmd, "@status", login.Status.ToString());
            SqliteCommandHelper.Add(cmd, "@status_detail", login.StatusDetail);
            SqliteCommandHelper.AddDate(cmd, "@login_expires_utc", login.LoginExpiresUtc);
            SqliteCommandHelper.AddDate(cmd, "@last_verified_utc", login.LastVerifiedUtc);
            SqliteCommandHelper.AddDate(cmd, "@last_renewed_utc", login.LastRenewedUtc);
            SqliteCommandHelper.AddDate(cmd, "@last_renewal_attempt_utc", login.LastRenewalAttemptUtc);
            SqliteCommandHelper.Add(cmd, "@last_renewal_outcome", login.LastRenewalOutcome.HasValue ? login.LastRenewalOutcome.Value.ToString() : null);
            SqliteCommandHelper.Add(cmd, "@renewal_failure_streak", login.RenewalFailureStreak);
            SqliteCommandHelper.Add(cmd, "@max_concurrent_missions", login.MaxConcurrentMissions);
            SqliteCommandHelper.Add(cmd, "@notes", login.Notes);
            SqliteCommandHelper.Add(cmd, "@active", login.Active);
            SqliteCommandHelper.AddDate(cmd, "@created_utc", login.CreatedUtc);
            SqliteCommandHelper.AddDate(cmd, "@last_update_utc", login.LastUpdateUtc);
        }

        private static RuntimeLogin FromReader(SqliteDataReader reader)
        {
            RuntimeLogin login = new RuntimeLogin();
            login.Id = reader["id"].ToString()!;
            login.TenantId = SqliteCommandHelper.ReadString(reader["tenant_id"]);
            login.UserId = SqliteCommandHelper.ReadString(reader["user_id"]);
            login.Name = reader["name"].ToString()!;
            login.Runtime = SqliteCommandHelper.ReadEnum(reader["runtime"], AgentRuntimeEnum.ClaudeCode);
            login.HarborId = SqliteCommandHelper.ReadString(reader["harbor_id"]);
            login.HostPlatform = SqliteCommandHelper.ReadEnum(reader["host_platform"], HostPlatformEnum.Unknown);
            login.Mode = SqliteCommandHelper.ReadEnum(reader["mode"], RuntimeLoginModeEnum.ConfigDirectory);
            login.ConfigDirectory = SqliteCommandHelper.ReadString(reader["config_directory"]);
            login.HasApiKey = SqliteCommandHelper.ReadBool(reader["has_api_key"], false);
            login.ApiKeyPreview = SqliteCommandHelper.ReadString(reader["api_key_preview"]);
            login.ApiKeyUpdatedUtc = SqliteCommandHelper.ReadNullableDate(reader["api_key_updated_utc"]);
            login.AccountEmail = SqliteCommandHelper.ReadString(reader["account_email"]);
            login.AccountOrganization = SqliteCommandHelper.ReadString(reader["account_organization"]);
            login.AccountPlan = SqliteCommandHelper.ReadString(reader["account_plan"]);
            login.Status = SqliteCommandHelper.ReadEnum(reader["status"], RuntimeLoginStatusEnum.Unverified);
            login.StatusDetail = SqliteCommandHelper.ReadString(reader["status_detail"]);
            login.LoginExpiresUtc = SqliteCommandHelper.ReadNullableDate(reader["login_expires_utc"]);
            login.LastVerifiedUtc = SqliteCommandHelper.ReadNullableDate(reader["last_verified_utc"]);
            login.LastRenewedUtc = SqliteCommandHelper.ReadNullableDate(reader["last_renewed_utc"]);
            login.LastRenewalAttemptUtc = SqliteCommandHelper.ReadNullableDate(reader["last_renewal_attempt_utc"]);
            string? renewalOutcome = SqliteCommandHelper.ReadString(reader["last_renewal_outcome"]);
            login.LastRenewalOutcome = renewalOutcome != null && Enum.TryParse<RuntimeLoginRenewalOutcomeEnum>(renewalOutcome, true, out RuntimeLoginRenewalOutcomeEnum parsedOutcome) ? parsedOutcome : null;
            login.RenewalFailureStreak = SqliteCommandHelper.ReadInt(reader["renewal_failure_streak"], 0);
            login.MaxConcurrentMissions = SqliteCommandHelper.ReadNullableInt(reader["max_concurrent_missions"]);
            login.Notes = SqliteCommandHelper.ReadString(reader["notes"]);
            login.Active = SqliteCommandHelper.ReadBool(reader["active"], true);
            login.CreatedUtc = SqliteCommandHelper.ReadDate(reader["created_utc"]);
            login.LastUpdateUtc = SqliteCommandHelper.ReadDate(reader["last_update_utc"]);
            return login;
        }

        #endregion
    }
}
