namespace Armada.Core.Database.Postgresql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Secrets;
    using Npgsql;
    using SyslogLogging;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// PostgreSQL implementation of mission database operations.
    /// </summary>
    public class MissionMethods : IMissionMethods
    {
        #region Private-Members

#pragma warning disable CS0414
        private string _Header = "[MissionMethods] ";
#pragma warning restore CS0414
        private PostgresqlDatabaseDriver _Driver;
        private DatabaseSettings _Settings;
        private readonly MissionSummaryMethods _Summaries;
        private LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="driver">PostgreSQL database driver.</param>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public MissionMethods(PostgresqlDatabaseDriver driver, DatabaseSettings settings, LoggingModule logging)
        {
            _Driver = driver ?? throw new ArgumentNullException(nameof(driver));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Summaries = new MissionSummaryMethods(_Settings);
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a mission.
        /// </summary>
        /// <param name="mission">Mission to create.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Created mission.</returns>
        public async Task<Mission> CreateAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            mission.LastUpdateUtc = DateTime.UtcNow;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                await InsertMissionAsync(conn, null, mission, token).ConfigureAwait(false);

                await TouchVoyageAsync(conn, mission.VoyageId, mission.LastUpdateUtc, token).ConfigureAwait(false);
            }

            return mission;
        }

        /// <inheritdoc />
        public async Task CreateChainAsync(IReadOnlyList<Mission> created, IReadOnlyList<MissionDependencyUpdate> repointed, CancellationToken token = default)
        {
            if (created == null) throw new ArgumentNullException(nameof(created));
            if (repointed == null) throw new ArgumentNullException(nameof(repointed));
            if (created.Count == 0 && repointed.Count == 0) return;
            foreach (Mission mission in created) mission.LastUpdateUtc = DateTime.UtcNow;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlTransaction tx = (NpgsqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    foreach (Mission mission in created)
                        await InsertMissionAsync(conn, tx, mission, token).ConfigureAwait(false);
                    foreach (MissionDependencyUpdate update in repointed)
                    {
                        using (NpgsqlCommand cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tx;
                            cmd.CommandText = "UPDATE missions SET depends_on_mission_id = @depends_on_mission_id, last_update_utc = @last_update_utc WHERE id = @id;";
                            cmd.Parameters.AddWithValue("@depends_on_mission_id", update.DependsOnMissionId);
                            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", DateTime.UtcNow);
                            cmd.Parameters.AddWithValue("@id", update.MissionId);
                            await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        }
                    }
                    await tx.CommitAsync(token).ConfigureAwait(false);
                }

                if (created.Count > 0) await TouchVoyageAsync(conn, created[0].VoyageId, created[0].LastUpdateUtc, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<bool> WriteBatchAsync(MissionWriteBatch batch, CancellationToken token = default)
        {
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            if (batch.IsEmpty) return true;
            foreach (Mission mission in batch.Created) mission.LastUpdateUtc = DateTime.UtcNow;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlTransaction tx = (NpgsqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    foreach (Mission mission in batch.Created)
                        await InsertMissionAsync(conn, tx, mission, token).ConfigureAwait(false);
                    foreach (MissionGuardedWrite write in batch.Updated)
                    {
                        if (await UpdateRowAsync(conn, tx, write.Mission, write.ExpectedStatuses, null, token).ConfigureAwait(false) > 0) continue;
                        await tx.RollbackAsync(token).ConfigureAwait(false);
                        return false;
                    }
                    foreach (MissionSnapshotSet set in batch.Snapshots)
                        await PlaybookMethods.ReplaceMissionSnapshotsAsync(conn, tx, set.MissionId, set.Snapshots, token).ConfigureAwait(false);
                    foreach (HandoffArtifact artifact in batch.HandoffArtifacts)
                        await HandoffArtifactMethods.InsertAsync(conn, tx, artifact, token).ConfigureAwait(false);
                    await tx.CommitAsync(token).ConfigureAwait(false);
                }

                Mission? touched = batch.Created.Concat(batch.Updated.Select(w => w.Mission)).FirstOrDefault(m => !String.IsNullOrEmpty(m.VoyageId));
                if (touched != null) await TouchVoyageAsync(conn, touched.VoyageId, touched.LastUpdateUtc, token).ConfigureAwait(false);
            }

            return true;
        }

        /// <summary>
        /// Read a mission by identifier.
        /// </summary>
        /// <param name="id">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Mission or null if not found.</returns>
        public async Task<Mission?> ReadAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Update a mission.
        /// </summary>
        /// <param name="mission">Mission to update.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Updated mission.</returns>
        public async Task<Mission> UpdateAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            bool written = await UpdateWhereAsync(mission, null, token).ConfigureAwait(false);
            // A cancelled mission stays cancelled: a stale full-row write (a completion still running when the mission was
            // cancelled) is refused, and the caller sees the stored status. Only a restart (to Pending) leaves Cancelled.
            if (!written)
            {
                Mission? current = await ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (current != null)
                {
                    mission.Status = current.Status;
                    mission.LastUpdateUtc = current.LastUpdateUtc;
                }
                return current ?? mission;
            }
            return mission;
        }

        /// <inheritdoc />
        public async Task<bool> TryUpdateIfStatusAsync(Mission mission, IReadOnlyCollection<MissionStatusEnum> expectedStatuses, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (expectedStatuses == null) throw new ArgumentNullException(nameof(expectedStatuses));
            if (expectedStatuses.Count == 0) throw new ArgumentException("At least one expected status is required.", nameof(expectedStatuses));
            return await UpdateWhereAsync(mission, expectedStatuses, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<bool> TryUpdateIfUnchangedAsync(Mission mission, DateTime expectedLastUpdateUtc, IReadOnlyCollection<MissionStatusEnum> expectedStatuses, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (expectedStatuses == null || expectedStatuses.Count == 0) throw new ArgumentException("Expected statuses are required.", nameof(expectedStatuses));
            return UpdateWhereAsync(mission, expectedStatuses, token, expectedLastUpdateUtc);
        }

        /// <inheritdoc />
        public async Task<bool> SetProcessLaunchAsync(string missionId, int? processId, DateTime? startedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            bool record = processId.HasValue && startedUtc.HasValue;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "UPDATE missions SET process_started_pid = @pid, process_started_utc = @started WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", missionId);
                    cmd.Parameters.Add(new NpgsqlParameter("@pid", NpgsqlTypes.NpgsqlDbType.Integer) { Value = record ? processId!.Value : DBNull.Value });
                    cmd.Parameters.Add(new NpgsqlParameter("@started", NpgsqlTypes.NpgsqlDbType.Varchar) { Value = record ? ProcessLaunchSchema.ToText(startedUtc)! : DBNull.Value });
                    return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimProcessExitAsync(string missionId, int processId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "UPDATE missions SET process_id = NULL, last_update_utc = @last_update_utc WHERE id = @id AND process_id = @process_id;";
                    cmd.Parameters.AddWithValue("@id", missionId);
                    cmd.Parameters.AddWithValue("@process_id", processId);
                    PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", DateTime.UtcNow);
                    int rows = await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                    return rows > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<bool> TryUpdateRuntimeContextAsync(string id, string captainId, int? processId, DateTime? heartbeatUtc, int recoveryAttempts, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET last_heartbeat_utc=COALESCE(@heartbeat,last_heartbeat_utc),stall_recovery_attempts=@attempts WHERE id=@id AND captain_id=@captain AND (process_id=@process OR (process_id IS NULL AND CAST(@process AS integer) IS NULL)) AND status IN ('Assigned','InProgress','Verifying');";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@captain", captainId);
                    cmd.Parameters.AddWithValue("@process", processId.HasValue ? (object)processId.Value : DBNull.Value);
                    PostgresqlCommandHelper.AddDate(cmd, "@heartbeat", heartbeatUtc);
                    cmd.Parameters.AddWithValue("@attempts", Math.Max(0, recoveryAttempts));
                    return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) == 1;
                }
            }
        }

        /// <inheritdoc />
        public async Task UpdateHeartbeatAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            DateTime lastUpdateUtc = DateTime.UtcNow;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                string? voyageId = null;
                using (NpgsqlCommand lookup = new NpgsqlCommand())
                {
                    lookup.Connection = conn;
                    lookup.CommandText = "SELECT voyage_id FROM missions WHERE id = @id;";
                    lookup.Parameters.AddWithValue("@id", id);
                    object? result = await lookup.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result != null && result != DBNull.Value)
                        voyageId = result.ToString();
                }

                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    // R17-1.6: a heartbeat is not a change. last_update_utc is the mission's optimistic version (claims and
                    // checked transitions compare it), so only the heartbeat column moves.
                    cmd.CommandText = "UPDATE missions SET last_heartbeat_utc = @last_update_utc, first_output_utc = CASE WHEN first_output_utc IS NULL OR (started_utc IS NOT NULL AND first_output_utc < started_utc) THEN @last_update_utc ELSE first_output_utc END WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", lastUpdateUtc);
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                await TouchVoyageAsync(conn, voyageId, lastUpdateUtc, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task AddCaptainExclusionAsync(string missionId, string captainId, string? reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                await Armada.Core.Database.MissionCaptainExclusionStore.AddAsync(conn, false, missionId, captainId, reason, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<List<MissionCaptainExclusion>> ReadCaptainExclusionsAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await Armada.Core.Database.MissionCaptainExclusionStore.ReadAsync(conn, missionId, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task WriteSizeProbeAsync(SizeProbeResult probe, CancellationToken token = default)
        {
            if (probe == null) throw new ArgumentNullException(nameof(probe));
            if (String.IsNullOrEmpty(probe.MissionId)) throw new ArgumentException("The probe names no mission.", nameof(probe));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                await Armada.Core.Database.MissionSizeProbeStore.UpsertAsync(conn, false, probe, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<SizeProbeResult?> ReadSizeProbeAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await Armada.Core.Database.MissionSizeProbeStore.ReadAsync(conn, missionId, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<bool> RecordPromptSizeAsync(string missionId, int chars, long tokens, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await Armada.Core.Database.PromptSizeColumns.RecordAsync(conn, missionId, chars, tokens, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Delete a mission by identifier.
        /// </summary>
        /// <param name="id">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            await Armada.Core.Services.MissionArchive.RecordAsync(_Driver.Events, _Driver.StageOutcomes,
                await ReadAsync(id, token).ConfigureAwait(false), "Delete", token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "UPDATE missions SET rescue_of_mission_id = NULL WHERE rescue_of_mission_id = @id AND EXISTS (SELECT 1 FROM (SELECT id FROM missions WHERE id = @id) AS rescue_target); DELETE FROM stage_outcomes WHERE mission_id IN (SELECT id FROM missions WHERE id = @id); DELETE FROM mission_captain_exclusions WHERE mission_id IN (SELECT id FROM missions WHERE id = @id); DELETE FROM mission_size_probes WHERE mission_id IN (SELECT id FROM missions WHERE id = @id); DELETE FROM missions WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Enumerate all missions.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of all missions.</returns>
        public async Task<List<Mission>> EnumerateAsync(CancellationToken token = default)
        {
            List<Mission> results = new List<Mission>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions ORDER BY created_utc DESC;";
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Enumerate missions with pagination and filtering.
        /// </summary>
        /// <param name="query">Enumeration query parameters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Paginated enumeration result.</returns>
        public async Task<EnumerationResult<Mission>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) query = new EnumerationQuery();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> conditions = new List<string>();
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();

                if (!String.IsNullOrWhiteSpace(query.Search))
                {
                    conditions.Add(EnumerationSearch.Condition(EnumerationSearch.Missions));
                    parameters.Add(new NpgsqlParameter(EnumerationSearch.Parameter, EnumerationSearch.Pattern(query.Search)));
                }
                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_after", query.CreatedAfter.Value));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_before", query.CreatedBefore.Value));
                }
                if (!string.IsNullOrEmpty(query.Status))
                {
                    conditions.Add("status = @status");
                    parameters.Add(new NpgsqlParameter("@status", query.Status));
                }
                string? excluded = ExcludedIds.Condition("id", query.ExcludeIds, (name, value) => parameters.Add(new NpgsqlParameter(name, value)));
                if (excluded != null) conditions.Add(excluded);
                if (query.ExcludeFailureKind.HasValue)
                {
                    conditions.Add("(failure_kind IS NULL OR failure_kind <> @exclude_failure_kind)");
                    parameters.Add(new NpgsqlParameter("@exclude_failure_kind", MissionFailureKindColumn.ToDbValue(query.ExcludeFailureKind.Value)));
                }
                if (!string.IsNullOrEmpty(query.VoyageId))
                {
                    conditions.Add("voyage_id = @voyage_id");
                    parameters.Add(new NpgsqlParameter("@voyage_id", query.VoyageId));
                }
                if (!string.IsNullOrEmpty(query.VesselId))
                {
                    conditions.Add("vessel_id = @vessel_id");
                    parameters.Add(new NpgsqlParameter("@vessel_id", query.VesselId));
                }
                if (!string.IsNullOrEmpty(query.CaptainId))
                {
                    conditions.Add("captain_id = @captain_id");
                    parameters.Add(new NpgsqlParameter("@captain_id", query.CaptainId));
                }
                if (!String.IsNullOrWhiteSpace(query.Employee))
                {
                    conditions.Add(MissionEmployeeFilter.Condition);
                    parameters.Add(new NpgsqlParameter(MissionEmployeeFilter.Parameter, query.Employee.Trim()));
                }
                if (!string.IsNullOrEmpty(query.ParentMissionId))
                {
                    conditions.Add("parent_mission_id = @parent_mission_id");
                    parameters.Add(new NpgsqlParameter("@parent_mission_id", query.ParentMissionId));
                }
                if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
                if (query.WaitingGate.HasValue)
                {
                    conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                    parameters.Add(new NpgsqlParameter("@waiting_gate", query.WaitingGate.Value.ToString()));
                }
                if (!string.IsNullOrEmpty(query.MissionId))
                {
                    conditions.Add("id = @mission_id");
                    parameters.Add(new NpgsqlParameter("@mission_id", query.MissionId));
                }

                string whereClause = conditions.Count > 0
                    ? " WHERE " + string.Join(" AND ", conditions)
                    : "";
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

                // Count
                long totalCount = 0;
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM missions" + whereClause + ";";
                    foreach (NpgsqlParameter p in parameters)
                        cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    totalCount = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                }
                if (totalCount <= query.Offset) return EnumerationResult<Mission>.Create(query, new List<Mission>(), totalCount);

                // Query
                List<Mission> results = new List<Mission>();
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions" + whereClause +
                        " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                        " LIMIT " + query.Limit + " OFFSET " + query.Offset + ";";
                    foreach (NpgsqlParameter p in parameters)
                        cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }

                return EnumerationResult<Mission>.Create(query, results, totalCount);
            }
        }

        /// <summary>
        /// Enumerate missions by voyage identifier.
        /// </summary>
        /// <param name="voyageId">Voyage identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of missions for the voyage.</returns>
        public async Task<List<Mission>> EnumerateByVoyageAsync(string voyageId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));
            return await EnumerateByColumnAsync("voyage_id", voyageId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Enumerate missions by vessel identifier.
        /// </summary>
        /// <param name="vesselId">Vessel identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of missions for the vessel.</returns>
        public async Task<List<MissionAdmissionSnapshot>> EnumerateAdmissionSnapshotsAsync(string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            List<MissionAdmissionSnapshot> results = new List<MissionAdmissionSnapshot>();
            using (NpgsqlConnection conn = new NpgsqlConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT m.id, m.voyage_id, m.depends_on_mission_id, m.status, v.status, m.parent_mission_id, m.architect_source_mission_id, m.architect_plan_index, m.owned_paths_json, m.reads_paths_json, m.started_utc FROM missions m LEFT JOIN voyages v ON v.id = m.voyage_id WHERE m.vessel_id = @vessel_id;";
                    cmd.Parameters.AddWithValue("@vessel_id", vesselId);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(new MissionAdmissionSnapshot
                            {
                                Id = reader.GetString(0),
                                VoyageId = reader.IsDBNull(1) ? null : reader.GetString(1),
                                DependsOnMissionId = reader.IsDBNull(2) ? null : reader.GetString(2),
                                Status = Enum.Parse<MissionStatusEnum>(reader.GetString(3)),
                                VoyageStatus = reader.IsDBNull(4) ? null : Enum.Parse<VoyageStatusEnum>(reader.GetString(4)),
                                ParentMissionId = reader.IsDBNull(5) ? null : reader.GetString(5),
                                ArchitectSourceMissionId = reader.IsDBNull(6) ? null : reader.GetString(6),
                                ArchitectPlanIndex = reader.IsDBNull(7) ? null : Convert.ToInt32(reader.GetValue(7)),
                                OwnedPathsJson = reader.IsDBNull(8) ? null : reader.GetString(8),
                                ReadsPathsJson = reader.IsDBNull(9) ? null : reader.GetString(9),
                                Started = !reader.IsDBNull(10)
                            });
                    }
                }
            }
            return results;
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateRunningOnVesselAsync(string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            List<Mission> results = new List<Mission>();
            using (NpgsqlConnection conn = new NpgsqlConnection(_Driver.ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT id, title, description, status, branch_name, voyage_id FROM missions WHERE vessel_id = @vessel_id AND status IN ('Assigned', 'InProgress', 'Verifying');";
                    cmd.Parameters.AddWithValue("@vessel_id", vesselId);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(new Mission
                            {
                                Id = reader.GetString(0),
                                Title = reader.GetString(1),
                                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                                Status = Enum.Parse<MissionStatusEnum>(reader.GetString(3)),
                                BranchName = reader.IsDBNull(4) ? null : reader.GetString(4),
                                VoyageId = reader.IsDBNull(5) ? null : reader.GetString(5),
                                VesselId = vesselId
                            });
                    }
                }
            }
            return results;
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByVesselAsync(string vesselId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return await EnumerateByColumnAsync("vessel_id", vesselId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Enumerate missions by captain identifier.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of missions for the captain.</returns>
        public async Task<List<Mission>> EnumerateByCaptainAsync(string captainId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            return await EnumerateByColumnAsync("captain_id", captainId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Enumerate missions by status.
        /// </summary>
        /// <param name="status">Mission status to filter by.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of missions with the specified status.</returns>
        public async Task<List<Mission>> EnumerateByStatusAsync(MissionStatusEnum status, CancellationToken token = default)
        {
            List<Mission> results = new List<Mission>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    // Dispatch order, as on the other providers: priority first, then oldest first.
                    cmd.CommandText = "SELECT * FROM missions WHERE status = @status ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@status", status.ToString());
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByStatusAsync(MissionStatusEnum status, DateTime updatedSince, CancellationToken token = default)
        {
            List<Mission> results = new List<Mission>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE status = @status AND last_update_utc >= @updated_since ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@status", status.ToString());
                    cmd.Parameters.Add(PostgresqlCommandHelper.DateParameter("@updated_since", updatedSince.ToUniversalTime()));
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Check if a mission exists by identifier.
        /// </summary>
        /// <param name="id">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the mission exists.</returns>
        public async Task<bool> ExistsAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM missions WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    long count = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                    return count > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<Mission?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionFromReader(reader);
                    }
                }
            }
            return null;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            await Armada.Core.Services.MissionArchive.RecordAsync(_Driver.Events, _Driver.StageOutcomes,
                await ReadAsync(tenantId, id, token).ConfigureAwait(false), "Delete", token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "UPDATE missions SET rescue_of_mission_id = NULL WHERE rescue_of_mission_id = @id AND EXISTS (SELECT 1 FROM (SELECT id FROM missions WHERE tenant_id = @tenantId AND id = @id) AS rescue_target); DELETE FROM stage_outcomes WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND id = @id); DELETE FROM mission_captain_exclusions WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND id = @id); DELETE FROM mission_size_probes WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND id = @id); DELETE FROM missions WHERE tenant_id = @tenantId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<Mission> results = new List<Mission>();
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }
            return results;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Mission>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (query == null) query = new EnumerationQuery();
            query.BindTo(tenantId);
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                List<string> conditions = new List<string> { "tenant_id = @tenantId" };
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter> { new NpgsqlParameter("@tenantId", tenantId) };
                if (!String.IsNullOrWhiteSpace(query.Search))
                {
                    conditions.Add(EnumerationSearch.Condition(EnumerationSearch.Missions));
                    parameters.Add(new NpgsqlParameter(EnumerationSearch.Parameter, EnumerationSearch.Pattern(query.Search)));
                }
                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_after", query.CreatedAfter.Value));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_before", query.CreatedBefore.Value));
                }
                if (!string.IsNullOrEmpty(query.Status))
                {
                    conditions.Add("status = @status");
                    parameters.Add(new NpgsqlParameter("@status", query.Status));
                }
                string? excluded = ExcludedIds.Condition("id", query.ExcludeIds, (name, value) => parameters.Add(new NpgsqlParameter(name, value)));
                if (excluded != null) conditions.Add(excluded);
                if (query.ExcludeFailureKind.HasValue)
                {
                    conditions.Add("(failure_kind IS NULL OR failure_kind <> @exclude_failure_kind)");
                    parameters.Add(new NpgsqlParameter("@exclude_failure_kind", MissionFailureKindColumn.ToDbValue(query.ExcludeFailureKind.Value)));
                }
                if (!string.IsNullOrEmpty(query.VoyageId))
                {
                    conditions.Add("voyage_id = @voyage_id");
                    parameters.Add(new NpgsqlParameter("@voyage_id", query.VoyageId));
                }
                if (!string.IsNullOrEmpty(query.VesselId))
                {
                    conditions.Add("vessel_id = @vessel_id");
                    parameters.Add(new NpgsqlParameter("@vessel_id", query.VesselId));
                }
                if (!string.IsNullOrEmpty(query.CaptainId))
                {
                    conditions.Add("captain_id = @captain_id");
                    parameters.Add(new NpgsqlParameter("@captain_id", query.CaptainId));
                }
                if (!String.IsNullOrWhiteSpace(query.Employee))
                {
                    conditions.Add(MissionEmployeeFilter.Condition);
                    parameters.Add(new NpgsqlParameter(MissionEmployeeFilter.Parameter, query.Employee.Trim()));
                }
                if (!string.IsNullOrEmpty(query.ParentMissionId))
                {
                    conditions.Add("parent_mission_id = @parent_mission_id");
                    parameters.Add(new NpgsqlParameter("@parent_mission_id", query.ParentMissionId));
                }
                if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
                if (query.WaitingGate.HasValue)
                {
                    conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                    parameters.Add(new NpgsqlParameter("@waiting_gate", query.WaitingGate.Value.ToString()));
                }
                if (!string.IsNullOrEmpty(query.MissionId))
                {
                    conditions.Add("id = @mission_id");
                    parameters.Add(new NpgsqlParameter("@mission_id", query.MissionId));
                }
                string whereClause = " WHERE " + string.Join(" AND ", conditions);
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
                long totalCount = 0;
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM missions" + whereClause + ";";
                    foreach (NpgsqlParameter p in parameters) cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    totalCount = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                }
                if (totalCount <= query.Offset) return EnumerationResult<Mission>.Create(query, new List<Mission>(), totalCount);
                List<Mission> results = new List<Mission>();
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions" + whereClause + " ORDER BY created_utc " + orderDirection + ", id " + orderDirection + " LIMIT " + query.Limit + " OFFSET " + query.Offset + ";";
                    foreach (NpgsqlParameter p in parameters) cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
                return EnumerationResult<Mission>.Create(query, results, totalCount);
            }
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByVoyageAsync(string tenantId, string voyageId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));
            return await EnumerateByTenantColumnAsync(tenantId, "voyage_id", voyageId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByVesselAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return await EnumerateByTenantColumnAsync(tenantId, "vessel_id", vesselId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByCaptainAsync(string tenantId, string captainId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            return await EnumerateByTenantColumnAsync(tenantId, "captain_id", captainId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByStatusAsync(string tenantId, MissionStatusEnum status, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<Mission> results = new List<Mission>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND status = @status ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@status", status.ToString());
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM missions WHERE tenant_id = @tenantId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    long count = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                    return count > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<Mission?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionFromReader(reader);
                    }
                }
            }
            return null;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string userId, string id, CancellationToken token = default)
        {
            await Armada.Core.Services.MissionArchive.RecordAsync(_Driver.Events, _Driver.StageOutcomes,
                await ReadAsync(tenantId, userId, id, token).ConfigureAwait(false), "Delete", token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "UPDATE missions SET rescue_of_mission_id = NULL WHERE rescue_of_mission_id = @id AND EXISTS (SELECT 1 FROM (SELECT id FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id) AS rescue_target); DELETE FROM stage_outcomes WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id); DELETE FROM mission_captain_exclusions WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id); DELETE FROM mission_size_probes WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id); DELETE FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.Parameters.AddWithValue("@id", id);
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateAsync(string tenantId, string userId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            List<Mission> results = new List<Mission>();
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND user_id = @userId ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }
            return results;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Mission>> EnumerateAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (query == null) query = new EnumerationQuery();
            query.BindTo(tenantId, userId);
            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                List<string> conditions = new List<string> { "tenant_id = @tenantId", "user_id = @userId" };
                List<NpgsqlParameter> parameters = new List<NpgsqlParameter> { new NpgsqlParameter("@tenantId", tenantId), new NpgsqlParameter("@userId", userId) };
                if (!String.IsNullOrWhiteSpace(query.Search))
                {
                    conditions.Add(EnumerationSearch.Condition(EnumerationSearch.Missions));
                    parameters.Add(new NpgsqlParameter(EnumerationSearch.Parameter, EnumerationSearch.Pattern(query.Search)));
                }
                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_after", query.CreatedAfter.Value));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(PostgresqlCommandHelper.DateParameter("@created_before", query.CreatedBefore.Value));
                }
                if (!string.IsNullOrEmpty(query.Status))
                {
                    conditions.Add("status = @status");
                    parameters.Add(new NpgsqlParameter("@status", query.Status));
                }
                string? excluded = ExcludedIds.Condition("id", query.ExcludeIds, (name, value) => parameters.Add(new NpgsqlParameter(name, value)));
                if (excluded != null) conditions.Add(excluded);
                if (query.ExcludeFailureKind.HasValue)
                {
                    conditions.Add("(failure_kind IS NULL OR failure_kind <> @exclude_failure_kind)");
                    parameters.Add(new NpgsqlParameter("@exclude_failure_kind", MissionFailureKindColumn.ToDbValue(query.ExcludeFailureKind.Value)));
                }
                if (!string.IsNullOrEmpty(query.VoyageId))
                {
                    conditions.Add("voyage_id = @voyage_id");
                    parameters.Add(new NpgsqlParameter("@voyage_id", query.VoyageId));
                }
                if (!string.IsNullOrEmpty(query.VesselId))
                {
                    conditions.Add("vessel_id = @vessel_id");
                    parameters.Add(new NpgsqlParameter("@vessel_id", query.VesselId));
                }
                if (!string.IsNullOrEmpty(query.CaptainId))
                {
                    conditions.Add("captain_id = @captain_id");
                    parameters.Add(new NpgsqlParameter("@captain_id", query.CaptainId));
                }
                if (!String.IsNullOrWhiteSpace(query.Employee))
                {
                    conditions.Add(MissionEmployeeFilter.Condition);
                    parameters.Add(new NpgsqlParameter(MissionEmployeeFilter.Parameter, query.Employee.Trim()));
                }
                if (!string.IsNullOrEmpty(query.ParentMissionId))
                {
                    conditions.Add("parent_mission_id = @parent_mission_id");
                    parameters.Add(new NpgsqlParameter("@parent_mission_id", query.ParentMissionId));
                }
                if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
                if (query.WaitingGate.HasValue)
                {
                    conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                    parameters.Add(new NpgsqlParameter("@waiting_gate", query.WaitingGate.Value.ToString()));
                }
                if (!string.IsNullOrEmpty(query.MissionId))
                {
                    conditions.Add("id = @mission_id");
                    parameters.Add(new NpgsqlParameter("@mission_id", query.MissionId));
                }
                string whereClause = " WHERE " + string.Join(" AND ", conditions);
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
                long totalCount = 0;
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT COUNT(*) FROM missions" + whereClause + ";";
                    foreach (NpgsqlParameter p in parameters) cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    totalCount = (long)(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false))!;
                }
                if (totalCount <= query.Offset) return EnumerationResult<Mission>.Create(query, new List<Mission>(), totalCount);
                List<Mission> results = new List<Mission>();
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions" + whereClause + " ORDER BY created_utc " + orderDirection + ", id " + orderDirection + " LIMIT " + query.Limit + " OFFSET " + query.Offset + ";";
                    foreach (NpgsqlParameter p in parameters) cmd.Parameters.Add(new NpgsqlParameter(p.ParameterName, p.Value));
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
                return EnumerationResult<Mission>.Create(query, results, totalCount);
            }
        }

        /// <inheritdoc />
        public async Task<int> CountExecutionSlotsAsync(CancellationToken token = default)
        {
            using NpgsqlConnection connection = new NpgsqlConnection(_Settings.GetConnectionString());
            await connection.OpenAsync(token).ConfigureAwait(false);
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM missions WHERE status IN ('Assigned','InProgress');";
            return Convert.ToInt32(await command.ExecuteScalarAsync(token).ConfigureAwait(false));
        }

        /// <inheritdoc />
        public Task<MissionSummary?> ReadSummaryAsync(string id, CancellationToken token = default)
            => _Summaries.ReadSummaryAsync(id, token);

        /// <inheritdoc />
        public Task<EnumerationResult<MissionSummary>> EnumerateSummariesAsync(EnumerationQuery query, CancellationToken token = default)
            => _Summaries.EnumerateSummariesAsync(query, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByVoyageAsync(string voyageId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByVoyageAsync(voyageId, token);

        /// <inheritdoc />
        public Task<Dictionary<string, string>> EnumerateRescuesByVoyageAsync(string voyageId, int limit, CancellationToken token = default)
            => _Summaries.EnumerateRescuesByVoyageAsync(voyageId, limit, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByVesselAsync(string vesselId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByVesselAsync(vesselId, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByCaptainAsync(string captainId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByCaptainAsync(captainId, token);

        /// <inheritdoc />
        public Task<List<MissionDurationSample>> EnumerateRecentDurationsByCaptainAsync(string captainId, int limit, CancellationToken token = default)
            => _Summaries.EnumerateRecentDurationsByCaptainAsync(captainId, limit, token);

        /// <inheritdoc />
        public Task<Dictionary<MissionStatusEnum, int>> CountByStatusAsync(CancellationToken token = default)
            => _Summaries.CountByStatusAsync(token);

        /// <inheritdoc />
        public Task<List<MissionHistoryPoint>> EnumerateHistoryPointsAsync(MissionHistoryQuery query, CancellationToken token = default)
            => _Summaries.EnumerateHistoryPointsAsync(query, token);

        /// <inheritdoc />
        public Task<List<MissionHistoryBucketCount>> CountHistoryBucketsAsync(MissionHistoryQuery query, CancellationToken token = default)
            => _Summaries.CountHistoryBucketsAsync(query, token);

        /// <inheritdoc />
        public Task<MissionSummary?> ReadSummaryAsync(string tenantId, string id, CancellationToken token = default)
            => _Summaries.ReadSummaryAsync(tenantId, id, token);

        /// <inheritdoc />
        public Task<EnumerationResult<MissionSummary>> EnumerateSummariesAsync(string tenantId, EnumerationQuery query, CancellationToken token = default)
            => _Summaries.EnumerateSummariesAsync(tenantId, query, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByVoyageAsync(string tenantId, string voyageId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByVoyageAsync(tenantId, voyageId, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByVesselAsync(string tenantId, string vesselId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByVesselAsync(tenantId, vesselId, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByCaptainAsync(string tenantId, string captainId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByCaptainAsync(tenantId, captainId, token);

        /// <inheritdoc />
        public Task<Dictionary<MissionStatusEnum, int>> CountByStatusAsync(string tenantId, CancellationToken token = default)
            => _Summaries.CountByStatusAsync(tenantId, token);

        /// <inheritdoc />
        public Task<List<MissionHistoryPoint>> EnumerateHistoryPointsAsync(string tenantId, MissionHistoryQuery query, CancellationToken token = default)
            => _Summaries.EnumerateHistoryPointsAsync(tenantId, query, token);

        /// <inheritdoc />
        public Task<List<MissionHistoryBucketCount>> CountHistoryBucketsAsync(string tenantId, MissionHistoryQuery query, CancellationToken token = default)
            => _Summaries.CountHistoryBucketsAsync(tenantId, query, token);

        /// <inheritdoc />
        public Task<MissionSummary?> ReadSummaryAsync(string tenantId, string userId, string id, CancellationToken token = default)
            => _Summaries.ReadSummaryAsync(tenantId, userId, id, token);

        /// <inheritdoc />
        public Task<EnumerationResult<MissionSummary>> EnumerateSummariesAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default)
            => _Summaries.EnumerateSummariesAsync(tenantId, userId, query, token);

        /// <inheritdoc />
        public Task<Dictionary<MissionStatusEnum, int>> CountByStatusAsync(string tenantId, string userId, CancellationToken token = default)
            => _Summaries.CountByStatusAsync(tenantId, userId, token);

        /// <inheritdoc />
        public Task<List<MissionHistoryPoint>> EnumerateHistoryPointsAsync(string tenantId, string userId, MissionHistoryQuery query, CancellationToken token = default)
            => _Summaries.EnumerateHistoryPointsAsync(tenantId, userId, query, token);

        /// <inheritdoc />
        public Task<List<MissionHistoryBucketCount>> CountHistoryBucketsAsync(string tenantId, string userId, MissionHistoryQuery query, CancellationToken token = default)
            => _Summaries.CountHistoryBucketsAsync(tenantId, userId, query, token);

        #endregion

        #region Private-Methods

        private async Task InsertMissionAsync(NpgsqlConnection conn, NpgsqlTransaction? tx, Mission mission, CancellationToken token)
        {
            using (NpgsqlCommand cmd = new NpgsqlCommand())
            {
                cmd.Transaction = tx;
                cmd.Connection = conn;
                cmd.CommandText = @"INSERT INTO missions (id, tenant_id, user_id, voyage_id, vessel_id, captain_id, requested_captain_id, captain_target_kind, captain_target_captain_id, captain_target_login_id, captain_target_runtime, captain_target_model, captain_target_strategy, captain_target_strict, captain_target_source, tiered_up_from_login_id, assigned_harbor_id, title, description,
                    status, mode, workspace_kind, priority, stall_recovery_attempts, parent_mission_id, rescue_of_mission_id, tier_up_count, tiered_up_from_captain_id, tiered_up_from_model, fan_out_completed_utc, architect_source_mission_id, architect_plan_index, launch_intent_utc, launch_job_id, notes_json, base_branch_name, ready_utc, assigned_utc, owned_paths_json, reads_paths_json, depth, branch_strategy, branch_name, dock_id, process_id,
                    pr_url, commit_hash, diff_snapshot, agent_output, employee_name, depends_on_mission_id, failure_reason, failure_kind, last_blackbox_entry_id, start_commit, wait_for_voyage_workers, requires_review, review_deny_action, review_comment, reviewed_by_user_id, review_requested_utc, reviewed_utc, review_deadline_utc, total_runtime_ms, redispatch_attempts, output_repair_attempts, noop_redispatch_attempts, model_timeout_recoveries, process_exit_recoveries, admiral_restart_recoveries, host_lost_recoveries, stage_first_response_timeout_ms, stage_budget_minutes, stage_overrun_action, stage_elapsed_ms, stage_segment_started_utc, first_response_timeouts, stage_reroutes, employee_id, revision_id, duty, lineage_id, hop, lineage_depth, requested_by_employee_id, allowed_captain_set_id, landing_held, is_rescue, is_evaluation, worker_envelope_json, rework_round, rework_tiered_up, tier, created_utc, started_utc, completed_utc, last_update_utc, last_heartbeat_utc)
                    VALUES (@id, @tenant_id, @user_id, @voyage_id, @vessel_id, @captain_id, @requested_captain_id, @captain_target_kind, @captain_target_captain_id, @captain_target_login_id, @captain_target_runtime, @captain_target_model, @captain_target_strategy, @captain_target_strict, @captain_target_source, @tiered_up_from_login_id, @assigned_harbor_id, @title, @description,
                    @status, @mode, @workspace_kind, @priority, @stall_recovery_attempts, @parent_mission_id, @rescue_of_mission_id, @tier_up_count, @tiered_up_from_captain_id, @tiered_up_from_model, @fan_out_completed_utc, @architect_source_mission_id, @architect_plan_index, @launch_intent_utc, @launch_job_id, @notes_json, @base_branch_name, @ready_utc, @assigned_utc, @owned_paths_json, @reads_paths_json, @depth, @branch_strategy, @branch_name, @dock_id, @process_id,
                    @pr_url, @commit_hash, @diff_snapshot, @agent_output, @employee_name, @depends_on_mission_id, @failure_reason, @failure_kind, @last_blackbox_entry_id, @start_commit, @wait_for_voyage_workers, @requires_review, @review_deny_action, @review_comment, @reviewed_by_user_id, @review_requested_utc, @reviewed_utc, @review_deadline_utc, @total_runtime_ms, @redispatch_attempts, @output_repair_attempts, @noop_redispatch_attempts, @model_timeout_recoveries, @process_exit_recoveries, @admiral_restart_recoveries, @host_lost_recoveries, @stage_first_response_timeout_ms, @stage_budget_minutes, @stage_overrun_action, @stage_elapsed_ms, @stage_segment_started_utc, @first_response_timeouts, @stage_reroutes, @employee_id, @revision_id, @duty, @lineage_id, @hop, @lineage_depth, @requested_by_employee_id, @allowed_captain_set_id, @landing_held, @is_rescue, @is_evaluation, @worker_envelope_json, @rework_round, @rework_tiered_up, @tier, @created_utc, @started_utc, @completed_utc, @last_update_utc, @last_heartbeat_utc);";
                // Only here: a second statement on an update would add its row to the count that says whether the guard held.
                Armada.Core.Database.AttributionColumns.StampMission(cmd);
                AddMissionParameters(cmd, mission);
                PostgresqlCommandHelper.AddDate(cmd, "@last_heartbeat_utc", mission.LastHeartbeatUtc);
                await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Write every mission column. When <paramref name="expectedStatuses"/> is supplied the write applies only
        /// while the stored status is one of them (a compare-and-set on status).
        /// </summary>
        private async Task<bool> UpdateWhereAsync(Mission mission, IReadOnlyCollection<MissionStatusEnum>? expectedStatuses, CancellationToken token, DateTime? expectedLastUpdateUtc = null)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            int rows = 0;

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                rows = await UpdateRowAsync(conn, null, mission, expectedStatuses, expectedLastUpdateUtc, token).ConfigureAwait(false);

                if (rows > 0)
                    await TouchVoyageAsync(conn, mission.VoyageId, mission.LastUpdateUtc, token).ConfigureAwait(false);
            }

            return rows > 0;
        }

        private async Task<int> UpdateRowAsync(NpgsqlConnection conn, NpgsqlTransaction? tx, Mission mission, IReadOnlyCollection<MissionStatusEnum>? expectedStatuses, DateTime? expectedLastUpdateUtc, CancellationToken token)
        {
            // PostgreSQL timestamps store microseconds; keep the returned optimistic version byte-for-byte round-trippable.
            mission.LastUpdateUtc = new DateTime(DateTime.UtcNow.Ticks / 10 * 10, DateTimeKind.Utc);
            using (NpgsqlCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"UPDATE missions SET
                    tenant_id = @tenant_id,
                        user_id = @user_id,
                    voyage_id = @voyage_id, vessel_id = @vessel_id, captain_id = @captain_id,
                    requested_captain_id = @requested_captain_id, captain_target_kind = @captain_target_kind, captain_target_captain_id = @captain_target_captain_id, captain_target_login_id = @captain_target_login_id, captain_target_runtime = @captain_target_runtime, captain_target_model = @captain_target_model, captain_target_strategy = @captain_target_strategy, captain_target_strict = @captain_target_strict, captain_target_source = @captain_target_source, tiered_up_from_login_id = @tiered_up_from_login_id,
                    assigned_harbor_id = @assigned_harbor_id,
                    title = @title, description = @description, status = @status,
                    mode = @mode,
                    workspace_kind = @workspace_kind,
                    priority = @priority, parent_mission_id = @parent_mission_id, rescue_of_mission_id = @rescue_of_mission_id, tier_up_count = @tier_up_count, tiered_up_from_captain_id = @tiered_up_from_captain_id, tiered_up_from_model = @tiered_up_from_model, fan_out_completed_utc = @fan_out_completed_utc, architect_source_mission_id = @architect_source_mission_id, architect_plan_index = @architect_plan_index, launch_intent_utc = @launch_intent_utc, launch_job_id = @launch_job_id, notes_json = @notes_json, base_branch_name = @base_branch_name, ready_utc = @ready_utc, assigned_utc = COALESCE(@assigned_utc, assigned_utc), owned_paths_json = @owned_paths_json, reads_paths_json = @reads_paths_json, depth = @depth, branch_strategy = @branch_strategy,
                    branch_name = @branch_name, dock_id = @dock_id, process_id = @process_id,
                    pr_url = @pr_url, commit_hash = @commit_hash, diff_snapshot = @diff_snapshot,
                    agent_output = @agent_output,
                    employee_name = @employee_name, depends_on_mission_id = @depends_on_mission_id,
                    failure_reason = @failure_reason, failure_kind = @failure_kind, last_blackbox_entry_id = COALESCE(@last_blackbox_entry_id, last_blackbox_entry_id), start_commit = @start_commit, wait_for_voyage_workers = @wait_for_voyage_workers, requires_review = @requires_review,
                    review_deny_action = @review_deny_action, review_comment = @review_comment,
                    reviewed_by_user_id = @reviewed_by_user_id, review_requested_utc = @review_requested_utc,
                    reviewed_utc = @reviewed_utc, review_deadline_utc = @review_deadline_utc,
                    total_runtime_ms = @total_runtime_ms,
                    stall_recovery_attempts = @stall_recovery_attempts, redispatch_attempts = @redispatch_attempts, output_repair_attempts = @output_repair_attempts, noop_redispatch_attempts = @noop_redispatch_attempts, model_timeout_recoveries = @model_timeout_recoveries, process_exit_recoveries = @process_exit_recoveries, admiral_restart_recoveries = @admiral_restart_recoveries, host_lost_recoveries = @host_lost_recoveries, stage_first_response_timeout_ms = @stage_first_response_timeout_ms, stage_budget_minutes = @stage_budget_minutes, stage_overrun_action = @stage_overrun_action, stage_elapsed_ms = @stage_elapsed_ms, stage_segment_started_utc = @stage_segment_started_utc, first_response_timeouts = @first_response_timeouts, stage_reroutes = @stage_reroutes, employee_id = @employee_id, revision_id = @revision_id, duty = @duty, is_rescue = @is_rescue, is_evaluation = @is_evaluation, worker_envelope_json = @worker_envelope_json, rework_round = @rework_round, rework_tiered_up = @rework_tiered_up, tier = @tier,
                    started_utc = @started_utc, completed_utc = @completed_utc,
                    last_update_utc = @last_update_utc
                    WHERE id = @id" + ExpectedStatusClause(cmd, expectedStatuses) + (expectedLastUpdateUtc.HasValue ? " AND last_update_utc = @expected_last_update_utc" : "") + ";";
                if (expectedLastUpdateUtc.HasValue) PostgresqlCommandHelper.AddDate(cmd, "@expected_last_update_utc", expectedLastUpdateUtc.Value);
                AddMissionParameters(cmd, mission);
                return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        private static string ExpectedStatusClause(NpgsqlCommand cmd, IReadOnlyCollection<MissionStatusEnum>? expectedStatuses)
        {
            // A plain full-row update never moves a mission out of Cancelled, except to Pending (a restart).
            if (expectedStatuses == null) return " AND (status <> 'Cancelled' OR @status IN ('Cancelled', 'Pending')) AND (status <> 'Complete' OR @status IN ('Complete', 'Pending'))";
            List<string> placeholders = new List<string>();
            int index = 0;
            foreach (MissionStatusEnum expected in expectedStatuses)
            {
                string name = "@expected_status_" + index++;
                placeholders.Add(name);
                cmd.Parameters.AddWithValue(name, expected.ToString());
            }

            return " AND status IN (" + String.Join(", ", placeholders) + ")";
        }

        private static void AddMissionParameters(NpgsqlCommand cmd, Mission mission)
        {
            cmd.Parameters.AddWithValue("@id", mission.Id);
            cmd.Parameters.AddWithValue("@tenant_id", (object?)mission.TenantId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@user_id", (object?)mission.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@voyage_id", (object?)mission.VoyageId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@vessel_id", (object?)mission.VesselId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@captain_id", (object?)mission.CaptainId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@requested_captain_id", (object?)mission.RequestedCaptainId ?? DBNull.Value);
            Armada.Core.Database.CaptainTargetColumns.AddMissionParameters(cmd, mission);
            LineageColumns.Add(cmd, mission.LineageId, mission.Hop, mission.LineageDepth);
            DispatchTermsColumns.Add(cmd, mission.RequestedByEmployeeId, mission.AllowedCaptainSetId, mission.LandingHeld);
            cmd.Parameters.AddWithValue("@assigned_harbor_id", (object?)mission.AssignedHarborId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@title", mission.Title);
            cmd.Parameters.AddWithValue("@description", (object?)mission.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@status", mission.Status.ToString());
            cmd.Parameters.AddWithValue("@mode", mission.Mode.ToString());
            cmd.Parameters.AddWithValue("@workspace_kind", mission.WorkspaceKind.ToString());
            cmd.Parameters.AddWithValue("@priority", mission.Priority);
            cmd.Parameters.AddWithValue("@parent_mission_id", (object?)mission.ParentMissionId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@rescue_of_mission_id", (object?)mission.RescueOfMissionId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@tier_up_count", mission.TierUpCount);
            cmd.Parameters.AddWithValue("@tiered_up_from_captain_id", (object?)mission.TieredUpFromCaptainId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@tiered_up_from_model", (object?)mission.TieredUpFromModel ?? DBNull.Value);
            PostgresqlCommandHelper.AddDate(cmd, "@fan_out_completed_utc", mission.FanOutCompletedUtc);
            cmd.Parameters.AddWithValue("@architect_source_mission_id", (object?)mission.ArchitectSourceMissionId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@architect_plan_index", mission.ArchitectPlanIndex.HasValue ? (object)mission.ArchitectPlanIndex.Value : DBNull.Value);
            PostgresqlCommandHelper.AddDate(cmd, "@launch_intent_utc", mission.LaunchIntentUtc);
            cmd.Parameters.AddWithValue("@launch_job_id", (object?)mission.LaunchJobId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@notes_json", (object?)Armada.Core.Services.MissionNotes.ToJson(mission.Notes) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@base_branch_name", (object?)mission.BaseBranchName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@owned_paths_json", (object?)mission.OwnedPathsJson ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@reads_paths_json", (object?)mission.ReadsPathsJson ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@depth", Math.Clamp(mission.Depth, 0, 16));
            cmd.Parameters.AddWithValue("@branch_strategy", mission.BranchStrategy.ToString());
            PostgresqlCommandHelper.AddDate(cmd, "@ready_utc", mission.ReadyUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@assigned_utc", mission.AssignedUtc);
            cmd.Parameters.AddWithValue("@branch_name", (object?)mission.BranchName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@dock_id", (object?)mission.DockId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@process_id", mission.ProcessId.HasValue ? (object)mission.ProcessId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@pr_url", (object?)mission.PrUrl ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@commit_hash", (object?)mission.CommitHash ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@diff_snapshot", (object?)DeliveredSecrets.Redact(mission.DiffSnapshot, RedactionStreamEnum.Handoff) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@agent_output", (object?)DeliveredSecrets.Redact(mission.AgentOutput, RedactionStreamEnum.Handoff) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@employee_name", (object?)mission.EmployeeName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@depends_on_mission_id", (object?)mission.DependsOnMissionId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@failure_reason", (object?)DeliveredSecrets.Redact(mission.FailureReason, RedactionStreamEnum.Handoff) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@failure_kind", MissionFailureKindColumn.ToDbValue(mission.FailureKind));
            cmd.Parameters.AddWithValue("@last_blackbox_entry_id", (object?)mission.LastBlackBoxEntryId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@start_commit", (object?)mission.StartCommit ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@wait_for_voyage_workers", mission.WaitForVoyageWorkers);
            cmd.Parameters.AddWithValue("@requires_review", mission.RequiresReview);
            cmd.Parameters.AddWithValue("@review_deny_action", mission.ReviewDenyAction.ToString());
            cmd.Parameters.AddWithValue("@review_comment", (object?)mission.ReviewComment ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@reviewed_by_user_id", (object?)mission.ReviewedByUserId ?? DBNull.Value);
            PostgresqlCommandHelper.AddDate(cmd, "@review_requested_utc", mission.ReviewRequestedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@reviewed_utc", mission.ReviewedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@review_deadline_utc", mission.ReviewDeadlineUtc);
            cmd.Parameters.AddWithValue("@total_runtime_ms", mission.TotalRuntimeMs.HasValue ? (object)mission.TotalRuntimeMs.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@stall_recovery_attempts", mission.StallRecoveryAttempts);
                    cmd.Parameters.AddWithValue("@redispatch_attempts", mission.RedispatchAttempts);
            cmd.Parameters.AddWithValue("@output_repair_attempts", mission.OutputRepairAttempts);
            cmd.Parameters.AddWithValue("@noop_redispatch_attempts", mission.NoOpRedispatchAttempts);
            cmd.Parameters.AddWithValue("@model_timeout_recoveries", mission.ModelTimeoutRecoveries);
            cmd.Parameters.AddWithValue("@process_exit_recoveries", mission.ProcessExitRecoveries);
            cmd.Parameters.AddWithValue("@admiral_restart_recoveries", mission.AdmiralRestartRecoveries);
            cmd.Parameters.AddWithValue("@host_lost_recoveries", mission.HostLostRecoveries);
            Armada.Core.Database.StageTimeColumns.AddMissionParameters(cmd, mission, false);
            cmd.Parameters.AddWithValue("@is_rescue", mission.IsRescue);
            cmd.Parameters.AddWithValue("@is_evaluation", mission.IsEvaluation);
            cmd.Parameters.AddWithValue("@worker_envelope_json", (object?)Armada.Core.Services.WorkerEnvelopeRules.ToJson(mission.WorkerEnvelope) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@rework_round", mission.ReworkRound);
            cmd.Parameters.AddWithValue("@rework_tiered_up", mission.ReworkTieredUp);
            cmd.Parameters.AddWithValue("@tier", (object?)mission.Tier?.ToString() ?? DBNull.Value);
            PostgresqlCommandHelper.AddDate(cmd, "@created_utc", mission.CreatedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@started_utc", mission.StartedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@completed_utc", mission.CompletedUtc);
            PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", mission.LastUpdateUtc);
        }

        private static async Task TouchVoyageAsync(NpgsqlConnection conn, string? voyageId, DateTime lastUpdateUtc, CancellationToken token)
        {
            if (String.IsNullOrEmpty(voyageId)) return;

            using (NpgsqlCommand cmd = new NpgsqlCommand())
            {
                cmd.Connection = conn;
                cmd.CommandText = "UPDATE voyages SET last_update_utc = @last_update_utc WHERE id = @voyage_id;";
                cmd.Parameters.AddWithValue("@voyage_id", voyageId);
                PostgresqlCommandHelper.AddDate(cmd, "@last_update_utc", lastUpdateUtc);
                await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        private async Task<List<Mission>> EnumerateByColumnAsync(string column, string value, CancellationToken token)
        {
            List<Mission> results = new List<Mission>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE " + column + " = @value ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@value", value);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        private async Task<List<Mission>> EnumerateByTenantColumnAsync(string tenantId, string column, string value, CancellationToken token)
        {
            List<Mission> results = new List<Mission>();

            using (NpgsqlConnection conn = new NpgsqlConnection(_Settings.GetConnectionString()))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand cmd = new NpgsqlCommand())
                {
                    cmd.Connection = conn;
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND " + column + " = @value ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@value", value);
                    using (NpgsqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        private static Mission MissionFromReader(NpgsqlDataReader reader)
        {
            Mission mission = new Mission();
            mission.Id = reader["id"].ToString()!;
            try { mission.UsageAdmissionExecutionKey = NullableString(reader["usage_execution_key"]); } catch (IndexOutOfRangeException) { }
            Armada.Core.Database.ProcessLaunchSchema.Read(reader, mission);
            mission.TenantId = NullableString(reader["tenant_id"]);
            mission.UserId = NullableString(reader["user_id"]);
            mission.VoyageId = NullableString(reader["voyage_id"]);
            mission.VesselId = NullableString(reader["vessel_id"]);
            mission.CaptainId = NullableString(reader["captain_id"]);
            try { mission.RequestedCaptainId = NullableString(reader["requested_captain_id"]); } catch { }
            Armada.Core.Database.CaptainTargetColumns.ReadMission(reader, mission);
            Armada.Core.Database.LineageColumns.ReadMission(reader, mission);
            Armada.Core.Database.DispatchTermsColumns.ReadMission(reader, mission);
            Armada.Core.Database.StageTimeColumns.ReadMission(reader, mission);
            Armada.Core.Database.PromptSizeColumns.ReadMission(reader, mission);
            try { mission.AssignedHarborId = NullableString(reader["assigned_harbor_id"]); } catch { }
            mission.Title = reader["title"].ToString()!;
            mission.Description = NullableString(reader["description"]);
            mission.Status = Enum.Parse<MissionStatusEnum>(reader["status"].ToString()!);
            try
            {
                string? missionMode = NullableString(reader["mode"]);
                if (!String.IsNullOrEmpty(missionMode) && Enum.TryParse<MissionModeEnum>(missionMode, out MissionModeEnum parsedMissionMode))
                    mission.Mode = parsedMissionMode;
            }
            catch { }
            try
            {
                string? workspaceKind = NullableString(reader["workspace_kind"]);
                if (!String.IsNullOrEmpty(workspaceKind) && Enum.TryParse<WorkspaceKindEnum>(workspaceKind, out WorkspaceKindEnum parsedWorkspaceKind))
                    mission.WorkspaceKind = parsedWorkspaceKind;
            }
            catch { }
            mission.Priority = Convert.ToInt32(reader["priority"]);
            mission.ParentMissionId = NullableString(reader["parent_mission_id"]);
            mission.BranchName = NullableString(reader["branch_name"]);
            mission.DockId = NullableString(reader["dock_id"]);
            mission.ProcessId = NullableInt(reader["process_id"]);
            mission.PrUrl = NullableString(reader["pr_url"]);
            mission.CommitHash = NullableString(reader["commit_hash"]);
            mission.DiffSnapshot = NullableString(reader["diff_snapshot"]);
            try { mission.AgentOutput = NullableString(reader["agent_output"]); } catch { }
            mission.CreatedUtc = DateTime.SpecifyKind((DateTime)reader["created_utc"], DateTimeKind.Utc);
            mission.StartedUtc = NullableDateTime(reader["started_utc"]);
            mission.RescueOfMissionId = reader["rescue_of_mission_id"] == DBNull.Value ? null : reader["rescue_of_mission_id"].ToString();
            mission.TierUpCount = reader["tier_up_count"] == DBNull.Value ? 0 : Convert.ToInt32(reader["tier_up_count"]);
            mission.TieredUpFromCaptainId = reader["tiered_up_from_captain_id"] == DBNull.Value ? null : reader["tiered_up_from_captain_id"].ToString();
            mission.TieredUpFromModel = reader["tiered_up_from_model"] == DBNull.Value ? null : reader["tiered_up_from_model"].ToString();
            mission.FanOutCompletedUtc = NullableDateTime(reader["fan_out_completed_utc"]);
            mission.ArchitectSourceMissionId = reader["architect_source_mission_id"] == DBNull.Value ? null : reader["architect_source_mission_id"].ToString();
            mission.ArchitectPlanIndex = reader["architect_plan_index"] == DBNull.Value ? null : Convert.ToInt32(reader["architect_plan_index"]);
            mission.LaunchIntentUtc = NullableDateTime(reader["launch_intent_utc"]);
            mission.LaunchJobId = reader["launch_job_id"] == DBNull.Value ? null : reader["launch_job_id"].ToString();
            mission.Notes = Armada.Core.Services.MissionNotes.FromJson(reader["notes_json"] == DBNull.Value ? null : reader["notes_json"].ToString());
            mission.BaseBranchName = reader["base_branch_name"] == DBNull.Value ? null : reader["base_branch_name"].ToString();
            mission.OwnedPathsJson = reader["owned_paths_json"] == DBNull.Value ? null : reader["owned_paths_json"].ToString();
            mission.ReadsPathsJson = reader["reads_paths_json"] == DBNull.Value ? null : reader["reads_paths_json"].ToString();
            mission.Depth = Math.Clamp(Convert.ToInt32(reader["depth"]), 0, 16);
            mission.BranchStrategy = Enum.TryParse(reader["branch_strategy"].ToString(), out MissionBranchStrategyEnum strategy) ? strategy : MissionBranchStrategyEnum.New;
            mission.ReadyUtc = NullableDateTime(reader["ready_utc"]);
            mission.AssignedUtc = NullableDateTime(reader["assigned_utc"]);
            mission.CompletedUtc = NullableDateTime(reader["completed_utc"]);
            try { mission.TotalRuntimeMs = NullableLong(reader["total_runtime_ms"]); } catch { }
            mission.LastUpdateUtc = DateTime.SpecifyKind((DateTime)reader["last_update_utc"], DateTimeKind.Utc);
            mission.StallRecoveryAttempts = Convert.ToInt32(reader["stall_recovery_attempts"]);
            try { mission.LastHeartbeatUtc = reader["last_heartbeat_utc"] == DBNull.Value ? null : DateTime.SpecifyKind((DateTime)reader["last_heartbeat_utc"], DateTimeKind.Utc); } catch (IndexOutOfRangeException) { }
            try { mission.EmployeeName = NullableString(reader["employee_name"]); } catch { }
            try { mission.DependsOnMissionId = NullableString(reader["depends_on_mission_id"]); } catch { }
            try { mission.FailureReason = NullableString(reader["failure_reason"]); } catch { }
            try { mission.FailureKind = MissionFailureKindColumn.FromDbValue(reader["failure_kind"]); } catch { }
            try { mission.LastBlackBoxEntryId = NullableString(reader["last_blackbox_entry_id"]); } catch { }
            try { mission.StartCommit = NullableString(reader["start_commit"]); } catch { }
            try { mission.WaitForVoyageWorkers = reader["wait_for_voyage_workers"] != DBNull.Value && Convert.ToBoolean(reader["wait_for_voyage_workers"]); } catch { }
            mission.RequiresReview = VesselMethods.ReadSafetyFlag(reader, "requires_review", "mission", mission.Id);
            try
            {
                string? reviewDenyAction = NullableString(reader["review_deny_action"]);
                if (!String.IsNullOrEmpty(reviewDenyAction) && Enum.TryParse(reviewDenyAction, true, out ReviewDenyActionEnum parsed))
                {
                    mission.ReviewDenyAction = parsed;
                }
            }
            catch { }
            try { mission.ReviewComment = NullableString(reader["review_comment"]); } catch { }
            try { mission.ReviewedByUserId = NullableString(reader["reviewed_by_user_id"]); } catch { }
            try { mission.ReviewRequestedUtc = NullableDateTime(reader["review_requested_utc"]); } catch { }
            try { mission.ReviewedUtc = NullableDateTime(reader["reviewed_utc"]); } catch { }
            try { mission.ReviewDeadlineUtc = NullableDateTime(reader["review_deadline_utc"]); } catch { }
            try { mission.RedispatchAttempts = Convert.ToInt32(reader["redispatch_attempts"]); } catch { }
            try { mission.OutputRepairAttempts = Convert.ToInt32(reader["output_repair_attempts"]); } catch { }
            try { mission.NoOpRedispatchAttempts = Convert.ToInt32(reader["noop_redispatch_attempts"]); } catch { }
            try { object v = reader["model_timeout_recoveries"]; if (v != DBNull.Value) mission.ModelTimeoutRecoveries = Convert.ToInt32(v); } catch { }
            try { object v = reader["process_exit_recoveries"]; if (v != DBNull.Value) mission.ProcessExitRecoveries = Convert.ToInt32(v); } catch { }
            try { object v = reader["admiral_restart_recoveries"]; if (v != DBNull.Value) mission.AdmiralRestartRecoveries = Convert.ToInt32(v); } catch { }
            try { object v = reader["host_lost_recoveries"]; if (v != DBNull.Value) mission.HostLostRecoveries = Convert.ToInt32(v); } catch { }
            try { mission.IsRescue = reader["is_rescue"] != DBNull.Value && Convert.ToBoolean(reader["is_rescue"]); } catch { }
            try { mission.IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToBoolean(reader["is_evaluation"]); } catch { }
            try { mission.WorkerEnvelope = Armada.Core.Services.WorkerEnvelopeRules.FromJson(NullableString(reader["worker_envelope_json"])); } catch { }
            try { mission.ReworkRound = reader["rework_round"] != DBNull.Value ? Convert.ToInt32(reader["rework_round"]) : 0; } catch { }
            try { mission.ReworkTieredUp = reader["rework_tiered_up"] != DBNull.Value && Convert.ToBoolean(reader["rework_tiered_up"]); } catch { }
            try
            {
                string? tierStr = NullableString(reader["tier"]);
                if (!String.IsNullOrEmpty(tierStr) && Enum.TryParse<CaptainTierEnum>(tierStr, out CaptainTierEnum tier))
                    mission.Tier = tier;
            }
            catch { }
            return mission;
        }

        internal static string? NullableString(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            return string.IsNullOrEmpty(str) ? null : str;
        }

        internal static int? NullableInt(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt32(value);
        }

        internal static long? NullableLong(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt64(value);
        }

        internal static DateTime? NullableDateTime(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return DateTime.SpecifyKind((DateTime)value, DateTimeKind.Utc);
        }

        #endregion
    }
}
