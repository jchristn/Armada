namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads and writes the hosted-platform columns and tables of migrations 155 and 198 (the tenant state, tenant_entitlements,
    /// tenant_create_requests) on an open connection of either provider. <c>isoText</c> is true on SQLite, where
    /// timestamps are ISO 8601 text. Stateless and thread safe.
    /// </summary>
    internal static class TenantHostingStore
    {
        private const string _EntitlementColumns = "tenant_id, plan_name, max_users, max_captains, max_harbors, max_vessels, max_concurrent_missions, retention_days, last_update_utc, max_employees, max_executives, max_shadow_replays_per_day, finding_retention_days, message_retention_days, max_peers, max_peer_tasks_per_hour, max_artifact_storage_bytes, max_scratch_storage_bytes, max_tool_servers, max_secrets, max_registries, max_standing_orders, max_wakes_per_day, max_triggers";

        internal static async Task WriteStateAsync(DbConnection connection, DbTransaction? transaction, bool isoText, TenantMetadata tenant, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "UPDATE tenants SET state = @state, state_reason = @state_reason, state_changed_utc = @state_changed_utc, "
                + "deletion_scheduled_utc = @deletion_scheduled_utc, time_zone = COALESCE(@time_zone, time_zone) WHERE id = @id;";
            CaptainTargetColumns.Add(command, "@time_zone", tenant.TimeZone);
            CaptainTargetColumns.Add(command, "@state", tenant.State.ToString());
            CaptainTargetColumns.Add(command, "@state_reason", tenant.StateReason);
            CaptainTargetColumns.Add(command, "@state_changed_utc", DateParameter(isoText, tenant.StateChangedUtc));
            CaptainTargetColumns.Add(command, "@deletion_scheduled_utc", DateParameter(isoText, tenant.DeletionScheduledUtc));
            CaptainTargetColumns.Add(command, "@id", tenant.Id);
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        internal static void ReadState(DbDataReader reader, TenantMetadata tenant)
        {
            int stateOrdinal = OrdinalOrMinus(reader, "state");
            if (stateOrdinal < 0) return;
            string? state = reader.IsDBNull(stateOrdinal) ? null : Convert.ToString(reader.GetValue(stateOrdinal), CultureInfo.InvariantCulture);
            tenant.State = !String.IsNullOrEmpty(state) && Enum.TryParse(state, true, out TenantStateEnum parsed) ? parsed : TenantStateEnum.Active;
            int reasonOrdinal = OrdinalOrMinus(reader, "state_reason");
            if (reasonOrdinal >= 0 && !reader.IsDBNull(reasonOrdinal)) tenant.StateReason = Convert.ToString(reader.GetValue(reasonOrdinal), CultureInfo.InvariantCulture);
            tenant.StateChangedUtc = ReadDate(reader, "state_changed_utc");
            tenant.DeletionScheduledUtc = ReadDate(reader, "deletion_scheduled_utc");
            int zoneOrdinal = OrdinalOrMinus(reader, "time_zone");
            if (zoneOrdinal >= 0 && !reader.IsDBNull(zoneOrdinal)) tenant.TimeZone = Convert.ToString(reader.GetValue(zoneOrdinal), CultureInfo.InvariantCulture);
        }

        internal static async Task<TenantEntitlements?> ReadEntitlementsAsync(DbConnection connection, string tenantId, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT " + _EntitlementColumns + " FROM " + HostedTenancySchema.EntitlementsTable + " WHERE tenant_id = @tenant_id;";
            CaptainTargetColumns.Add(command, "@tenant_id", tenantId);
            using DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
            if (!await reader.ReadAsync(token).ConfigureAwait(false)) return null;
            TenantEntitlements entitlements = new TenantEntitlements(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? tenantId);
            entitlements.PlanName = reader.IsDBNull(1) ? null : Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture);
            entitlements.MaxUsers = NullableInt(reader, 2);
            entitlements.MaxCaptains = NullableInt(reader, 3);
            entitlements.MaxHarbors = NullableInt(reader, 4);
            entitlements.MaxVessels = NullableInt(reader, 5);
            entitlements.MaxConcurrentMissions = NullableInt(reader, 6);
            entitlements.RetentionDays = NullableInt(reader, 7);
            entitlements.LastUpdateUtc = ToDate(reader.GetValue(8)) ?? DateTime.UtcNow;
            entitlements.MaxEmployees = NullableInt(reader, 9);
            entitlements.MaxExecutives = NullableInt(reader, 10);
            entitlements.MaxShadowReplaysPerDay = NullableInt(reader, 11);
            entitlements.FindingRetentionDays = NullableInt(reader, 12);
            entitlements.MessageRetentionDays = NullableInt(reader, 13);
            entitlements.MaxPeers = NullableInt(reader, 14);
            entitlements.MaxPeerTasksPerHour = NullableInt(reader, 15);
            entitlements.MaxArtifactStorageBytes = NullableLong(reader, 16);
            entitlements.MaxScratchStorageBytes = NullableLong(reader, 17);
            entitlements.MaxToolServers = NullableInt(reader, 18);
            entitlements.MaxSecrets = NullableInt(reader, 19);
            entitlements.MaxRegistries = NullableInt(reader, 20);
            entitlements.MaxStandingOrders = NullableInt(reader, 21);
            entitlements.MaxWakesPerDay = NullableInt(reader, 22);
            entitlements.MaxTriggers = NullableInt(reader, 23);
            return entitlements;
        }

        internal static async Task UpsertEntitlementsAsync(DbConnection connection, bool isoText, TenantEntitlements entitlements, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "INSERT INTO " + HostedTenancySchema.EntitlementsTable + " (" + _EntitlementColumns + ") VALUES (@tenant_id, @plan_name, "
                + "@max_users, @max_captains, @max_harbors, @max_vessels, @max_concurrent_missions, @retention_days, @last_update_utc, @max_employees, @max_executives, @max_shadow_replays_per_day, @finding_retention_days, @message_retention_days, @max_peers, @max_peer_tasks_per_hour, @max_artifact_storage_bytes, @max_scratch_storage_bytes, @max_tool_servers, @max_secrets, @max_registries, @max_standing_orders, @max_wakes_per_day, @max_triggers) "
                + "ON CONFLICT (tenant_id) DO UPDATE SET plan_name = @plan_name, max_users = @max_users, max_captains = @max_captains, "
                + "max_harbors = @max_harbors, max_vessels = @max_vessels, max_concurrent_missions = @max_concurrent_missions, "
                + "retention_days = @retention_days, last_update_utc = @last_update_utc, max_employees = @max_employees, max_executives = @max_executives, max_shadow_replays_per_day = @max_shadow_replays_per_day, finding_retention_days = @finding_retention_days, message_retention_days = @message_retention_days, max_peers = @max_peers, max_peer_tasks_per_hour = @max_peer_tasks_per_hour, "
                + "max_artifact_storage_bytes = @max_artifact_storage_bytes, max_scratch_storage_bytes = @max_scratch_storage_bytes, max_tool_servers = @max_tool_servers, max_secrets = @max_secrets, max_registries = @max_registries, "
                + "max_standing_orders = @max_standing_orders, max_wakes_per_day = @max_wakes_per_day, max_triggers = @max_triggers;";
            CaptainTargetColumns.Add(command, "@tenant_id", entitlements.TenantId);
            CaptainTargetColumns.Add(command, "@plan_name", entitlements.PlanName);
            CaptainTargetColumns.Add(command, "@max_users", entitlements.MaxUsers);
            CaptainTargetColumns.Add(command, "@max_captains", entitlements.MaxCaptains);
            CaptainTargetColumns.Add(command, "@max_harbors", entitlements.MaxHarbors);
            CaptainTargetColumns.Add(command, "@max_vessels", entitlements.MaxVessels);
            CaptainTargetColumns.Add(command, "@max_concurrent_missions", entitlements.MaxConcurrentMissions);
            CaptainTargetColumns.Add(command, "@retention_days", entitlements.RetentionDays);
            CaptainTargetColumns.Add(command, "@max_employees", entitlements.MaxEmployees);
            CaptainTargetColumns.Add(command, "@max_executives", entitlements.MaxExecutives);
            CaptainTargetColumns.Add(command, "@max_shadow_replays_per_day", entitlements.MaxShadowReplaysPerDay);
            CaptainTargetColumns.Add(command, "@finding_retention_days", entitlements.FindingRetentionDays);
            CaptainTargetColumns.Add(command, "@message_retention_days", entitlements.MessageRetentionDays);
            CaptainTargetColumns.Add(command, "@max_peers", entitlements.MaxPeers);
            CaptainTargetColumns.Add(command, "@max_peer_tasks_per_hour", entitlements.MaxPeerTasksPerHour);
            CaptainTargetColumns.Add(command, "@max_artifact_storage_bytes", entitlements.MaxArtifactStorageBytes);
            CaptainTargetColumns.Add(command, "@max_scratch_storage_bytes", entitlements.MaxScratchStorageBytes);
            CaptainTargetColumns.Add(command, "@max_tool_servers", entitlements.MaxToolServers);
            CaptainTargetColumns.Add(command, "@max_secrets", entitlements.MaxSecrets);
            CaptainTargetColumns.Add(command, "@max_registries", entitlements.MaxRegistries);
            CaptainTargetColumns.Add(command, "@max_standing_orders", entitlements.MaxStandingOrders);
            CaptainTargetColumns.Add(command, "@max_wakes_per_day", entitlements.MaxWakesPerDay);
            CaptainTargetColumns.Add(command, "@max_triggers", entitlements.MaxTriggers);
            CaptainTargetColumns.Add(command, "@last_update_utc", DateParameter(isoText, entitlements.LastUpdateUtc));
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        internal static async Task DeleteEntitlementsAsync(DbConnection connection, DbTransaction? transaction, string tenantId, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM " + HostedTenancySchema.EntitlementsTable + " WHERE tenant_id = @tenant_id;";
            CaptainTargetColumns.Add(command, "@tenant_id", tenantId);
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        /// <summary>
        /// Tables whose rows <see cref="CountRowsAsync"/> may count, each with a tenant_id and created_utc column.
        /// </summary>
        internal static readonly string[] CountableTables = new[] { "users", "captains", "harbors", "vessels", "fleets", "missions", "voyages", "credentials", "events", "docks", "merge_entries", "employees", "pipelines", "releases", "wakes" };

        /// <summary>
        /// Token usage columns <see cref="SumTokenUsageAsync"/> may sum.
        /// </summary>
        internal static readonly string[] TokenUsageColumns = new[] { "input_tokens", "output_tokens", "cached_tokens", "total_tokens" };

        internal static async Task<long> CountRowsAsync(DbConnection connection, bool isoText, string tenantId, string table, DateTime? fromUtc, DateTime? toUtc, CancellationToken token)
        {
            if (Array.IndexOf(CountableTables, table) < 0) throw new ArgumentOutOfRangeException(nameof(table), "Table '" + table + "' cannot be counted.");
            using DbCommand command = connection.CreateCommand();
            string sql = "SELECT COUNT(*) FROM " + table + " WHERE tenant_id = @tenant_id";
            if (fromUtc.HasValue) { sql += " AND created_utc >= @from_utc"; CaptainTargetColumns.Add(command, "@from_utc", DateParameter(isoText, fromUtc)); }
            if (toUtc.HasValue) { sql += " AND created_utc < @to_utc"; CaptainTargetColumns.Add(command, "@to_utc", DateParameter(isoText, toUtc)); }
            command.CommandText = sql + ";";
            CaptainTargetColumns.Add(command, "@tenant_id", tenantId);
            object? result = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
            return result == null || result is DBNull ? 0 : Convert.ToInt64(result, CultureInfo.InvariantCulture);
        }

        internal static async Task<long> SumTokenUsageAsync(DbConnection connection, bool isoText, string tenantId, string column, DateTime fromUtc, DateTime toUtc, CancellationToken token)
        {
            if (Array.IndexOf(TokenUsageColumns, column) < 0) throw new ArgumentOutOfRangeException(nameof(column), "Column '" + column + "' cannot be summed.");
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COALESCE(SUM(" + column + "), 0) FROM token_usage WHERE tenant_id = @tenant_id AND created_utc >= @from_utc AND created_utc < @to_utc;";
            CaptainTargetColumns.Add(command, "@tenant_id", tenantId);
            CaptainTargetColumns.Add(command, "@from_utc", DateParameter(isoText, fromUtc));
            CaptainTargetColumns.Add(command, "@to_utc", DateParameter(isoText, toUtc));
            object? result = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
            return result == null || result is DBNull ? 0 : Convert.ToInt64(result, CultureInfo.InvariantCulture);
        }

        internal static async Task<List<TenantPurgeTableCount>> PurgeRowsAsync(DbConnection connection, bool sqlite, string tenantId, CancellationToken token)
        {
            List<string> tables = new List<string>();
            using (DbCommand list = connection.CreateCommand())
            {
                list.CommandText = sqlite
                    ? "SELECT m.name FROM sqlite_master m JOIN pragma_table_info(m.name) p WHERE m.type = 'table' AND p.name = 'tenant_id' ORDER BY m.name;"
                    : "SELECT table_name FROM information_schema.columns WHERE column_name = 'tenant_id' AND table_schema = current_schema() ORDER BY table_name;";
                using DbDataReader reader = await list.ExecuteReaderAsync(token).ConfigureAwait(false);
                while (await reader.ReadAsync(token).ConfigureAwait(false))
                {
                    string? name = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
                    if (!String.IsNullOrEmpty(name) && IsPlainIdentifier(name)) tables.Add(name);
                }
            }

            // Rows that other tables reference must go after those tables: retry what a foreign key refused, up to one
            // pass per table.
            List<TenantPurgeTableCount> counts = new List<TenantPurgeTableCount>();
            List<string> pending = new List<string>(tables);
            Exception? lastError = null;
            for (int pass = 0; pass <= tables.Count && pending.Count > 0; pass++)
            {
                List<string> failed = new List<string>();
                foreach (string table in pending)
                {
                    try
                    {
                        using DbCommand delete = connection.CreateCommand();
                        delete.CommandText = "DELETE FROM " + table + " WHERE tenant_id = @tenant_id;";
                        CaptainTargetColumns.Add(delete, "@tenant_id", tenantId);
                        int rows = await delete.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        if (rows > 0) Accumulate(counts, table, rows);
                    }
                    catch (DbException ex)
                    {
                        lastError = ex;
                        failed.Add(table);
                    }
                }
                if (failed.Count == pending.Count) break;
                pending = failed;
            }
            if (pending.Count > 0) throw new InvalidOperationException("Purging tenant " + tenantId + " left rows in " + String.Join(", ", pending) + ".", lastError);

            using (DbCommand tenantRow = connection.CreateCommand())
            {
                tenantRow.CommandText = "DELETE FROM tenants WHERE id = @tenant_id;";
                CaptainTargetColumns.Add(tenantRow, "@tenant_id", tenantId);
                int rows = await tenantRow.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                if (rows > 0) Accumulate(counts, "tenants", rows);
            }
            return counts;
        }

        private static void Accumulate(List<TenantPurgeTableCount> counts, string table, int rows)
        {
            foreach (TenantPurgeTableCount existing in counts)
            {
                if (String.Equals(existing.Table, table, StringComparison.Ordinal)) { existing.Rows += rows; return; }
            }
            counts.Add(new TenantPurgeTableCount { Table = table, Rows = rows });
        }

        private static bool IsPlainIdentifier(string name)
        {
            foreach (char c in name)
            {
                if (!(c == '_' || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))) return false;
            }
            return name.Length > 0;
        }

        private static object? DateParameter(bool isoText, DateTime? value)
        {
            if (!value.HasValue) return null;
            DateTime utc = DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
            return isoText ? SqliteDatabaseDriver.ToIso8601(utc) : (object)DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
        }

        private static int? NullableInt(DbDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? null : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static long? NullableLong(DbDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? null : Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static DateTime? ReadDate(DbDataReader reader, string column)
        {
            int ordinal = OrdinalOrMinus(reader, column);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return null;
            return ToDate(reader.GetValue(ordinal));
        }

        private static DateTime? ToDate(object value)
        {
            if (value is DateTime date) return DateTime.SpecifyKind(date, DateTimeKind.Utc);
            string? text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (String.IsNullOrEmpty(text)) return null;
            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)) return parsed;
            return null;
        }

        private static int OrdinalOrMinus(DbDataReader reader, string column)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (String.Equals(reader.GetName(i), column, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }
    }
}
