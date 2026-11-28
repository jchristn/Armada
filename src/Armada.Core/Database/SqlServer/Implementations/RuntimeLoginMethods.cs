namespace Armada.Core.Database.SqlServer.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.SqlClient;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// SQL Server implementation of runtime login persistence. Thread safe.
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
        /// <param name="driver">SQL Server database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RuntimeLoginMethods(SqlServerDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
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
            await SqlServerCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (SqlConnection conn, SqlTransaction tx) =>
            {
                await SqlServerCommandHelper.ExecuteAsync(conn, tx,
                    "INSERT INTO runtime_logins (" + RuntimeLoginQueryBuilder.Columns + ") VALUES (" + RuntimeLoginQueryBuilder.Values + ");",
                    cmd => Bind(cmd, login), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return login;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await SqlServerCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE id = @id;",
                cmd => SqlServerCommandHelper.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await SqlServerCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqlServerCommandHelper.Add(cmd, "@id", id);
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadByNameAsync(string? tenantId, string? harborId, AgentRuntimeEnum runtime, string name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            string tenantCondition = tenantId == null ? "tenant_id IS NULL" : "tenant_id = @tenant_id";
            List<RuntimeLogin> rows = await SqlServerCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE " + tenantCondition + " AND host_key = @host_key AND runtime = @runtime AND LOWER(name) = @name ORDER BY created_utc, id;",
                cmd =>
                {
                    if (tenantId != null) SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    SqlServerCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(harborId));
                    SqlServerCommandHelper.Add(cmd, "@runtime", runtime.ToString());
                    SqlServerCommandHelper.Add(cmd, "@name", name.Trim().ToLowerInvariant());
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin> UpdateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await SqlServerCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (SqlConnection conn, SqlTransaction tx) =>
            {
                await SqlServerCommandHelper.ExecuteAsync(conn, tx,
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
            await SqlServerCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (SqlConnection conn, SqlTransaction tx) =>
            {
                changed = await SqlServerCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE runtime_logins SET status = @status, status_detail = @status_detail, last_update_utc = @now WHERE harbor_id = @harbor_id;",
                    cmd =>
                    {
                        SqlServerCommandHelper.Add(cmd, "@status", RuntimeLoginStatusEnum.Unreachable.ToString());
                        SqlServerCommandHelper.Add(cmd, "@status_detail", statusDetail);
                        SqlServerCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        SqlServerCommandHelper.Add(cmd, "@harbor_id", harborId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await SqlServerCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (SqlConnection conn, SqlTransaction tx) =>
            {
                await SqlServerCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE id = @id;",
                    cmd => SqlServerCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await SqlServerCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (SqlConnection conn, SqlTransaction tx) =>
            {
                await SqlServerCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        SqlServerCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (SqlConnection conn = new SqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await SqlServerCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins WHERE id = @id;",
                    cmd => SqlServerCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
                return count > 0;
            }
        }

        /// <inheritdoc />
        public async Task<List<RuntimeLogin>> EnumerateAsync(string? tenantId, CancellationToken token = default)
        {
            string where = tenantId == null ? String.Empty : " WHERE tenant_id = @tenant_id";
            return await SqlServerCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins" + where + " ORDER BY name, id;",
                cmd =>
                {
                    if (tenantId != null) SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<RuntimeLogin>> EnumeratePageAsync(EnumerationQuery query, RuntimeLoginFilter filter, ScopedEnumerationFilter scope, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            if (scope == null) throw new ArgumentNullException(nameof(scope));
            ScopedEnumerationSqlQuery sql = RuntimeLoginQueryBuilder.Build(query, filter, scope);
            using (SqlConnection conn = new SqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await SqlServerCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins" + sql.Where + ";",
                    cmd => SqlServerCommandHelper.Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
                List<RuntimeLogin> rows = await SqlServerCommandHelper.QueryAsync(conn,
                    "SELECT * FROM runtime_logins" + sql.Where + sql.OrderBy + SqlServerCommandHelper.Page(query.Offset, query.PageSize) + ";",
                    cmd => SqlServerCommandHelper.Bind(cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
                return EnumerationResult<RuntimeLogin>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<int> CountCaptainsAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            using (SqlConnection conn = new SqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await SqlServerCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM captains WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        SqlServerCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
                return (int)count;
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountCaptainsByLoginAsync(string? tenantId, CancellationToken token = default)
        {
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            List<KeyValuePair<string, int>> rows = await SqlServerCommandHelper.QueryAsync(_ConnectionString,
                "SELECT login_id, COUNT(*) AS captain_count FROM captains WHERE login_id IS NOT NULL" + tenantCondition + " GROUP BY login_id;",
                cmd =>
                {
                    if (tenantId != null) SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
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
            await SqlServerCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (SqlConnection conn, SqlTransaction tx) =>
            {
                changed = await SqlServerCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE captains SET login_id = @replacement, last_update_utc = @now WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        SqlServerCommandHelper.Add(cmd, "@replacement", String.IsNullOrWhiteSpace(replacementLoginId) ? null : replacementLoginId);
                        SqlServerCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        SqlServerCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) SqlServerCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        #endregion

        #region Private-Methods

        private static void Bind(SqlCommand cmd, RuntimeLogin login)
        {
            SqlServerCommandHelper.Add(cmd, "@id", login.Id);
            SqlServerCommandHelper.Add(cmd, "@tenant_id", login.TenantId);
            SqlServerCommandHelper.Add(cmd, "@user_id", login.UserId);
            SqlServerCommandHelper.Add(cmd, "@name", login.Name);
            SqlServerCommandHelper.Add(cmd, "@runtime", login.Runtime.ToString());
            SqlServerCommandHelper.Add(cmd, "@harbor_id", login.HarborId);
            SqlServerCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(login.HarborId));
            SqlServerCommandHelper.Add(cmd, "@host_platform", login.HostPlatform.ToString());
            SqlServerCommandHelper.Add(cmd, "@mode", login.Mode.ToString());
            SqlServerCommandHelper.Add(cmd, "@config_directory", login.ConfigDirectory);
            SqlServerCommandHelper.Add(cmd, "@has_api_key", login.HasApiKey);
            SqlServerCommandHelper.Add(cmd, "@api_key_preview", login.ApiKeyPreview);
            SqlServerCommandHelper.AddDate(cmd, "@api_key_updated_utc", login.ApiKeyUpdatedUtc);
            SqlServerCommandHelper.Add(cmd, "@account_email", login.AccountEmail);
            SqlServerCommandHelper.Add(cmd, "@account_organization", login.AccountOrganization);
            SqlServerCommandHelper.Add(cmd, "@account_plan", login.AccountPlan);
            SqlServerCommandHelper.Add(cmd, "@status", login.Status.ToString());
            SqlServerCommandHelper.Add(cmd, "@status_detail", login.StatusDetail);
            SqlServerCommandHelper.AddDate(cmd, "@login_expires_utc", login.LoginExpiresUtc);
            SqlServerCommandHelper.AddDate(cmd, "@last_verified_utc", login.LastVerifiedUtc);
            SqlServerCommandHelper.AddDate(cmd, "@last_renewed_utc", login.LastRenewedUtc);
            SqlServerCommandHelper.AddDate(cmd, "@last_renewal_attempt_utc", login.LastRenewalAttemptUtc);
            SqlServerCommandHelper.Add(cmd, "@last_renewal_outcome", login.LastRenewalOutcome.HasValue ? login.LastRenewalOutcome.Value.ToString() : null);
            SqlServerCommandHelper.Add(cmd, "@renewal_failure_streak", login.RenewalFailureStreak);
            SqlServerCommandHelper.Add(cmd, "@max_concurrent_missions", login.MaxConcurrentMissions);
            SqlServerCommandHelper.Add(cmd, "@notes", login.Notes);
            SqlServerCommandHelper.Add(cmd, "@active", login.Active);
            SqlServerCommandHelper.AddDate(cmd, "@created_utc", login.CreatedUtc);
            SqlServerCommandHelper.AddDate(cmd, "@last_update_utc", login.LastUpdateUtc);
        }

        private static RuntimeLogin FromReader(SqlDataReader reader)
        {
            RuntimeLogin login = new RuntimeLogin();
            login.Id = reader["id"].ToString()!;
            login.TenantId = SqlServerCommandHelper.ReadString(reader["tenant_id"]);
            login.UserId = SqlServerCommandHelper.ReadString(reader["user_id"]);
            login.Name = reader["name"].ToString()!;
            login.Runtime = SqlServerCommandHelper.ReadEnum(reader["runtime"], AgentRuntimeEnum.ClaudeCode);
            login.HarborId = SqlServerCommandHelper.ReadString(reader["harbor_id"]);
            login.HostPlatform = SqlServerCommandHelper.ReadEnum(reader["host_platform"], HostPlatformEnum.Unknown);
            login.Mode = SqlServerCommandHelper.ReadEnum(reader["mode"], RuntimeLoginModeEnum.ConfigDirectory);
            login.ConfigDirectory = SqlServerCommandHelper.ReadString(reader["config_directory"]);
            login.HasApiKey = SqlServerCommandHelper.ReadBool(reader["has_api_key"], false);
            login.ApiKeyPreview = SqlServerCommandHelper.ReadString(reader["api_key_preview"]);
            login.ApiKeyUpdatedUtc = SqlServerCommandHelper.ReadNullableDate(reader["api_key_updated_utc"]);
            login.AccountEmail = SqlServerCommandHelper.ReadString(reader["account_email"]);
            login.AccountOrganization = SqlServerCommandHelper.ReadString(reader["account_organization"]);
            login.AccountPlan = SqlServerCommandHelper.ReadString(reader["account_plan"]);
            login.Status = SqlServerCommandHelper.ReadEnum(reader["status"], RuntimeLoginStatusEnum.Unverified);
            login.StatusDetail = SqlServerCommandHelper.ReadString(reader["status_detail"]);
            login.LoginExpiresUtc = SqlServerCommandHelper.ReadNullableDate(reader["login_expires_utc"]);
            login.LastVerifiedUtc = SqlServerCommandHelper.ReadNullableDate(reader["last_verified_utc"]);
            login.LastRenewedUtc = SqlServerCommandHelper.ReadNullableDate(reader["last_renewed_utc"]);
            login.LastRenewalAttemptUtc = SqlServerCommandHelper.ReadNullableDate(reader["last_renewal_attempt_utc"]);
            string? renewalOutcome = SqlServerCommandHelper.ReadString(reader["last_renewal_outcome"]);
            login.LastRenewalOutcome = renewalOutcome != null && Enum.TryParse<RuntimeLoginRenewalOutcomeEnum>(renewalOutcome, true, out RuntimeLoginRenewalOutcomeEnum parsedOutcome) ? parsedOutcome : null;
            login.RenewalFailureStreak = SqlServerCommandHelper.ReadInt(reader["renewal_failure_streak"], 0);
            login.MaxConcurrentMissions = SqlServerCommandHelper.ReadNullableInt(reader["max_concurrent_missions"]);
            login.Notes = SqlServerCommandHelper.ReadString(reader["notes"]);
            login.Active = SqlServerCommandHelper.ReadBool(reader["active"], true);
            login.CreatedUtc = SqlServerCommandHelper.ReadDate(reader["created_utc"]);
            login.LastUpdateUtc = SqlServerCommandHelper.ReadDate(reader["last_update_utc"]);
            return login;
        }

        #endregion
    }
}
