namespace Armada.Core.Database.Mysql.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using MySqlConnector;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// MySQL implementation of mission database operations.
    /// </summary>
    public class MissionMethods : IMissionMethods
    {
        #region Private-Members

        private string _ConnectionString;
        private readonly MissionSummaryMethods _Summaries;
        private static readonly string _Iso8601Format = "yyyy-MM-dd HH:mm:ss.ffffff";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with a MySQL connection string.
        /// </summary>
        /// <param name="connectionString">MySQL connection string.</param>
        public MissionMethods(string connectionString)
        {
            _ConnectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
            _Summaries = new MissionSummaryMethods(_ConnectionString);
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlTransaction tx = (MySqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
                {
                    foreach (Mission mission in created)
                        await InsertMissionAsync(conn, tx, mission, token).ConfigureAwait(false);
                    foreach (MissionDependencyUpdate update in repointed)
                    {
                        using (MySqlCommand cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tx;
                            cmd.CommandText = "UPDATE missions SET depends_on_mission_id = @depends_on_mission_id, last_update_utc = @last_update_utc WHERE id = @id;";
                            cmd.Parameters.AddWithValue("@depends_on_mission_id", update.DependsOnMissionId);
                            cmd.Parameters.AddWithValue("@last_update_utc", ToIso8601(DateTime.UtcNow));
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlTransaction tx = (MySqlTransaction)await conn.BeginTransactionAsync(token).ConfigureAwait(false))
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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
        /// <param name="mission">Mission with updated values.</param>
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET process_started_pid = @pid, process_started_utc = @started WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", missionId);
                    cmd.Parameters.AddWithValue("@pid", record ? processId!.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@started", record ? ProcessLaunchSchema.ToText(startedUtc)! : DBNull.Value);
                    return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) > 0;
                }
            }
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimProcessExitAsync(string missionId, int processId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET process_id = NULL, last_update_utc = @last_update_utc WHERE id = @id AND process_id = @process_id;";
                    cmd.Parameters.AddWithValue("@id", missionId);
                    cmd.Parameters.AddWithValue("@process_id", processId);
                    cmd.Parameters.AddWithValue("@last_update_utc", ToIso8601(DateTime.UtcNow));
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
            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET last_heartbeat_utc=COALESCE(@heartbeat,last_heartbeat_utc),stall_recovery_attempts=@attempts WHERE id=@id AND captain_id=@captain AND (process_id=@process OR (process_id IS NULL AND @process IS NULL)) AND status IN ('Assigned','InProgress','Verifying');";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@captain", captainId);
                    cmd.Parameters.AddWithValue("@process", processId.HasValue ? (object)processId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@heartbeat", heartbeatUtc.HasValue ? (object)ToIso8601(heartbeatUtc.Value) : DBNull.Value);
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                string? voyageId = null;
                using (MySqlCommand lookup = conn.CreateCommand())
                {
                    lookup.CommandText = "SELECT voyage_id FROM missions WHERE id = @id;";
                    lookup.Parameters.AddWithValue("@id", id);
                    object? result = await lookup.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result != null && result != DBNull.Value)
                        voyageId = result.ToString();
                }

                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET last_heartbeat_utc = @last_update_utc, last_update_utc = @last_update_utc WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@last_update_utc", ToIso8601(lastUpdateUtc));
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                await TouchVoyageAsync(conn, voyageId, lastUpdateUtc, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Delete a mission by identifier.
        /// </summary>
        /// <param name="id">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task DeleteAsync(string id, CancellationToken token = default)
        {
            await Armada.Core.Services.MissionArchive.RecordAsync(new EventMethods(_ConnectionString), new StageOutcomeMethods(_ConnectionString),
                await ReadAsync(id, token).ConfigureAwait(false), "Delete", token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET rescue_of_mission_id = NULL WHERE rescue_of_mission_id = @id AND EXISTS (SELECT 1 FROM (SELECT id FROM missions WHERE id = @id) AS rescue_target); DELETE FROM stage_outcomes WHERE mission_id IN (SELECT id FROM missions WHERE id = @id); DELETE FROM missions WHERE id = @id;";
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions ORDER BY priority ASC, created_utc ASC;";
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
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
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE voyage_id = @voyage_id ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@voyage_id", voyageId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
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
            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT m.id, m.voyage_id, m.depends_on_mission_id, m.status, v.status FROM missions m LEFT JOIN voyages v ON v.id = m.voyage_id WHERE m.vessel_id = @vessel_id;";
                    cmd.Parameters.AddWithValue("@vessel_id", vesselId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(new MissionAdmissionSnapshot
                            {
                                Id = reader.GetString(0),
                                VoyageId = reader.IsDBNull(1) ? null : reader.GetString(1),
                                DependsOnMissionId = reader.IsDBNull(2) ? null : reader.GetString(2),
                                Status = Enum.Parse<MissionStatusEnum>(reader.GetString(3)),
                                VoyageStatus = reader.IsDBNull(4) ? null : Enum.Parse<VoyageStatusEnum>(reader.GetString(4))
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
            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT id, title, description, status, branch_name, voyage_id FROM missions WHERE vessel_id = @vessel_id AND status IN ('Assigned', 'InProgress', 'Verifying');";
                    cmd.Parameters.AddWithValue("@vessel_id", vesselId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE vessel_id = @vessel_id ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@vessel_id", vesselId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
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
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE captain_id = @captain_id ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@captain_id", captainId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Enumerate missions by status.
        /// </summary>
        /// <param name="status">Mission status.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of missions with the given status.</returns>
        public async Task<List<Mission>> EnumerateByStatusAsync(MissionStatusEnum status, CancellationToken token = default)
        {
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE status = @status ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@status", status.ToString());
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE status = @status AND last_update_utc >= @updated_since ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@status", status.ToString());
                    cmd.Parameters.AddWithValue("@updated_since", updatedSince.ToUniversalTime());
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> conditions = new List<string>();
                List<MySqlParameter> parameters = new List<MySqlParameter>();

                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(new MySqlParameter("@created_after", ToIso8601(query.CreatedAfter.Value)));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(new MySqlParameter("@created_before", ToIso8601(query.CreatedBefore.Value)));
                }
                if (!string.IsNullOrEmpty(query.Status))
                {
                    conditions.Add("status = @status");
                    parameters.Add(new MySqlParameter("@status", query.Status));
                }
                if (query.ExcludeFailureKind.HasValue)
                {
                    conditions.Add("(failure_kind IS NULL OR failure_kind <> @exclude_failure_kind)");
                    parameters.Add(new MySqlParameter("@exclude_failure_kind", MissionFailureKindColumn.ToDbValue(query.ExcludeFailureKind.Value)));
                }
                if (!string.IsNullOrEmpty(query.VoyageId))
                {
                    conditions.Add("voyage_id = @voyage_id");
                    parameters.Add(new MySqlParameter("@voyage_id", query.VoyageId));
                }
                if (!string.IsNullOrEmpty(query.VesselId))
                {
                    conditions.Add("vessel_id = @vessel_id");
                    parameters.Add(new MySqlParameter("@vessel_id", query.VesselId));
                }
                if (!string.IsNullOrEmpty(query.CaptainId))
                {
                    conditions.Add("captain_id = @captain_id");
                    parameters.Add(new MySqlParameter("@captain_id", query.CaptainId));
                }
                if (!string.IsNullOrEmpty(query.ParentMissionId))
                {
                    conditions.Add("parent_mission_id = @parent_mission_id");
                    parameters.Add(new MySqlParameter("@parent_mission_id", query.ParentMissionId));
                }
                if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
                if (query.WaitingGate.HasValue)
                {
                    conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                    parameters.Add(new MySqlParameter("@waiting_gate", query.WaitingGate.Value.ToString()));
                }
                if (!string.IsNullOrEmpty(query.MissionId))
                {
                    conditions.Add("id = @mission_id");
                    parameters.Add(new MySqlParameter("@mission_id", query.MissionId));
                }

                string whereClause = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : "";
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

                // Count
                long totalCount = 0;
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM missions" + whereClause + ";";
                    foreach (MySqlParameter p in parameters) cmd.Parameters.Add(new MySqlParameter(p.ParameterName, p.Value));
                    totalCount = Convert.ToInt64(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false));
                }

                // Query
                List<Mission> results = new List<Mission>();
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions" + whereClause +
                        " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                        " LIMIT " + query.PageSize + " OFFSET " + query.Offset + ";";
                    foreach (MySqlParameter p in parameters) cmd.Parameters.Add(new MySqlParameter(p.ParameterName, p.Value));
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }

                return EnumerationResult<Mission>.Create(query, results, totalCount);
            }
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM missions WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@id", id);
                    long count = Convert.ToInt64(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false));
                    return count > 0;
                }
            }
        }

        /// <summary>
        /// Read a mission by tenant and identifier (tenant-scoped).
        /// </summary>
        public async Task<Mission?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        if (await reader.ReadAsync(token).ConfigureAwait(false))
                            return MissionFromReader(reader);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Delete a mission by tenant and identifier (tenant-scoped).
        /// </summary>
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            await Armada.Core.Services.MissionArchive.RecordAsync(new EventMethods(_ConnectionString), new StageOutcomeMethods(_ConnectionString),
                await ReadAsync(tenantId, id, token).ConfigureAwait(false), "Delete", token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET rescue_of_mission_id = NULL WHERE rescue_of_mission_id = @id AND EXISTS (SELECT 1 FROM (SELECT id FROM missions WHERE tenant_id = @tenantId AND id = @id) AS rescue_target); DELETE FROM stage_outcomes WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND id = @id); DELETE FROM missions WHERE tenant_id = @tenantId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Enumerate all missions in a tenant (tenant-scoped).
        /// </summary>
        public async Task<List<Mission>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// Enumerate missions with pagination and filtering (tenant-scoped).
        /// </summary>
        public async Task<EnumerationResult<Mission>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (query == null) query = new EnumerationQuery();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> conditions = new List<string> { "tenant_id = @tenantId" };
                List<MySqlParameter> parameters = new List<MySqlParameter> { new MySqlParameter("@tenantId", tenantId) };

                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(new MySqlParameter("@created_after", ToIso8601(query.CreatedAfter.Value)));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(new MySqlParameter("@created_before", ToIso8601(query.CreatedBefore.Value)));
                }
                if (!string.IsNullOrEmpty(query.Status))
                {
                    conditions.Add("status = @status");
                    parameters.Add(new MySqlParameter("@status", query.Status));
                }
                if (query.ExcludeFailureKind.HasValue)
                {
                    conditions.Add("(failure_kind IS NULL OR failure_kind <> @exclude_failure_kind)");
                    parameters.Add(new MySqlParameter("@exclude_failure_kind", MissionFailureKindColumn.ToDbValue(query.ExcludeFailureKind.Value)));
                }
                if (!string.IsNullOrEmpty(query.VoyageId))
                {
                    conditions.Add("voyage_id = @voyage_id");
                    parameters.Add(new MySqlParameter("@voyage_id", query.VoyageId));
                }
                if (!string.IsNullOrEmpty(query.VesselId))
                {
                    conditions.Add("vessel_id = @vessel_id");
                    parameters.Add(new MySqlParameter("@vessel_id", query.VesselId));
                }
                if (!string.IsNullOrEmpty(query.CaptainId))
                {
                    conditions.Add("captain_id = @captain_id");
                    parameters.Add(new MySqlParameter("@captain_id", query.CaptainId));
                }
                if (!string.IsNullOrEmpty(query.ParentMissionId))
                {
                    conditions.Add("parent_mission_id = @parent_mission_id");
                    parameters.Add(new MySqlParameter("@parent_mission_id", query.ParentMissionId));
                }
                if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
                if (query.WaitingGate.HasValue)
                {
                    conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                    parameters.Add(new MySqlParameter("@waiting_gate", query.WaitingGate.Value.ToString()));
                }
                if (!string.IsNullOrEmpty(query.MissionId))
                {
                    conditions.Add("id = @mission_id");
                    parameters.Add(new MySqlParameter("@mission_id", query.MissionId));
                }

                string whereClause = " WHERE " + string.Join(" AND ", conditions);
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

                long totalCount = 0;
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM missions" + whereClause + ";";
                    foreach (MySqlParameter p in parameters) cmd.Parameters.Add(new MySqlParameter(p.ParameterName, p.Value));
                    totalCount = Convert.ToInt64(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false));
                }

                List<Mission> results = new List<Mission>();
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions" + whereClause +
                        " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                        " LIMIT " + query.PageSize + " OFFSET " + query.Offset + ";";
                    foreach (MySqlParameter p in parameters) cmd.Parameters.Add(new MySqlParameter(p.ParameterName, p.Value));
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND voyage_id = @voyage_id ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@voyage_id", voyageId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByVesselAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND vessel_id = @vessel_id ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@vessel_id", vesselId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByCaptainAsync(string tenantId, string captainId, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND captain_id = @captain_id ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@captain_id", captainId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                            results.Add(MissionFromReader(reader));
                    }
                }
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<Mission>> EnumerateByStatusAsync(string tenantId, MissionStatusEnum status, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<Mission> results = new List<Mission>();

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND status = @status ORDER BY priority ASC, created_utc ASC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@status", status.ToString());
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM missions WHERE tenant_id = @tenantId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@id", id);
                    long count = Convert.ToInt64(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false));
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.Parameters.AddWithValue("@id", id);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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
            await Armada.Core.Services.MissionArchive.RecordAsync(new EventMethods(_ConnectionString), new StageOutcomeMethods(_ConnectionString),
                await ReadAsync(tenantId, userId, id, token).ConfigureAwait(false), "Delete", token).ConfigureAwait(false);
            if (string.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (string.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (string.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE missions SET rescue_of_mission_id = NULL WHERE rescue_of_mission_id = @id AND EXISTS (SELECT 1 FROM (SELECT id FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id) AS rescue_target); DELETE FROM stage_outcomes WHERE mission_id IN (SELECT id FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id); DELETE FROM missions WHERE tenant_id = @tenantId AND user_id = @userId AND id = @id;";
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions WHERE tenant_id = @tenantId AND user_id = @userId ORDER BY created_utc DESC;";
                    cmd.Parameters.AddWithValue("@tenantId", tenantId);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                List<string> conditions = new List<string> { "tenant_id = @tenantId", "user_id = @userId" };
                List<MySqlParameter> parameters = new List<MySqlParameter>
                {
                    new MySqlParameter("@tenantId", tenantId),
                    new MySqlParameter("@userId", userId)
                };

                if (query.CreatedAfter.HasValue)
                {
                    conditions.Add("created_utc > @created_after");
                    parameters.Add(new MySqlParameter("@created_after", ToIso8601(query.CreatedAfter.Value)));
                }
                if (query.CreatedBefore.HasValue)
                {
                    conditions.Add("created_utc < @created_before");
                    parameters.Add(new MySqlParameter("@created_before", ToIso8601(query.CreatedBefore.Value)));
                }
                if (!string.IsNullOrEmpty(query.Status))
                {
                    conditions.Add("status = @status");
                    parameters.Add(new MySqlParameter("@status", query.Status));
                }
                if (query.ExcludeFailureKind.HasValue)
                {
                    conditions.Add("(failure_kind IS NULL OR failure_kind <> @exclude_failure_kind)");
                    parameters.Add(new MySqlParameter("@exclude_failure_kind", MissionFailureKindColumn.ToDbValue(query.ExcludeFailureKind.Value)));
                }
                if (!string.IsNullOrEmpty(query.VoyageId))
                {
                    conditions.Add("voyage_id = @voyage_id");
                    parameters.Add(new MySqlParameter("@voyage_id", query.VoyageId));
                }
                if (!string.IsNullOrEmpty(query.VesselId))
                {
                    conditions.Add("vessel_id = @vessel_id");
                    parameters.Add(new MySqlParameter("@vessel_id", query.VesselId));
                }
                if (!string.IsNullOrEmpty(query.CaptainId))
                {
                    conditions.Add("captain_id = @captain_id");
                    parameters.Add(new MySqlParameter("@captain_id", query.CaptainId));
                }
                if (!string.IsNullOrEmpty(query.ParentMissionId))
                {
                    conditions.Add("parent_mission_id = @parent_mission_id");
                    parameters.Add(new MySqlParameter("@parent_mission_id", query.ParentMissionId));
                }
                if (query.RootsOnly == true) conditions.Add("parent_mission_id IS NULL AND depends_on_mission_id IS NULL");
                if (query.WaitingGate.HasValue)
                {
                    conditions.Add("status = 'Pending' AND id IN (SELECT mission_id FROM mission_wait_intervals WHERE ended_utc IS NULL AND gate = @waiting_gate)");
                    parameters.Add(new MySqlParameter("@waiting_gate", query.WaitingGate.Value.ToString()));
                }
                if (!string.IsNullOrEmpty(query.MissionId))
                {
                    conditions.Add("id = @mission_id");
                    parameters.Add(new MySqlParameter("@mission_id", query.MissionId));
                }

                string whereClause = " WHERE " + string.Join(" AND ", conditions);
                string orderDirection = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";

                long totalCount = 0;
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM missions" + whereClause + ";";
                    foreach (MySqlParameter p in parameters) cmd.Parameters.Add(new MySqlParameter(p.ParameterName, p.Value));
                    totalCount = Convert.ToInt64(await cmd.ExecuteScalarAsync(token).ConfigureAwait(false));
                }

                List<Mission> results = new List<Mission>();
                using (MySqlCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT * FROM missions" + whereClause +
                        " ORDER BY created_utc " + orderDirection + ", id " + orderDirection +
                        " LIMIT " + query.PageSize + " OFFSET " + query.Offset + ";";
                    foreach (MySqlParameter p in parameters) cmd.Parameters.Add(new MySqlParameter(p.ParameterName, p.Value));
                    using (MySqlDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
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
            using MySqlConnection connection = new MySqlConnection(_ConnectionString);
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
        public Task<List<MissionSummary>> EnumerateSummariesByVesselAsync(string vesselId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByVesselAsync(vesselId, token);

        /// <inheritdoc />
        public Task<List<MissionSummary>> EnumerateSummariesByCaptainAsync(string captainId, CancellationToken token = default)
            => _Summaries.EnumerateSummariesByCaptainAsync(captainId, token);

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

        private async Task InsertMissionAsync(MySqlConnection conn, MySqlTransaction? tx, Mission mission, CancellationToken token)
        {
            using (MySqlCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"INSERT INTO missions (id, tenant_id, user_id, voyage_id, vessel_id, captain_id, requested_captain_id, captain_target_kind, captain_target_captain_id, captain_target_login_id, captain_target_runtime, captain_target_model, captain_target_strategy, captain_target_strict, captain_target_source, escalated_from_login_id, assigned_harbor_id, title, description, status, mode, priority, stall_recovery_attempts, redispatch_attempts, output_repair_attempts, noop_redispatch_attempts, is_rescue, is_evaluation, worker_envelope_json, rework_round, rework_escalated, tier, parent_mission_id, rescue_of_mission_id, escalation_count, escalated_from_captain_id, escalated_from_model, fan_out_completed_utc, architect_source_mission_id, architect_plan_index, launch_intent_utc, launch_job_id, notes_json, base_branch_name, ready_utc, assigned_utc, owned_paths_json, reads_paths_json, depth, branch_strategy, branch_name, dock_id, process_id, pr_url, commit_hash, diff_snapshot, agent_output, persona, depends_on_mission_id, failure_reason, failure_kind, last_blackbox_entry_id, start_commit, wait_for_voyage_workers, requires_review, review_deny_action, review_comment, reviewed_by_user_id, review_requested_utc, reviewed_utc, review_deadline_utc, total_runtime_ms, created_utc, started_utc, completed_utc, last_update_utc, last_heartbeat_utc)
                    VALUES (@id, @tenant_id, @user_id, @voyage_id, @vessel_id, @captain_id, @requested_captain_id, @captain_target_kind, @captain_target_captain_id, @captain_target_login_id, @captain_target_runtime, @captain_target_model, @captain_target_strategy, @captain_target_strict, @captain_target_source, @escalated_from_login_id, @assigned_harbor_id, @title, @description, @status, @mode, @priority, @stall_recovery_attempts, @redispatch_attempts, @output_repair_attempts, @noop_redispatch_attempts, @is_rescue, @is_evaluation, @worker_envelope_json, @rework_round, @rework_escalated, @tier, @parent_mission_id, @rescue_of_mission_id, @escalation_count, @escalated_from_captain_id, @escalated_from_model, @fan_out_completed_utc, @architect_source_mission_id, @architect_plan_index, @launch_intent_utc, @launch_job_id, @notes_json, @base_branch_name, @ready_utc, @assigned_utc, @owned_paths_json, @reads_paths_json, @depth, @branch_strategy, @branch_name, @dock_id, @process_id, @pr_url, @commit_hash, @diff_snapshot, @agent_output, @persona, @depends_on_mission_id, @failure_reason, @failure_kind, @last_blackbox_entry_id, @start_commit, @wait_for_voyage_workers, @requires_review, @review_deny_action, @review_comment, @reviewed_by_user_id, @review_requested_utc, @reviewed_utc, @review_deadline_utc, @total_runtime_ms, @created_utc, @started_utc, @completed_utc, @last_update_utc, @last_heartbeat_utc);";
                cmd.Parameters.AddWithValue("@id", mission.Id);
                cmd.Parameters.AddWithValue("@tenant_id", (object?)mission.TenantId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@user_id", (object?)mission.UserId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@voyage_id", (object?)mission.VoyageId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@vessel_id", (object?)mission.VesselId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@captain_id", (object?)mission.CaptainId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@requested_captain_id", (object?)mission.RequestedCaptainId ?? DBNull.Value);
                Armada.Core.Database.CaptainTargetColumns.AddMissionParameters(cmd, mission);
                cmd.Parameters.AddWithValue("@assigned_harbor_id", (object?)mission.AssignedHarborId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@title", mission.Title);
                cmd.Parameters.AddWithValue("@description", (object?)mission.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", mission.Status.ToString());
                cmd.Parameters.AddWithValue("@mode", mission.Mode.ToString());
                cmd.Parameters.AddWithValue("@priority", mission.Priority);
                cmd.Parameters.AddWithValue("@stall_recovery_attempts", mission.StallRecoveryAttempts);
                    cmd.Parameters.AddWithValue("@redispatch_attempts", mission.RedispatchAttempts);
                cmd.Parameters.AddWithValue("@output_repair_attempts", mission.OutputRepairAttempts);
                cmd.Parameters.AddWithValue("@noop_redispatch_attempts", mission.NoOpRedispatchAttempts);
                cmd.Parameters.AddWithValue("@is_rescue", (mission.IsRescue ? 1 : 0));
                cmd.Parameters.AddWithValue("@is_evaluation", (mission.IsEvaluation ? 1 : 0));
                cmd.Parameters.AddWithValue("@worker_envelope_json", (object?)Armada.Core.Services.WorkerEnvelopeRules.ToJson(mission.WorkerEnvelope) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rework_round", mission.ReworkRound);
                cmd.Parameters.AddWithValue("@rework_escalated", (mission.ReworkEscalated ? 1 : 0));
                cmd.Parameters.AddWithValue("@tier", (object?)mission.Tier?.ToString() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@parent_mission_id", (object?)mission.ParentMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rescue_of_mission_id", (object?)mission.RescueOfMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@escalation_count", mission.EscalationCount);
                cmd.Parameters.AddWithValue("@escalated_from_captain_id", (object?)mission.EscalatedFromCaptainId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@escalated_from_model", (object?)mission.EscalatedFromModel ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@fan_out_completed_utc", mission.FanOutCompletedUtc.HasValue ? (object)ToIso8601(mission.FanOutCompletedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@architect_source_mission_id", (object?)mission.ArchitectSourceMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@architect_plan_index", mission.ArchitectPlanIndex.HasValue ? (object)mission.ArchitectPlanIndex.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@launch_intent_utc", mission.LaunchIntentUtc.HasValue ? (object)ToIso8601(mission.LaunchIntentUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@launch_job_id", (object?)mission.LaunchJobId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@notes_json", (object?)Armada.Core.Services.MissionNotes.ToJson(mission.Notes) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@base_branch_name", (object?)mission.BaseBranchName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@owned_paths_json", (object?)mission.OwnedPathsJson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@reads_paths_json", (object?)mission.ReadsPathsJson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@depth", Math.Clamp(mission.Depth, 0, 16));
                cmd.Parameters.AddWithValue("@branch_strategy", mission.BranchStrategy.ToString());
                cmd.Parameters.AddWithValue("@ready_utc", mission.ReadyUtc.HasValue ? (object)ToIso8601(mission.ReadyUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@assigned_utc", mission.AssignedUtc.HasValue ? (object)ToIso8601(mission.AssignedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@branch_name", (object?)mission.BranchName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@dock_id", (object?)mission.DockId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@process_id", mission.ProcessId.HasValue ? (object)mission.ProcessId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@pr_url", (object?)mission.PrUrl ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@commit_hash", (object?)mission.CommitHash ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@diff_snapshot", (object?)mission.DiffSnapshot ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@agent_output", (object?)mission.AgentOutput ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@persona", (object?)mission.Persona ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@depends_on_mission_id", (object?)mission.DependsOnMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@failure_reason", (object?)mission.FailureReason ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@failure_kind", MissionFailureKindColumn.ToDbValue(mission.FailureKind));
                cmd.Parameters.AddWithValue("@last_blackbox_entry_id", (object?)mission.LastBlackBoxEntryId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@start_commit", (object?)mission.StartCommit ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@wait_for_voyage_workers", (mission.WaitForVoyageWorkers ? 1 : 0));
                cmd.Parameters.AddWithValue("@requires_review", mission.RequiresReview ? 1 : 0);
                cmd.Parameters.AddWithValue("@review_deny_action", mission.ReviewDenyAction.ToString());
                cmd.Parameters.AddWithValue("@review_comment", (object?)mission.ReviewComment ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@reviewed_by_user_id", (object?)mission.ReviewedByUserId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@review_requested_utc", mission.ReviewRequestedUtc.HasValue ? (object)ToIso8601(mission.ReviewRequestedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@reviewed_utc", mission.ReviewedUtc.HasValue ? (object)ToIso8601(mission.ReviewedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@review_deadline_utc", mission.ReviewDeadlineUtc.HasValue ? (object)ToIso8601(mission.ReviewDeadlineUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@total_runtime_ms", mission.TotalRuntimeMs.HasValue ? (object)mission.TotalRuntimeMs.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@created_utc", ToIso8601(mission.CreatedUtc));
                cmd.Parameters.AddWithValue("@started_utc", mission.StartedUtc.HasValue ? (object)ToIso8601(mission.StartedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@completed_utc", mission.CompletedUtc.HasValue ? (object)ToIso8601(mission.CompletedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@last_update_utc", ToIso8601(mission.LastUpdateUtc));
                cmd.Parameters.AddWithValue("@last_heartbeat_utc", mission.LastHeartbeatUtc.HasValue ? (object)ToIso8601(mission.LastHeartbeatUtc.Value) : DBNull.Value);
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

            using (MySqlConnection conn = new MySqlConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                rows = await UpdateRowAsync(conn, null, mission, expectedStatuses, expectedLastUpdateUtc, token).ConfigureAwait(false);

                if (rows > 0)
                    await TouchVoyageAsync(conn, mission.VoyageId, mission.LastUpdateUtc, token).ConfigureAwait(false);
            }

            return rows > 0;
        }

        private async Task<int> UpdateRowAsync(MySqlConnection conn, MySqlTransaction? tx, Mission mission, IReadOnlyCollection<MissionStatusEnum>? expectedStatuses, DateTime? expectedLastUpdateUtc, CancellationToken token)
        {
            mission.LastUpdateUtc = DateTime.UtcNow;
            using (MySqlCommand cmd = conn.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = @"UPDATE missions SET
                    tenant_id = @tenant_id,
                        user_id = @user_id,
                    voyage_id = @voyage_id,
                    vessel_id = @vessel_id,
                    captain_id = @captain_id,
                    requested_captain_id = @requested_captain_id, captain_target_kind = @captain_target_kind, captain_target_captain_id = @captain_target_captain_id, captain_target_login_id = @captain_target_login_id, captain_target_runtime = @captain_target_runtime, captain_target_model = @captain_target_model, captain_target_strategy = @captain_target_strategy, captain_target_strict = @captain_target_strict, captain_target_source = @captain_target_source, escalated_from_login_id = @escalated_from_login_id,
                    assigned_harbor_id = @assigned_harbor_id,
                    title = @title,
                    description = @description,
                    status = @status,
                    mode = @mode,
                    priority = @priority,
                    stall_recovery_attempts = @stall_recovery_attempts, redispatch_attempts = @redispatch_attempts, output_repair_attempts = @output_repair_attempts, noop_redispatch_attempts = @noop_redispatch_attempts, is_rescue = @is_rescue, is_evaluation = @is_evaluation, worker_envelope_json = @worker_envelope_json, rework_round = @rework_round, rework_escalated = @rework_escalated,
                    tier = @tier,
                    parent_mission_id = @parent_mission_id, rescue_of_mission_id = @rescue_of_mission_id, escalation_count = @escalation_count, escalated_from_captain_id = @escalated_from_captain_id, escalated_from_model = @escalated_from_model, fan_out_completed_utc = @fan_out_completed_utc, architect_source_mission_id = @architect_source_mission_id, architect_plan_index = @architect_plan_index, launch_intent_utc = @launch_intent_utc, launch_job_id = @launch_job_id, notes_json = @notes_json, base_branch_name = @base_branch_name, ready_utc = @ready_utc, assigned_utc = COALESCE(@assigned_utc, assigned_utc), owned_paths_json = @owned_paths_json, reads_paths_json = @reads_paths_json, depth = @depth, branch_strategy = @branch_strategy,
                    branch_name = @branch_name,
                    dock_id = @dock_id,
                    process_id = @process_id,
                    pr_url = @pr_url,
                    commit_hash = @commit_hash,
                    diff_snapshot = @diff_snapshot,
                    agent_output = @agent_output,
                    persona = @persona,
                    depends_on_mission_id = @depends_on_mission_id,
                    failure_reason = @failure_reason,
                    failure_kind = @failure_kind, last_blackbox_entry_id = COALESCE(@last_blackbox_entry_id, last_blackbox_entry_id), start_commit = @start_commit,
                    wait_for_voyage_workers = @wait_for_voyage_workers,
                    requires_review = @requires_review,
                    review_deny_action = @review_deny_action,
                    review_comment = @review_comment,
                    reviewed_by_user_id = @reviewed_by_user_id,
                    review_requested_utc = @review_requested_utc,
                    reviewed_utc = @reviewed_utc,
                    review_deadline_utc = @review_deadline_utc,
                    total_runtime_ms = @total_runtime_ms,
                    started_utc = @started_utc,
                    completed_utc = @completed_utc,
                    last_update_utc = @last_update_utc
                    WHERE id = @id" + ExpectedStatusClause(cmd, expectedStatuses) + (expectedLastUpdateUtc.HasValue ? " AND last_update_utc = @expected_last_update_utc" : "") + ";";
                if (expectedLastUpdateUtc.HasValue) cmd.Parameters.AddWithValue("@expected_last_update_utc", ToIso8601(expectedLastUpdateUtc.Value));
                cmd.Parameters.AddWithValue("@id", mission.Id);
                cmd.Parameters.AddWithValue("@tenant_id", (object?)mission.TenantId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@user_id", (object?)mission.UserId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@voyage_id", (object?)mission.VoyageId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@vessel_id", (object?)mission.VesselId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@captain_id", (object?)mission.CaptainId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@requested_captain_id", (object?)mission.RequestedCaptainId ?? DBNull.Value);
                Armada.Core.Database.CaptainTargetColumns.AddMissionParameters(cmd, mission);
                cmd.Parameters.AddWithValue("@assigned_harbor_id", (object?)mission.AssignedHarborId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@title", mission.Title);
                cmd.Parameters.AddWithValue("@description", (object?)mission.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", mission.Status.ToString());
                cmd.Parameters.AddWithValue("@mode", mission.Mode.ToString());
                cmd.Parameters.AddWithValue("@priority", mission.Priority);
                cmd.Parameters.AddWithValue("@stall_recovery_attempts", mission.StallRecoveryAttempts);
                cmd.Parameters.AddWithValue("@redispatch_attempts", mission.RedispatchAttempts);
                cmd.Parameters.AddWithValue("@output_repair_attempts", mission.OutputRepairAttempts);
                cmd.Parameters.AddWithValue("@noop_redispatch_attempts", mission.NoOpRedispatchAttempts);
                cmd.Parameters.AddWithValue("@is_rescue", (mission.IsRescue ? 1 : 0));
                cmd.Parameters.AddWithValue("@is_evaluation", (mission.IsEvaluation ? 1 : 0));
                cmd.Parameters.AddWithValue("@worker_envelope_json", (object?)Armada.Core.Services.WorkerEnvelopeRules.ToJson(mission.WorkerEnvelope) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rework_round", mission.ReworkRound);
                cmd.Parameters.AddWithValue("@rework_escalated", (mission.ReworkEscalated ? 1 : 0));
                cmd.Parameters.AddWithValue("@tier", (object?)mission.Tier?.ToString() ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@parent_mission_id", (object?)mission.ParentMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@rescue_of_mission_id", (object?)mission.RescueOfMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@escalation_count", mission.EscalationCount);
                cmd.Parameters.AddWithValue("@escalated_from_captain_id", (object?)mission.EscalatedFromCaptainId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@escalated_from_model", (object?)mission.EscalatedFromModel ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@fan_out_completed_utc", mission.FanOutCompletedUtc.HasValue ? (object)ToIso8601(mission.FanOutCompletedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@architect_source_mission_id", (object?)mission.ArchitectSourceMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@architect_plan_index", mission.ArchitectPlanIndex.HasValue ? (object)mission.ArchitectPlanIndex.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@launch_intent_utc", mission.LaunchIntentUtc.HasValue ? (object)ToIso8601(mission.LaunchIntentUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@launch_job_id", (object?)mission.LaunchJobId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@notes_json", (object?)Armada.Core.Services.MissionNotes.ToJson(mission.Notes) ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@base_branch_name", (object?)mission.BaseBranchName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@owned_paths_json", (object?)mission.OwnedPathsJson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@reads_paths_json", (object?)mission.ReadsPathsJson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@depth", Math.Clamp(mission.Depth, 0, 16));
                cmd.Parameters.AddWithValue("@branch_strategy", mission.BranchStrategy.ToString());
                cmd.Parameters.AddWithValue("@ready_utc", mission.ReadyUtc.HasValue ? (object)ToIso8601(mission.ReadyUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@assigned_utc", mission.AssignedUtc.HasValue ? (object)ToIso8601(mission.AssignedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@branch_name", (object?)mission.BranchName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@dock_id", (object?)mission.DockId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@process_id", mission.ProcessId.HasValue ? (object)mission.ProcessId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@pr_url", (object?)mission.PrUrl ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@commit_hash", (object?)mission.CommitHash ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@diff_snapshot", (object?)mission.DiffSnapshot ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@agent_output", (object?)mission.AgentOutput ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@persona", (object?)mission.Persona ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@depends_on_mission_id", (object?)mission.DependsOnMissionId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@failure_reason", (object?)mission.FailureReason ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@failure_kind", MissionFailureKindColumn.ToDbValue(mission.FailureKind));
                cmd.Parameters.AddWithValue("@last_blackbox_entry_id", (object?)mission.LastBlackBoxEntryId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@start_commit", (object?)mission.StartCommit ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@wait_for_voyage_workers", (mission.WaitForVoyageWorkers ? 1 : 0));
                cmd.Parameters.AddWithValue("@requires_review", mission.RequiresReview ? 1 : 0);
                cmd.Parameters.AddWithValue("@review_deny_action", mission.ReviewDenyAction.ToString());
                cmd.Parameters.AddWithValue("@review_comment", (object?)mission.ReviewComment ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@reviewed_by_user_id", (object?)mission.ReviewedByUserId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@review_requested_utc", mission.ReviewRequestedUtc.HasValue ? (object)ToIso8601(mission.ReviewRequestedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@reviewed_utc", mission.ReviewedUtc.HasValue ? (object)ToIso8601(mission.ReviewedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@review_deadline_utc", mission.ReviewDeadlineUtc.HasValue ? (object)ToIso8601(mission.ReviewDeadlineUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@total_runtime_ms", mission.TotalRuntimeMs.HasValue ? (object)mission.TotalRuntimeMs.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@started_utc", mission.StartedUtc.HasValue ? (object)ToIso8601(mission.StartedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@completed_utc", mission.CompletedUtc.HasValue ? (object)ToIso8601(mission.CompletedUtc.Value) : DBNull.Value);
                cmd.Parameters.AddWithValue("@last_update_utc", ToIso8601(mission.LastUpdateUtc));
                return await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        private static string ExpectedStatusClause(MySqlCommand cmd, IReadOnlyCollection<MissionStatusEnum>? expectedStatuses)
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

        private static string ToIso8601(DateTime dt)
        {
            return UtcClock.Format(dt, _Iso8601Format);
        }

        private static DateTime FromIso8601(string value)
        {
            return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        }

        internal static DateTime? FromIso8601Nullable(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            if (value is DateTime dt) return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            string str = value.ToString()!;
            if (string.IsNullOrEmpty(str)) return null;
            return FromIso8601(str);
        }

        private async Task TouchVoyageAsync(MySqlConnection conn, string? voyageId, DateTime lastUpdateUtc, CancellationToken token)
        {
            if (String.IsNullOrEmpty(voyageId)) return;

            using (MySqlCommand cmd = conn.CreateCommand())
            {
                cmd.CommandText = "UPDATE voyages SET last_update_utc = @last_update_utc WHERE id = @voyage_id;";
                cmd.Parameters.AddWithValue("@voyage_id", voyageId);
                cmd.Parameters.AddWithValue("@last_update_utc", ToIso8601(lastUpdateUtc));
                await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        internal static string? NullableString(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            return string.IsNullOrEmpty(str) ? null : str;
        }

        private static int? NullableInt(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt32(value);
        }

        private static long? NullableLong(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt64(value);
        }

        private static Mission MissionFromReader(MySqlDataReader reader)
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
            mission.Priority = Convert.ToInt32(reader["priority"]);
            try { mission.RedispatchAttempts = Convert.ToInt32(reader["redispatch_attempts"]); } catch { }
            try { mission.OutputRepairAttempts = Convert.ToInt32(reader["output_repair_attempts"]); } catch { }
            try { mission.NoOpRedispatchAttempts = Convert.ToInt32(reader["noop_redispatch_attempts"]); } catch { }
            try { mission.IsRescue = reader["is_rescue"] != DBNull.Value && Convert.ToInt64(reader["is_rescue"]) == 1; } catch { }
            try { mission.IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToInt64(reader["is_evaluation"]) == 1; } catch { }
            try { mission.WorkerEnvelope = Armada.Core.Services.WorkerEnvelopeRules.FromJson(NullableString(reader["worker_envelope_json"])); } catch { }
            try { mission.ReworkRound = reader["rework_round"] != DBNull.Value ? Convert.ToInt32(reader["rework_round"]) : 0; } catch { }
            try { mission.ReworkEscalated = reader["rework_escalated"] != DBNull.Value && Convert.ToInt64(reader["rework_escalated"]) == 1; } catch { }
            try
            {
                string? missionTier = NullableString(reader["tier"]);
                if (!String.IsNullOrEmpty(missionTier) && Enum.TryParse<CaptainTierEnum>(missionTier, out CaptainTierEnum parsedMissionTier))
                    mission.Tier = parsedMissionTier;
            }
            catch { }
            mission.ParentMissionId = NullableString(reader["parent_mission_id"]);
            mission.BranchName = NullableString(reader["branch_name"]);
            mission.DockId = NullableString(reader["dock_id"]);
            mission.ProcessId = NullableInt(reader["process_id"]);
            mission.PrUrl = NullableString(reader["pr_url"]);
            mission.CommitHash = NullableString(reader["commit_hash"]);
            mission.DiffSnapshot = NullableString(reader["diff_snapshot"]);
            try { mission.AgentOutput = NullableString(reader["agent_output"]); } catch { }
            mission.CreatedUtc = DateTime.SpecifyKind(Convert.ToDateTime(reader["created_utc"]), DateTimeKind.Utc);
            mission.StartedUtc = FromIso8601Nullable(reader["started_utc"]);
            mission.RescueOfMissionId = reader["rescue_of_mission_id"] == DBNull.Value ? null : reader["rescue_of_mission_id"].ToString();
            mission.EscalationCount = reader["escalation_count"] == DBNull.Value ? 0 : Convert.ToInt32(reader["escalation_count"]);
            mission.EscalatedFromCaptainId = reader["escalated_from_captain_id"] == DBNull.Value ? null : reader["escalated_from_captain_id"].ToString();
            mission.EscalatedFromModel = reader["escalated_from_model"] == DBNull.Value ? null : reader["escalated_from_model"].ToString();
            mission.FanOutCompletedUtc = FromIso8601Nullable(reader["fan_out_completed_utc"]);
            mission.ArchitectSourceMissionId = reader["architect_source_mission_id"] == DBNull.Value ? null : reader["architect_source_mission_id"].ToString();
            mission.ArchitectPlanIndex = reader["architect_plan_index"] == DBNull.Value ? null : Convert.ToInt32(reader["architect_plan_index"]);
            mission.LaunchIntentUtc = FromIso8601Nullable(reader["launch_intent_utc"]);
            mission.LaunchJobId = reader["launch_job_id"] == DBNull.Value ? null : reader["launch_job_id"].ToString();
            mission.Notes = Armada.Core.Services.MissionNotes.FromJson(reader["notes_json"] == DBNull.Value ? null : reader["notes_json"].ToString());
            mission.BaseBranchName = reader["base_branch_name"] == DBNull.Value ? null : reader["base_branch_name"].ToString();
            mission.OwnedPathsJson = reader["owned_paths_json"] == DBNull.Value ? null : reader["owned_paths_json"].ToString();
            mission.ReadsPathsJson = reader["reads_paths_json"] == DBNull.Value ? null : reader["reads_paths_json"].ToString();
            mission.Depth = Math.Clamp(Convert.ToInt32(reader["depth"]), 0, 16);
            mission.BranchStrategy = Enum.TryParse(reader["branch_strategy"].ToString(), out MissionBranchStrategyEnum strategy) ? strategy : MissionBranchStrategyEnum.New;
            mission.ReadyUtc = FromIso8601Nullable(reader["ready_utc"]);
            mission.AssignedUtc = FromIso8601Nullable(reader["assigned_utc"]);
            mission.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            try { mission.TotalRuntimeMs = NullableLong(reader["total_runtime_ms"]); } catch { }
            mission.LastUpdateUtc = DateTime.SpecifyKind(Convert.ToDateTime(reader["last_update_utc"]), DateTimeKind.Utc);
            mission.StallRecoveryAttempts = Convert.ToInt32(reader["stall_recovery_attempts"]);
            try { mission.LastHeartbeatUtc = reader["last_heartbeat_utc"] == DBNull.Value ? null : DateTime.SpecifyKind(Convert.ToDateTime(reader["last_heartbeat_utc"]), DateTimeKind.Utc); } catch (IndexOutOfRangeException) { }
            try { mission.Persona = NullableString(reader["persona"]); } catch { }
            try { mission.DependsOnMissionId = NullableString(reader["depends_on_mission_id"]); } catch { }
            try { mission.FailureReason = NullableString(reader["failure_reason"]); } catch { }
            try { mission.FailureKind = MissionFailureKindColumn.FromDbValue(reader["failure_kind"]); } catch { }
            try { mission.LastBlackBoxEntryId = NullableString(reader["last_blackbox_entry_id"]); } catch { }
            try { mission.StartCommit = NullableString(reader["start_commit"]); } catch { }
            try { mission.WaitForVoyageWorkers = reader["wait_for_voyage_workers"] != DBNull.Value && Convert.ToInt64(reader["wait_for_voyage_workers"]) == 1; } catch { }
            try { mission.RequiresReview = Convert.ToInt64(reader["requires_review"]) == 1; } catch { }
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
            try { mission.ReviewRequestedUtc = FromIso8601Nullable(reader["review_requested_utc"]); } catch { }
            try { mission.ReviewedUtc = FromIso8601Nullable(reader["reviewed_utc"]); } catch { }
            try { mission.ReviewDeadlineUtc = FromIso8601Nullable(reader["review_deadline_utc"]); } catch { }
            return mission;
        }

        #endregion
    }
}
