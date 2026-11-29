namespace Armada.Core.Database.Mysql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using MySqlConnector;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// MySQL implementation of runtime login persistence. Thread safe.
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
        /// <param name="connectionString">MySQL connection string.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionString"/> is null.</exception>
        public RuntimeLoginMethods(string connectionString)
        {
            _ConnectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _WriteLock = null;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLogin> CreateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await MysqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (MySqlConnection conn, MySqlTransaction tx) =>
            {
                await MysqlCommandHelper.ExecuteAsync(conn, tx,
                    "INSERT INTO runtime_logins (" + RuntimeLoginQueryBuilder.Columns + ") VALUES (" + RuntimeLoginQueryBuilder.Values + ");",
                    cmd => Bind(cmd, login), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return login;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await MysqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE id = @id;",
                cmd => MysqlCommandHelper.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RuntimeLogin> rows = await MysqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                cmd =>
                {
                    MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    MysqlCommandHelper.Add(cmd, "@id", id);
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin?> ReadByNameAsync(string? tenantId, string? harborId, AgentRuntimeEnum runtime, string name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));
            string tenantCondition = tenantId == null ? "tenant_id IS NULL" : "tenant_id = @tenant_id";
            List<RuntimeLogin> rows = await MysqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins WHERE " + tenantCondition + " AND host_key = @host_key AND runtime = @runtime AND LOWER(name) = @name ORDER BY created_utc, id;",
                cmd =>
                {
                    if (tenantId != null) MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    MysqlCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(harborId));
                    MysqlCommandHelper.Add(cmd, "@runtime", runtime.ToString());
                    MysqlCommandHelper.Add(cmd, "@name", name.Trim().ToLowerInvariant());
                }, FromReader, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin> UpdateAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            await MysqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (MySqlConnection conn, MySqlTransaction tx) =>
            {
                await MysqlCommandHelper.ExecuteAsync(conn, tx,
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
            await MysqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (MySqlConnection conn, MySqlTransaction tx) =>
            {
                changed = await MysqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE runtime_logins SET status = @status, status_detail = @status_detail, last_update_utc = @now WHERE harbor_id = @harbor_id;",
                    cmd =>
                    {
                        MysqlCommandHelper.Add(cmd, "@status", RuntimeLoginStatusEnum.Unreachable.ToString());
                        MysqlCommandHelper.Add(cmd, "@status_detail", statusDetail);
                        MysqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        MysqlCommandHelper.Add(cmd, "@harbor_id", harborId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await MysqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (MySqlConnection conn, MySqlTransaction tx) =>
            {
                await MysqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE id = @id;",
                    cmd => MysqlCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await MysqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (MySqlConnection conn, MySqlTransaction tx) =>
            {
                await MysqlCommandHelper.ExecuteAsync(conn, tx, "DELETE FROM runtime_logins WHERE tenant_id = @tenant_id AND id = @id;",
                    cmd =>
                    {
                        MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                        MysqlCommandHelper.Add(cmd, "@id", id);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await MysqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins WHERE id = @id;",
                    cmd => MysqlCommandHelper.Add(cmd, "@id", id), token).ConfigureAwait(false);
                return count > 0;
            }
        }

        /// <inheritdoc />
        public async Task<List<RuntimeLogin>> EnumerateAsync(string? tenantId, CancellationToken token = default)
        {
            string where = tenantId == null ? String.Empty : " WHERE tenant_id = @tenant_id";
            return await MysqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT * FROM runtime_logins" + where + " ORDER BY name, id;",
                cmd =>
                {
                    if (tenantId != null) MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<RuntimeLogin>> EnumeratePageAsync(EnumerationQuery query, RuntimeLoginFilter filter, ScopedEnumerationFilter scope, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            if (scope == null) throw new ArgumentNullException(nameof(scope));
            ScopedEnumerationSqlQuery sql = RuntimeLoginQueryBuilder.Build(query, filter, scope, "BINARY id");
            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long total = await MysqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM runtime_logins" + sql.Where + ";",
                    cmd => MysqlCommandHelper.Bind(cmd, sql.Parameters), token).ConfigureAwait(false);
                List<RuntimeLogin> rows = await MysqlCommandHelper.QueryAsync(conn,
                    "SELECT * FROM runtime_logins" + sql.Where + sql.OrderBy + MysqlCommandHelper.Page(query.Offset, query.PageSize) + ";",
                    cmd => MysqlCommandHelper.Bind(cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
                return EnumerationResult<RuntimeLogin>.Create(query, rows, total);
            }
        }

        /// <inheritdoc />
        public async Task<int> CountCaptainsAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                long count = await MysqlCommandHelper.CountAsync(conn, "SELECT COUNT(*) FROM captains WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        MysqlCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
                return (int)count;
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountCaptainsByLoginAsync(string? tenantId, CancellationToken token = default)
        {
            string tenantCondition = tenantId == null ? String.Empty : " AND tenant_id = @tenant_id";
            List<KeyValuePair<string, int>> rows = await MysqlCommandHelper.QueryAsync(_ConnectionString,
                "SELECT login_id, COUNT(*) AS captain_count FROM captains WHERE login_id IS NOT NULL" + tenantCondition + " GROUP BY login_id;",
                cmd =>
                {
                    if (tenantId != null) MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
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
            await MysqlCommandHelper.WriteAsync(_ConnectionString, _WriteLock, async (MySqlConnection conn, MySqlTransaction tx) =>
            {
                changed = await MysqlCommandHelper.ExecuteAsync(conn, tx,
                    "UPDATE captains SET login_id = @replacement, last_update_utc = @now WHERE login_id = @login_id" + tenantCondition + ";",
                    cmd =>
                    {
                        MysqlCommandHelper.Add(cmd, "@replacement", String.IsNullOrWhiteSpace(replacementLoginId) ? null : replacementLoginId);
                        MysqlCommandHelper.AddDate(cmd, "@now", DateTime.UtcNow);
                        MysqlCommandHelper.Add(cmd, "@login_id", loginId);
                        if (tenantId != null) MysqlCommandHelper.Add(cmd, "@tenant_id", tenantId);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }

        #endregion

        #region Private-Methods

        private static void Bind(MySqlCommand cmd, RuntimeLogin login)
        {
            MysqlCommandHelper.Add(cmd, "@id", login.Id);
            MysqlCommandHelper.Add(cmd, "@tenant_id", login.TenantId);
            MysqlCommandHelper.Add(cmd, "@user_id", login.UserId);
            MysqlCommandHelper.Add(cmd, "@name", login.Name);
            MysqlCommandHelper.Add(cmd, "@runtime", login.Runtime.ToString());
            MysqlCommandHelper.Add(cmd, "@harbor_id", login.HarborId);
            MysqlCommandHelper.Add(cmd, "@host_key", RuntimeLoginQueryBuilder.HostKey(login.HarborId));
            MysqlCommandHelper.Add(cmd, "@host_platform", login.HostPlatform.ToString());
            MysqlCommandHelper.Add(cmd, "@mode", login.Mode.ToString());
            MysqlCommandHelper.Add(cmd, "@config_directory", login.ConfigDirectory);
            MysqlCommandHelper.Add(cmd, "@has_api_key", login.HasApiKey);
            MysqlCommandHelper.Add(cmd, "@api_key_preview", login.ApiKeyPreview);
            MysqlCommandHelper.AddDate(cmd, "@api_key_updated_utc", login.ApiKeyUpdatedUtc);
            MysqlCommandHelper.Add(cmd, "@account_email", login.AccountEmail);
            MysqlCommandHelper.Add(cmd, "@account_organization", login.AccountOrganization);
            MysqlCommandHelper.Add(cmd, "@account_plan", login.AccountPlan);
            MysqlCommandHelper.Add(cmd, "@status", login.Status.ToString());
            MysqlCommandHelper.Add(cmd, "@status_detail", login.StatusDetail);
            MysqlCommandHelper.AddDate(cmd, "@login_expires_utc", login.LoginExpiresUtc);
            MysqlCommandHelper.AddDate(cmd, "@last_verified_utc", login.LastVerifiedUtc);
            MysqlCommandHelper.AddDate(cmd, "@last_renewed_utc", login.LastRenewedUtc);
            MysqlCommandHelper.AddDate(cmd, "@last_renewal_attempt_utc", login.LastRenewalAttemptUtc);
            MysqlCommandHelper.Add(cmd, "@last_renewal_outcome", login.LastRenewalOutcome.HasValue ? login.LastRenewalOutcome.Value.ToString() : null);
            MysqlCommandHelper.Add(cmd, "@renewal_failure_streak", login.RenewalFailureStreak);
            MysqlCommandHelper.Add(cmd, "@max_concurrent_missions", login.MaxConcurrentMissions);
            MysqlCommandHelper.Add(cmd, "@notes", login.Notes);
            MysqlCommandHelper.Add(cmd, "@active", login.Active);
            MysqlCommandHelper.AddDate(cmd, "@created_utc", login.CreatedUtc);
            MysqlCommandHelper.AddDate(cmd, "@last_update_utc", login.LastUpdateUtc);
        }

        private static RuntimeLogin FromReader(MySqlDataReader reader)
        {
            RuntimeLogin login = new RuntimeLogin();
            login.Id = reader["id"].ToString()!;
            login.TenantId = MysqlCommandHelper.ReadString(reader["tenant_id"]);
            login.UserId = MysqlCommandHelper.ReadString(reader["user_id"]);
            login.Name = reader["name"].ToString()!;
            login.Runtime = MysqlCommandHelper.ReadEnum(reader["runtime"], AgentRuntimeEnum.ClaudeCode);
            login.HarborId = MysqlCommandHelper.ReadString(reader["harbor_id"]);
            login.HostPlatform = MysqlCommandHelper.ReadEnum(reader["host_platform"], HostPlatformEnum.Unknown);
            login.Mode = MysqlCommandHelper.ReadEnum(reader["mode"], RuntimeLoginModeEnum.ConfigDirectory);
            login.ConfigDirectory = MysqlCommandHelper.ReadString(reader["config_directory"]);
            login.HasApiKey = MysqlCommandHelper.ReadBool(reader["has_api_key"], false);
            login.ApiKeyPreview = MysqlCommandHelper.ReadString(reader["api_key_preview"]);
            login.ApiKeyUpdatedUtc = MysqlCommandHelper.ReadNullableDate(reader["api_key_updated_utc"]);
            login.AccountEmail = MysqlCommandHelper.ReadString(reader["account_email"]);
            login.AccountOrganization = MysqlCommandHelper.ReadString(reader["account_organization"]);
            login.AccountPlan = MysqlCommandHelper.ReadString(reader["account_plan"]);
            login.Status = MysqlCommandHelper.ReadEnum(reader["status"], RuntimeLoginStatusEnum.Unverified);
            login.StatusDetail = MysqlCommandHelper.ReadString(reader["status_detail"]);
            login.LoginExpiresUtc = MysqlCommandHelper.ReadNullableDate(reader["login_expires_utc"]);
            login.LastVerifiedUtc = MysqlCommandHelper.ReadNullableDate(reader["last_verified_utc"]);
            login.LastRenewedUtc = MysqlCommandHelper.ReadNullableDate(reader["last_renewed_utc"]);
            login.LastRenewalAttemptUtc = MysqlCommandHelper.ReadNullableDate(reader["last_renewal_attempt_utc"]);
            string? renewalOutcome = MysqlCommandHelper.ReadString(reader["last_renewal_outcome"]);
            login.LastRenewalOutcome = renewalOutcome != null && Enum.TryParse<RuntimeLoginRenewalOutcomeEnum>(renewalOutcome, true, out RuntimeLoginRenewalOutcomeEnum parsedOutcome) ? parsedOutcome : null;
            login.RenewalFailureStreak = MysqlCommandHelper.ReadInt(reader["renewal_failure_streak"], 0);
            login.MaxConcurrentMissions = MysqlCommandHelper.ReadNullableInt(reader["max_concurrent_missions"]);
            login.Notes = MysqlCommandHelper.ReadString(reader["notes"]);
            login.Active = MysqlCommandHelper.ReadBool(reader["active"], true);
            login.CreatedUtc = MysqlCommandHelper.ReadDate(reader["created_utc"]);
            login.LastUpdateUtc = MysqlCommandHelper.ReadDate(reader["last_update_utc"]);
            return login;
        }

        #endregion
    }
}
