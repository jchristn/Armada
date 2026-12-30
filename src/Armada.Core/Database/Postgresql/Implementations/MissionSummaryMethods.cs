namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using static Armada.Core.Database.Postgresql.Implementations.MissionMethods;

    /// <summary>Mission summary, status count, and history queries for PostgreSQL.</summary>
    internal sealed class MissionSummaryMethods
    {
        private readonly DatabaseSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Database settings.</param>
        /// <exception cref="ArgumentNullException">settings is null.</exception>
        internal MissionSummaryMethods(DatabaseSettings settings)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        internal const string MissionSummarySelectColumns = @"
id, tenant_id, user_id, voyage_id, vessel_id, captain_id, title, status, priority,
parent_mission_id, branch_strategy, depth, ready_utc, assigned_utc, wait_for_voyage_workers, branch_name, dock_id, process_id, pr_url, commit_hash,
employee_name, employee_id, duty, depends_on_mission_id, failure_reason, failure_kind, is_evaluation, requires_review, review_deny_action,
review_comment, reviewed_by_user_id, review_requested_utc, review_deadline_utc, reviewed_utc,
created_utc, started_utc, completed_utc, total_runtime_ms, last_update_utc,
LENGTH(COALESCE(description, '')) AS description_length,
LENGTH(COALESCE(diff_snapshot, '')) AS diff_snapshot_length,
LENGTH(COALESCE(agent_output, '')) AS agent_output_length";

        /// <inheritdoc />
        public async Task<MissionSummary?> ReadSummaryAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT " + MissionSummarySelectColumns + " FROM missions WHERE id = @id LIMIT 1;";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionSummaryFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<MissionSummary>> EnumerateSummariesAsync(EnumerationQuery query, CancellationToken token = default)
        {
            return await EnumerateSummariesCoreAsync(
                query,
                Array.Empty<string>(),
                Array.Empty<KeyValuePair<string, object?>>(),
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionSummary>> EnumerateSummariesByVoyageAsync(string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));
            return await EnumerateSummariesByColumnAsync("voyage_id", voyageId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, string>> EnumerateRescuesByVoyageAsync(string voyageId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));
            if (limit < 1) throw new ArgumentOutOfRangeException(nameof(limit));
            Dictionary<string, string> results = new Dictionary<string, string>(StringComparer.Ordinal);

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT id, rescue_of_mission_id FROM missions WHERE voyage_id = @voyage_id"
                        + " AND rescue_of_mission_id IS NOT NULL AND rescue_of_mission_id <> '' ORDER BY created_utc, id LIMIT @limit;";
                    cmd.Parameters.AddWithValue("@voyage_id", voyageId);
                    cmd.Parameters.AddWithValue("@limit", limit);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results[reader.GetString(0)] = reader.GetString(1);
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<MissionSummary>> EnumerateSummariesByVesselAsync(string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return await EnumerateSummariesByColumnAsync("vessel_id", vesselId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionSummary>> EnumerateSummariesByCaptainAsync(string captainId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            return await EnumerateSummariesByColumnAsync("captain_id", captainId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dictionary<MissionStatusEnum, int>> CountByStatusAsync(CancellationToken token = default)
        {
            return await CountByStatusCoreAsync(
                Array.Empty<string>(),
                Array.Empty<KeyValuePair<string, object?>>(),
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionHistoryPoint>> EnumerateHistoryPointsAsync(MissionHistoryQuery query, CancellationToken token = default)
        {
            return await EnumerateHistoryPointsCoreAsync(
                query,
                Array.Empty<string>(),
                Array.Empty<KeyValuePair<string, object?>>(),
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionHistoryBucketCount>> CountHistoryBucketsAsync(MissionHistoryQuery query, CancellationToken token = default)
        {
            return await CountHistoryBucketsCoreAsync(
                query,
                Array.Empty<string>(),
                Array.Empty<KeyValuePair<string, object?>>(),
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<MissionSummary?> ReadSummaryAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT " + MissionSummarySelectColumns + " FROM missions WHERE tenant_id = @tenant_id AND id = @id LIMIT 1;";
                    cmd.Parameters.AddWithValue("@tenant_id", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionSummaryFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<MissionSummary>> EnumerateSummariesAsync(string tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await EnumerateSummariesCoreAsync(
                query,
                new[] { "tenant_id = @tenant_id" },
                new[] { new KeyValuePair<string, object?>("@tenant_id", tenantId) },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionSummary>> EnumerateSummariesByVoyageAsync(string tenantId, string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));
            return await EnumerateTenantSummariesByColumnAsync(tenantId, "voyage_id", voyageId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionSummary>> EnumerateSummariesByVesselAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return await EnumerateTenantSummariesByColumnAsync(tenantId, "vessel_id", vesselId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionSummary>> EnumerateSummariesByCaptainAsync(string tenantId, string captainId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            return await EnumerateTenantSummariesByColumnAsync(tenantId, "captain_id", captainId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dictionary<MissionStatusEnum, int>> CountByStatusAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await CountByStatusCoreAsync(
                new[] { "tenant_id = @tenant_id" },
                new[] { new KeyValuePair<string, object?>("@tenant_id", tenantId) },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionHistoryPoint>> EnumerateHistoryPointsAsync(string tenantId, MissionHistoryQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await EnumerateHistoryPointsCoreAsync(
                query,
                new[] { "tenant_id = @tenant_id" },
                new[] { new KeyValuePair<string, object?>("@tenant_id", tenantId) },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionHistoryBucketCount>> CountHistoryBucketsAsync(string tenantId, MissionHistoryQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await CountHistoryBucketsCoreAsync(
                query,
                new[] { "tenant_id = @tenant_id" },
                new[] { new KeyValuePair<string, object?>("@tenant_id", tenantId) },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<MissionSummary?> ReadSummaryAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT " + MissionSummarySelectColumns + " FROM missions WHERE tenant_id = @tenant_id AND user_id = @user_id AND id = @id LIMIT 1;";
                    cmd.Parameters.AddWithValue("@tenant_id", tenantId);
                    cmd.Parameters.AddWithValue("@user_id", userId);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionSummaryFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<MissionSummary>> EnumerateSummariesAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId, userId);
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await EnumerateSummariesCoreAsync(
                query,
                new[] { "tenant_id = @tenant_id", "user_id = @user_id" },
                new[]
                {
                    new KeyValuePair<string, object?>("@tenant_id", tenantId),
                    new KeyValuePair<string, object?>("@user_id", userId)
                },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dictionary<MissionStatusEnum, int>> CountByStatusAsync(string tenantId, string userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await CountByStatusCoreAsync(
                new[] { "tenant_id = @tenant_id", "user_id = @user_id" },
                new[]
                {
                    new KeyValuePair<string, object?>("@tenant_id", tenantId),
                    new KeyValuePair<string, object?>("@user_id", userId)
                },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionHistoryPoint>> EnumerateHistoryPointsAsync(string tenantId, string userId, MissionHistoryQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await EnumerateHistoryPointsCoreAsync(
                query,
                new[] { "tenant_id = @tenant_id", "user_id = @user_id" },
                new[]
                {
                    new KeyValuePair<string, object?>("@tenant_id", tenantId),
                    new KeyValuePair<string, object?>("@user_id", userId)
                },
                token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<MissionHistoryBucketCount>> CountHistoryBucketsAsync(string tenantId, string userId, MissionHistoryQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await CountHistoryBucketsCoreAsync(
                query,
                new[] { "tenant_id = @tenant_id", "user_id = @user_id" },
                new[]
                {
                    new KeyValuePair<string, object?>("@tenant_id", tenantId),
                    new KeyValuePair<string, object?>("@user_id", userId)
                },
                token).ConfigureAwait(false);
        }

        internal async Task<EnumerationResult<MissionSummary>> EnumerateSummariesCoreAsync(
            EnumerationQuery? query,
            IEnumerable<string> baseConditions,
            IEnumerable<KeyValuePair<string, object?>> baseParameters,
            CancellationToken token)
        {
            query ??= new EnumerationQuery();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> countConditions = new List<string>(baseConditions);
                using (NpgsqlCommand countCmd = new NpgsqlCommand())
                {
                    countCmd.Connection = conn;
                    AddParameters(countCmd, baseParameters);
                    ApplyEnumerationFilters(query, countConditions, countCmd);
                    countCmd.CommandText = "SELECT COUNT(*) FROM missions" + BuildWhereClause(countConditions) + ";";
                    long totalCount = Convert.ToInt64(await countCmd.ExecuteScalarAsync(token).ConfigureAwait(false));

                    List<string> selectConditions = new List<string>(baseConditions);
                    using (NpgsqlCommand selectCmd = new NpgsqlCommand())
                    {
                        selectCmd.Connection = conn;
                        AddParameters(selectCmd, baseParameters);
                        ApplyEnumerationFilters(query, selectConditions, selectCmd);
                        string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
                        selectCmd.CommandText =
                            "SELECT " + MissionSummarySelectColumns +
                            " FROM missions" + BuildWhereClause(selectConditions) +
                            " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                            " LIMIT " + query.Limit + " OFFSET " + query.Offset + ";";
                        List<MissionSummary> results = new List<MissionSummary>();
                        using (NpgsqlDataReader reader = await selectCmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                        {
                            while (await reader.ReadAsync(token).ConfigureAwait(false))
                                results.Add(MissionSummaryFromReader(reader));
                        }

                        return EnumerationResult<MissionSummary>.Create(query, results, totalCount);
                    }
                }
            }
        }

        /// <inheritdoc />
        public async Task<List<MissionDurationSample>> EnumerateRecentDurationsByCaptainAsync(string captainId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (limit < 1 || limit > 1000) throw new ArgumentOutOfRangeException(nameof(limit), limit, "limit must be between 1 and 1000.");
            List<MissionDurationSample> results = new List<MissionDurationSample>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText =
                        "SELECT id, employee_name, started_utc, completed_utc FROM missions " +
                        "WHERE captain_id = @captain_id AND status = @status AND started_utc IS NOT NULL AND completed_utc IS NOT NULL " +
                        "ORDER BY completed_utc DESC LIMIT @limit;";
                    cmd.Parameters.AddWithValue("@captain_id", captainId);
                    cmd.Parameters.AddWithValue("@status", MissionStatusEnum.Complete.ToString());
                    cmd.Parameters.AddWithValue("@limit", limit);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                        {
                            DateTime? started = NullableDateTime(reader["started_utc"]);
                            DateTime? completed = NullableDateTime(reader["completed_utc"]);
                            if (!started.HasValue || !completed.HasValue) continue;
                            results.Add(new MissionDurationSample
                            {
                                MissionId = reader["id"]?.ToString() ?? String.Empty,
                                EmployeeName = reader["employee_name"] is DBNull ? null : reader["employee_name"]?.ToString(),
                                StartedUtc = started.Value,
                                CompletedUtc = completed.Value
                            });
                        }
                    }
                }
            }

            return results;
        }

        internal async Task<List<MissionSummary>> EnumerateSummariesByColumnAsync(string column, string value, CancellationToken token)
        {
            List<MissionSummary> results = new List<MissionSummary>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText =
                        "SELECT " + MissionSummarySelectColumns +
                        " FROM missions WHERE " + column + " = @value ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@value", value);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionSummaryFromReader(reader));
                    }
                }
            }

            return results;
        }

        internal async Task<List<MissionSummary>> EnumerateTenantSummariesByColumnAsync(string tenantId, string column, string value, CancellationToken token)
        {
            List<MissionSummary> results = new List<MissionSummary>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText =
                        "SELECT " + MissionSummarySelectColumns +
                        " FROM missions WHERE tenant_id = @tenant_id AND " + column + " = @value ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@tenant_id", tenantId);
                    cmd.Parameters.AddWithValue("@value", value);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionSummaryFromReader(reader));
                    }
                }
            }

            return results;
        }

        internal async Task<Dictionary<MissionStatusEnum, int>> CountByStatusCoreAsync(
            IEnumerable<string> baseConditions,
            IEnumerable<KeyValuePair<string, object?>> baseParameters,
            CancellationToken token)
        {
            Dictionary<MissionStatusEnum, int> results = new Dictionary<MissionStatusEnum, int>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    AddParameters(cmd, baseParameters);
                    cmd.CommandText = "SELECT status, COUNT(*) AS count FROM missions" + BuildWhereClause(baseConditions) + " GROUP BY status;";
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                        {
                            string statusValue = reader["status"].ToString() ?? String.Empty;
                            if (Enum.TryParse(statusValue, true, out MissionStatusEnum parsed))
                            {
                                results[parsed] = Convert.ToInt32(reader["count"]);
                            }
                        }
                    }
                }
            }

            return results;
        }

        internal async Task<List<MissionHistoryBucketCount>> CountHistoryBucketsCoreAsync(
            MissionHistoryQuery? query,
            IEnumerable<string> baseConditions,
            IEnumerable<KeyValuePair<string, object?>> baseParameters,
            CancellationToken token)
        {
            query ??= new MissionHistoryQuery();
            List<MissionHistoryBucketCount> results = new List<MissionHistoryBucketCount>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    List<string> conditions = new List<string>(baseConditions)
                    {
                        "created_utc >= @from_utc",
                        "created_utc < @to_utc"
                    };
                    AddParameters(cmd, baseParameters);
                    PostgresqlCommandHelper.AddDate(cmd, "@from_utc", query.FromUtc);
                    PostgresqlCommandHelper.AddDate(cmd, "@to_utc", query.ToUtc);
                    cmd.Parameters.AddWithValue("@start_epoch", query.AlignedStartEpochSeconds);
                    cmd.Parameters.AddWithValue("@bucket_seconds", query.BucketSeconds);
                    if (!String.IsNullOrEmpty(query.VesselId))
                    {
                        conditions.Add("vessel_id = @vessel_id");
                        cmd.Parameters.AddWithValue("@vessel_id", query.VesselId);
                    }
                    if (!String.IsNullOrEmpty(query.FleetId))
                    {
                        conditions.Add("vessel_id IN (SELECT id FROM vessels WHERE fleet_id = @fleet_id)");
                        cmd.Parameters.AddWithValue("@fleet_id", query.FleetId);
                    }

                    // One row per bucket and status, aggregated in the database: the result is bounded by the number of
                    // buckets times the number of statuses, never by the number of missions.
                    cmd.CommandText =
                        "SELECT bucket_index, status, COUNT(*) AS mission_count FROM (" +
                        "SELECT FLOOR((EXTRACT(EPOCH FROM created_utc) - @start_epoch) / @bucket_seconds) AS bucket_index, status FROM missions" +
                        BuildWhereClause(conditions) +
                        ") history_rows GROUP BY bucket_index, status ORDER BY bucket_index, status;";
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                        {
                            results.Add(new MissionHistoryBucketCount
                            {
                                BucketIndex = Convert.ToInt64(reader["bucket_index"], System.Globalization.CultureInfo.InvariantCulture),
                                Status = Enum.Parse<MissionStatusEnum>(reader["status"].ToString()!),
                                Count = Convert.ToInt64(reader["mission_count"], System.Globalization.CultureInfo.InvariantCulture)
                            });
                        }
                    }
                }
            }

            return results;
        }

        internal async Task<List<MissionHistoryPoint>> EnumerateHistoryPointsCoreAsync(
            MissionHistoryQuery? query,
            IEnumerable<string> baseConditions,
            IEnumerable<KeyValuePair<string, object?>> baseParameters,
            CancellationToken token)
        {
            query ??= new MissionHistoryQuery();
            List<MissionHistoryPoint> results = new List<MissionHistoryPoint>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    List<string> conditions = new List<string>(baseConditions)
                    {
                        "created_utc >= @from_utc",
                        "created_utc < @to_utc"
                    };
                    AddParameters(cmd, baseParameters);
                    PostgresqlCommandHelper.AddDate(cmd, "@from_utc", query.FromUtc);
                    PostgresqlCommandHelper.AddDate(cmd, "@to_utc", query.ToUtc);
                    if (!String.IsNullOrEmpty(query.VesselId))
                    {
                        conditions.Add("vessel_id = @vessel_id");
                        cmd.Parameters.AddWithValue("@vessel_id", query.VesselId);
                    }

                    cmd.CommandText =
                        "SELECT created_utc, status, vessel_id FROM missions" +
                        BuildWhereClause(conditions) +
                        " ORDER BY created_utc ASC;";
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                        {
                            results.Add(new MissionHistoryPoint
                            {
                                CreatedUtc = DateTime.SpecifyKind((DateTime)reader["created_utc"], DateTimeKind.Utc),
                                Status = Enum.Parse<MissionStatusEnum>(reader["status"].ToString()!),
                                VesselId = NullableString(reader["vessel_id"])
                            });
                        }
                    }
                }
            }

            return results;
        }

        internal static void ApplyEnumerationFilters(EnumerationQuery query, List<string> conditions, NpgsqlCommand cmd)
        {
            if (!String.IsNullOrWhiteSpace(query.Search))
            {
                conditions.Add(EnumerationSearch.Condition(EnumerationSearch.Missions));
                cmd.Parameters.AddWithValue(EnumerationSearch.Parameter, EnumerationSearch.Pattern(query.Search));
            }
            if (query.CreatedAfter.HasValue)
            {
                conditions.Add("created_utc > @created_after");
                PostgresqlCommandHelper.AddDate(cmd, "@created_after", query.CreatedAfter.Value);
            }
            if (query.CreatedBefore.HasValue)
            {
                conditions.Add("created_utc < @created_before");
                PostgresqlCommandHelper.AddDate(cmd, "@created_before", query.CreatedBefore.Value);
            }
            if (query.UpdatedAfter.HasValue)
            {
                conditions.Add("last_update_utc >= @updated_after");
                PostgresqlCommandHelper.AddDate(cmd, "@updated_after", query.UpdatedAfter.Value);
            }
            if (query.UpdatedBefore.HasValue)
            {
                conditions.Add("last_update_utc <= @updated_before");
                PostgresqlCommandHelper.AddDate(cmd, "@updated_before", query.UpdatedBefore.Value);
            }
            if (!String.IsNullOrEmpty(query.Status))
            {
                conditions.Add("status = @status");
                cmd.Parameters.AddWithValue("@status", query.Status);
            }
            if (!String.IsNullOrEmpty(query.VoyageId))
            {
                conditions.Add("voyage_id = @voyage_id");
                cmd.Parameters.AddWithValue("@voyage_id", query.VoyageId);
            }
            if (!String.IsNullOrEmpty(query.VesselId))
            {
                conditions.Add("vessel_id = @vessel_id");
                cmd.Parameters.AddWithValue("@vessel_id", query.VesselId);
            }
            if (!String.IsNullOrEmpty(query.CaptainId))
            {
                conditions.Add("captain_id = @captain_id");
                cmd.Parameters.AddWithValue("@captain_id", query.CaptainId);
            }
            if (!String.IsNullOrWhiteSpace(query.Employee))
            {
                conditions.Add(MissionEmployeeFilter.Condition);
                cmd.Parameters.AddWithValue(MissionEmployeeFilter.Parameter, query.Employee.Trim());
            }
            if (!String.IsNullOrEmpty(query.ParentMissionId))
            {
                conditions.Add("parent_mission_id = @parent_mission_id");
                cmd.Parameters.AddWithValue("@parent_mission_id", query.ParentMissionId);
            }
            if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
            if (query.WaitingGate.HasValue)
            {
                conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                cmd.Parameters.AddWithValue("@waiting_gate", query.WaitingGate.Value.ToString());
            }
            if (!String.IsNullOrEmpty(query.MissionId))
            {
                conditions.Add("id = @mission_id");
                cmd.Parameters.AddWithValue("@mission_id", query.MissionId);
            }
        }

        internal static void AddParameters(NpgsqlCommand cmd, IEnumerable<KeyValuePair<string, object?>> parameters)
        {
            foreach (KeyValuePair<string, object?> parameter in parameters)
            {
                cmd.Parameters.AddWithValue(parameter.Key, parameter.Value ?? DBNull.Value);
            }
        }

        internal static string BuildWhereClause(IEnumerable<string> conditions)
        {
            List<string> conditionList = new List<string>(conditions);
            return conditionList.Count > 0 ? " WHERE " + String.Join(" AND ", conditionList) : String.Empty;
        }

        internal static MissionSummary MissionSummaryFromReader(NpgsqlDataReader reader)
        {
            MissionSummary summary = new MissionSummary
            {
                Id = reader["id"].ToString() ?? String.Empty,
                TenantId = NullableString(reader["tenant_id"]),
                UserId = NullableString(reader["user_id"]),
                VoyageId = NullableString(reader["voyage_id"]),
                VesselId = NullableString(reader["vessel_id"]),
                CaptainId = NullableString(reader["captain_id"]),
                Title = reader["title"].ToString() ?? String.Empty,
                Status = Enum.Parse<MissionStatusEnum>(reader["status"].ToString()!),
                Priority = Convert.ToInt32(reader["priority"]),
                ParentMissionId = NullableString(reader["parent_mission_id"]),
                BranchStrategy = Enum.TryParse(reader["branch_strategy"].ToString(), out MissionBranchStrategyEnum strategy) ? strategy : MissionBranchStrategyEnum.New,
                Depth = reader["depth"] == DBNull.Value ? 0 : Math.Clamp(Convert.ToInt32(reader["depth"]), 0, 16),
                ReadyUtc = NullableDateTime(reader["ready_utc"]),
                AssignedUtc = NullableDateTime(reader["assigned_utc"]),
                WaitForVoyageWorkers = reader["wait_for_voyage_workers"] != DBNull.Value && Convert.ToBoolean(reader["wait_for_voyage_workers"]),
                BranchName = NullableString(reader["branch_name"]),
                DockId = NullableString(reader["dock_id"]),
                ProcessId = NullableInt(reader["process_id"]),
                PrUrl = NullableString(reader["pr_url"]),
                CommitHash = NullableString(reader["commit_hash"]),
                EmployeeName = NullableString(reader["employee_name"]),
                EmployeeId = EmployeeColumns.ReadId(reader),
                Duty = EmployeeColumns.ReadDuty(reader),
                DependsOnMissionId = NullableString(reader["depends_on_mission_id"]),
                FailureReason = NullableString(reader["failure_reason"]),
                FailureKind = MissionFailureKindColumn.FromDbValue(reader["failure_kind"]),
                RequiresReview = reader["requires_review"] != DBNull.Value && Convert.ToBoolean(reader["requires_review"]),
                IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToBoolean(reader["is_evaluation"]),
                ReviewComment = NullableString(reader["review_comment"]),
                ReviewedByUserId = NullableString(reader["reviewed_by_user_id"]),
                ReviewRequestedUtc = NullableDateTime(reader["review_requested_utc"]),
                ReviewDeadlineUtc = NullableDateTime(reader["review_deadline_utc"]),
                ReviewedUtc = NullableDateTime(reader["reviewed_utc"]),
                DescriptionLength = Convert.ToInt32(reader["description_length"]),
                DiffSnapshotLength = Convert.ToInt32(reader["diff_snapshot_length"]),
                AgentOutputLength = Convert.ToInt32(reader["agent_output_length"]),
                CreatedUtc = DateTime.SpecifyKind((DateTime)reader["created_utc"], DateTimeKind.Utc),
                StartedUtc = NullableDateTime(reader["started_utc"]),
                CompletedUtc = NullableDateTime(reader["completed_utc"]),
                TotalRuntimeMs = NullableLong(reader["total_runtime_ms"]),
                LastUpdateUtc = DateTime.SpecifyKind((DateTime)reader["last_update_utc"], DateTimeKind.Utc)
            };

            string? reviewDenyAction = NullableString(reader["review_deny_action"]);
            if (!String.IsNullOrEmpty(reviewDenyAction) &&
                Enum.TryParse(reviewDenyAction, true, out ReviewDenyActionEnum parsed))
            {
                summary.ReviewDenyAction = parsed;
            }

            return summary;
        }
    }
}
