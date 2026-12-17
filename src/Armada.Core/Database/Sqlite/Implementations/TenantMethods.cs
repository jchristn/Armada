namespace Armada.Core.Database.Sqlite.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using SyslogLogging;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// SQLite implementation of tenant database operations.
    /// </summary>
    public class TenantMethods : ITenantMethods
    {
        #region Private-Members

#pragma warning disable CS0414
        private readonly string _Header = "[TenantMethods] ";
#pragma warning restore CS0414
        private readonly SqliteDatabaseDriver _Driver;
        private readonly DatabaseSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">SQLite database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public TenantMethods(SqliteDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            _Driver = driver ?? throw new ArgumentNullException(nameof(driver));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<TenantMetadata> CreateAsync(TenantMetadata tenant, CancellationToken token = default)
        {
            if (tenant == null) throw new ArgumentNullException(nameof(tenant));
            tenant.LastUpdateUtc = DateTime.UtcNow;

            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"INSERT INTO tenants (id, name, active, is_protected, created_utc, last_update_utc)
                            VALUES (@id, @name, @active, @is_protected, @created_utc, @last_update_utc);";
                    cmd.Parameters.AddWithValue("@id", tenant.Id);
                    cmd.Parameters.AddWithValue("@name", tenant.Name);
                    cmd.Parameters.AddWithValue("@active", tenant.Active ? 1 : 0);
                    cmd.Parameters.AddWithValue("@is_protected", tenant.IsProtected ? 1 : 0);
                    cmd.Parameters.AddWithValue("@created_utc", SqliteDatabaseDriver.ToIso8601(tenant.CreatedUtc));
                    cmd.Parameters.AddWithValue("@last_update_utc", SqliteDatabaseDriver.ToIso8601(tenant.LastUpdateUtc));
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
                await TenantHostingStore.WriteStateAsync(conn, null, true, tenant, token).ConfigureAwait(false);
            }

            return tenant;
        }

        /// <inheritdoc />
        public async Task<TenantMetadata?> ReadAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM tenants WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return SqliteDatabaseDriver.TenantFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<TenantMetadata?> ReadByNameAsync(string name, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM tenants WHERE name = @name;";
                    cmd.Parameters.AddWithValue("@name", name);
                    using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return SqliteDatabaseDriver.TenantFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<TenantMetadata> UpdateAsync(TenantMetadata tenant, CancellationToken token = default)
        {
            if (tenant == null) throw new ArgumentNullException(nameof(tenant));
            tenant.LastUpdateUtc = DateTime.UtcNow;

            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"UPDATE tenants SET
                            name = @name,
                            active = @active,
                            is_protected = @is_protected,
                            last_update_utc = @last_update_utc
                            WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", tenant.Id);
                    cmd.Parameters.AddWithValue("@name", tenant.Name);
                    cmd.Parameters.AddWithValue("@active", tenant.Active ? 1 : 0);
                    cmd.Parameters.AddWithValue("@is_protected", tenant.IsProtected ? 1 : 0);
                    cmd.Parameters.AddWithValue("@last_update_utc", SqliteDatabaseDriver.ToIso8601(tenant.LastUpdateUtc));
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
                await TenantHostingStore.WriteStateAsync(conn, null, true, tenant, token).ConfigureAwait(false);
            }

            return tenant;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteTransaction transaction = (SqliteTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    foreach (string table in new[] { "captain_selection_execution_events", "usage_budget_reservations", "captain_selection_windows", "captain_selection_candidate_reasons", "captain_selection_omitted_candidates", "captain_selection_candidates", "usage_untracked_executions", "usage_account_cooldowns", "captain_selection_decisions", "captain_selection_policy_revisions", "usage_snapshot_captains", "usage_snapshots", "usage_latest_state", "usage_account_memberships", "usage_hourly_rollups", "tenant_entitlements", "tenants" })
                    {
                        using (SqliteCommand cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = transaction;
                            cmd.CommandText = "DELETE FROM " + table + (table == "tenants" ? " WHERE id = @id;" : " WHERE tenant_id = @id;");
                            cmd.Parameters.AddWithValue("@id", id);
                            await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        }
                    }
                    await transaction.CommitAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <inheritdoc />
        public async Task<List<TenantMetadata>> EnumerateAsync(CancellationToken token = default)
        {
            List<TenantMetadata> results = new List<TenantMetadata>();

            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM tenants WHERE id != @system_id ORDER BY name;";
                    cmd.Parameters.AddWithValue("@system_id", "ten_system");
                    using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(SqliteDatabaseDriver.TenantFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<TenantMetadata>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) query = new EnumerationQuery();

            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> conditions = new List<string>();
                List<SqliteParameter> parameters = new List<SqliteParameter>();

                conditions.Add("id != @system_id");
                parameters.Add(new SqliteParameter("@system_id", "ten_system"));

                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(new SqliteParameter("@created_after", SqliteDatabaseDriver.ToIso8601(query.CreatedAfter.Value)));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(new SqliteParameter("@created_before", SqliteDatabaseDriver.ToIso8601(query.CreatedBefore.Value)));
                }

                string whereClause = " WHERE " + string.Join(" AND ", conditions);
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

                // Count
                long totalCount = 0;
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM tenants" + whereClause + ";";
                    foreach (SqliteParameter p in parameters) cmd.Parameters.Add(new SqliteParameter(p.ParameterName, p.Value));
                    totalCount = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                }

                // Query
                List<TenantMetadata> results = new List<TenantMetadata>();
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM tenants" + whereClause +
                        " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                        " LIMIT " + query.Limit + " OFFSET " + query.Offset + ";";
                    foreach (SqliteParameter p in parameters) cmd.Parameters.Add(new SqliteParameter(p.ParameterName, p.Value));
                    using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(SqliteDatabaseDriver.TenantFromReader(reader));
                    }
                }

                return EnumerationResult<TenantMetadata>.Create(query, results, totalCount);
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM tenants WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    long count = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                    return count > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAnyAsync(CancellationToken token = default)
        {
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM tenants;";
                    long count = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                    return count > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<TenantEntitlements?> ReadEntitlementsAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.ReadEntitlementsAsync(conn, tenantId, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<TenantEntitlements> UpsertEntitlementsAsync(TenantEntitlements entitlements, CancellationToken token = default)
        {
            if (entitlements == null) throw new ArgumentNullException(nameof(entitlements));
            entitlements.LastUpdateUtc = DateTime.UtcNow;
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                await TenantHostingStore.UpsertEntitlementsAsync(conn, true, entitlements, token).ConfigureAwait(false);
            }
            return entitlements;
        }

        /// <inheritdoc />
        public async Task<List<TenantMetadata>> EnumerateByStateAsync(TenantStateEnum state, CancellationToken token = default)
        {
            List<TenantMetadata> results = new List<TenantMetadata>();
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = state == TenantStateEnum.Active
                        ? "SELECT * FROM tenants WHERE (state = @state OR state IS NULL) AND id != @system_id ORDER BY created_utc;"
                        : "SELECT * FROM tenants WHERE state = @state AND id != @system_id ORDER BY created_utc;";
                    cmd.Parameters.AddWithValue("@state", state.ToString());
                    cmd.Parameters.AddWithValue("@system_id", "ten_system");
                    using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(SqliteDatabaseDriver.TenantFromReader(reader));
                    }
                }
            }
            return results;
        }

        /// <inheritdoc />
        public async Task<TenantCreateRecord?> ReadCreateRecordAsync(string idempotencyKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(idempotencyKey)) throw new ArgumentNullException(nameof(idempotencyKey));
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.ReadCreateRecordAsync(conn, idempotencyKey, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimCreateRecordAsync(TenantCreateRecord record, CancellationToken token = default)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.TryClaimCreateRecordAsync(conn, true, record, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task CompleteCreateRecordAsync(string idempotencyKey, string tenantId, string responseJson, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(idempotencyKey)) throw new ArgumentNullException(nameof(idempotencyKey));
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (responseJson == null) throw new ArgumentNullException(nameof(responseJson));
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                await TenantHostingStore.CompleteCreateRecordAsync(conn, idempotencyKey, tenantId, responseJson, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task ReleaseCreateRecordAsync(string idempotencyKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(idempotencyKey)) throw new ArgumentNullException(nameof(idempotencyKey));
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                await TenantHostingStore.ReleaseCreateRecordAsync(conn, idempotencyKey, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<long> CountRowsAsync(string tenantId, string table, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(table)) throw new ArgumentNullException(nameof(table));
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.CountRowsAsync(conn, true, tenantId, table, fromUtc, toUtc, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<long> SumTokenUsageAsync(string tenantId, string column, DateTime fromUtc, DateTime toUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(column)) throw new ArgumentNullException(nameof(column));
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.SumTokenUsageAsync(conn, true, tenantId, column, fromUtc, toUtc, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<List<TenantPurgeTableCount>> PurgeRowsAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.PurgeRowsAsync(conn, true, tenantId, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<int> PruneCreateRecordsAsync(DateTime olderThanUtc, CancellationToken token = default)
        {
            using (SqliteWriteLease writeLease = await _Driver.WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await TenantHostingStore.PruneCreateRecordsAsync(conn, true, olderThanUtc, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}

