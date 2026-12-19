namespace Armada.Core.Database
{
    using System.Data;
    using System.Data.Common;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>Transactional mission-slot ownership shared by all four database providers.</summary>
    internal sealed class CaptainSlotStore
    {
        private readonly DbConnection _Connection;
        private readonly bool _Postgres;
        internal CaptainSlotStore(DbConnection connection)
        {
            _Connection = connection;
            _Postgres = connection.GetType().Name.Contains("Npgsql", StringComparison.Ordinal);
        }

        private DbCommand Command(DbTransaction transaction, string sql, string? captainId = null, string? missionId = null, object? value = null)
        {
            DbCommand cmd = _Connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = sql;
            void Add(string name, object? data) { DbParameter p = cmd.CreateParameter(); p.ParameterName = name; p.Value = data ?? DBNull.Value; cmd.Parameters.Add(p); }
            if (captainId != null) Add("@id", captainId);
            if (missionId != null) Add("@mission", missionId);
            Add("@value", value);
            Add("@now", Timestamp(DateTime.UtcNow));
            return cmd;
        }

        private object Timestamp(DateTime value)
        {
            // PostgreSQL TIMESTAMP columns keep clock digits; an unspecified kind binds as timestamp without time zone
            // so a non-UTC session does not shift the value.
            if (_Postgres) return DateTime.SpecifyKind(value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value, DateTimeKind.Unspecified);
            return value.ToString("o", CultureInfo.InvariantCulture);
        }

        private static void ValidateExclusive(string captainId, string sessionId, CaptainStateEnum? state = null)
        {
            if (String.IsNullOrWhiteSpace(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrWhiteSpace(sessionId)) throw new ArgumentNullException(nameof(sessionId));
            if (state.HasValue && state != CaptainStateEnum.Analyzing)
                throw new ArgumentOutOfRangeException(nameof(state), "Exclusive ownership requires Analyzing.");
        }

        internal async Task<bool> ClaimExclusiveAsync(string captainId, string sessionId, CaptainStateEnum state, bool recover, CancellationToken token)
        {
            ValidateExclusive(captainId, sessionId, state);
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand cmd = Command(tx, @"UPDATE captains SET process_id=CASE WHEN current_session_id=@mission THEN process_id ELSE NULL END,
                current_session_id=@mission,state=@value,last_heartbeat_utc=@now,last_update_utc=@now
                WHERE id=@id AND active_mission_count=0 AND
                ((state='Idle' AND current_session_id IS NULL AND active=" + (_Postgres ? "TRUE" : "1") + @"
                  AND (quarantine_until_utc IS NULL OR quarantine_until_utc<=@now))
                 OR (state=@value AND (current_session_id=@mission" + (recover ? " OR current_session_id IS NULL" : "") + ")));", captainId, sessionId, state.ToString());
            bool changed = await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) == 1;
            await tx.CommitAsync(token).ConfigureAwait(false);
            return changed;
        }

        internal async Task<bool> UpdateExclusiveAsync(string captainId, string sessionId, CaptainStateEnum state, int? processId, CancellationToken token)
        {
            ValidateExclusive(captainId, sessionId, state);
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand cmd = Command(tx, @"UPDATE captains SET process_id=@process,
                last_heartbeat_utc=@now,last_update_utc=@now
                WHERE id=@id AND current_session_id=@mission AND state=@value AND active_mission_count=0;", captainId, sessionId, state.ToString());
            DbParameter process = cmd.CreateParameter(); process.ParameterName = "@process"; process.Value = (object?)processId ?? DBNull.Value; cmd.Parameters.Add(process);
            bool changed = await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) == 1;
            await tx.CommitAsync(token).ConfigureAwait(false);
            return changed;
        }

        internal async Task<bool> ReleaseExclusiveAsync(string captainId, string sessionId, CancellationToken token)
        {
            ValidateExclusive(captainId, sessionId);
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand cmd = Command(tx, @"UPDATE captains SET current_session_id=NULL,process_id=NULL,state=CASE WHEN state IN ('Analyzing','Stopping') THEN 'Idle' ELSE state END,
                last_heartbeat_utc=@now,last_update_utc=@now
                WHERE id=@id AND current_session_id=@mission AND active_mission_count=0;", captainId, sessionId);
            bool changed = await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false) == 1;
            await tx.CommitAsync(token).ConfigureAwait(false);
            return changed;
        }

        internal async Task<bool> ClaimAsync(string captainId, string missionId, string? dockId, CancellationToken token, int ceiling = 256, CaptainSelectionRecordSet? selection = null, string? usageHostId = null)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            using DbTransaction tx = await BeginAdmissionTransactionAsync(selection, token).ConfigureAwait(false);
            try
            {
                // The login lock comes first, before any mission, captain or account lock, so claims for two captains on
                // one capped login serialize on the login row and never wait on each other's captain rows.
                await LockCappedLoginAsync(tx, captainId, token).ConfigureAwait(false);
                if (selection != null && !await SelectionScopeMatchesAsync(tx, selection, captainId, missionId, pendingOnly: true, token).ConfigureAwait(false)) return false;
                if (selection?.Decision.Mode == UsageSelectionModeEnum.Enforce && !await LockSelectionMissionAsync(tx, selection, "Pending", token).ConfigureAwait(false)) return false;
                using DbCommand row = Command(tx, "UPDATE captains SET active_mission_count=active_mission_count WHERE id=@id;", captainId);
                await row.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                if (selection?.Decision.Mode == UsageSelectionModeEnum.Enforce
                    && !await CaptainSelectionEnforcement.ValidateEnforcementAsync(_Connection, tx, selection, ceiling, token).ConfigureAwait(false)) return false;
                // ML-2.9 follow-up: admission checked the login's MaxConcurrentMissions from counts read before this
                // transaction; a concurrent dispatch may have taken the last slot since, so it is checked again here.
                if (!await LoginHasRoomAsync(tx, captainId, token).ConfigureAwait(false)) return false;
                // Updating the captain row serializes claims before the unique mission-slot insertion.
                using DbCommand claim = Command(tx, @"UPDATE captains SET state='Working',
                    last_heartbeat_utc=@now,last_update_utc=@now,last_assigned_utc=@now,active_mission_count=active_mission_count+1
                    WHERE id=@id AND active=" + (_Postgres ? "TRUE" : "1") + @" AND current_session_id IS NULL
                    AND state IN ('Idle','Working') AND active_mission_count + " + TurnMethods.RunningOnCaptain + @" < CASE WHEN max_concurrency<1 THEN 1 WHEN max_concurrency>256 THEN 256 ELSE max_concurrency END AND active_mission_count + " + TurnMethods.RunningOnCaptain + @" < @ceiling
                    AND (state='Idle' OR active_mission_count>0)
                    AND (quarantine_until_utc IS NULL OR quarantine_until_utc<=@now)
                    AND NOT EXISTS (SELECT 1 FROM captain_mission_slots s WHERE s.mission_id=@mission)
                    AND NOT EXISTS (SELECT 1 FROM missions m WHERE m.id=@mission AND m.status <> 'Pending');", captainId, missionId, dockId);
                DbParameter maximum = claim.CreateParameter(); maximum.ParameterName = "@ceiling"; maximum.Value = Math.Clamp(ceiling, 1, 256); claim.Parameters.Add(maximum);
                if (await claim.ExecuteNonQueryAsync(token).ConfigureAwait(false) != 1) return false;
                using DbCommand insert = Command(tx, "INSERT INTO captain_mission_slots(mission_id,captain_id,dock_id) VALUES(@mission,@id,@value);", captainId, missionId, dockId);
                await insert.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                using DbCommand assign = Command(tx, "UPDATE missions SET captain_id=@id,status='Assigned',dock_id=COALESCE(@value,dock_id),assigned_utc=@now,last_update_utc=@now,selection_decision_id=NULL,usage_execution_key=@execution WHERE id=@mission AND status='Pending';", captainId, missionId, dockId);
                DbParameter execution = assign.CreateParameter(); execution.ParameterName = "@execution"; execution.Value = selection?.Decision.ExecutionAttemptId ?? Constants.IdGenerator.GenerateKSortable("uex_", 24); assign.Parameters.Add(execution);
                int assigned = await assign.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                if (selection != null)
                {
                    if (assigned != 1) return false;
                    await CaptainSelectionMethods.WriteAggregateAsync(_Connection, tx, selection, token).ConfigureAwait(false);
                    await SetSelectionDecisionAsync(tx, missionId, captainId, selection.Decision.Id, token).ConfigureAwait(false);
                }
                if (assigned == 1) await CaptainSelectionUntrackedExecutions.TrackUnreservedExecutionAsync(_Connection, tx, missionId, selection, token, usageHostId).ConfigureAwait(false);
                await tx.CommitAsync(token).ConfigureAwait(false);
                return true;
            }
            catch (DbException ex) when (UniqueConstraintViolation.IsUniqueViolation(ex))
            {
                await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                return false;
            }
        }

        // Lock the captain's runtime login row when the login caps its concurrent missions. A login without a cap is not
        // locked, so its claims do not serialize.
        private async Task LockCappedLoginAsync(DbTransaction transaction, string captainId, CancellationToken token)
        {
            using DbCommand read = Command(transaction, "SELECT login_id FROM captains WHERE id=@id;", captainId);
            object? result = await read.ExecuteScalarAsync(token).ConfigureAwait(false);
            string? loginId = result == null || result is DBNull ? null : Convert.ToString(result, CultureInfo.InvariantCulture);
            if (String.IsNullOrEmpty(loginId)) return;
            using DbCommand locked = Command(transaction, "UPDATE runtime_logins SET max_concurrent_missions=max_concurrent_missions "
                + "WHERE id=@value AND max_concurrent_missions IS NOT NULL;", value: loginId);
            await locked.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        // Whether the captain's runtime login has a free slot: no login, no cap, or fewer missions and running turns across the login's
        // captains than MaxConcurrentMissions. Read under the login lock.
        private async Task<bool> LoginHasRoomAsync(DbTransaction transaction, string captainId, CancellationToken token)
        {
            using DbCommand limit = Command(transaction, "SELECT l.id, l.max_concurrent_missions FROM runtime_logins l JOIN captains c ON c.login_id=l.id "
                + "WHERE c.id=@id AND l.max_concurrent_missions IS NOT NULL;", captainId);
            string? loginId = null;
            int maximum = 0;
            using (DbDataReader reader = await limit.ExecuteReaderAsync(token).ConfigureAwait(false))
            {
                if (await reader.ReadAsync(token).ConfigureAwait(false))
                {
                    loginId = Convert.ToString(reader[0], CultureInfo.InvariantCulture);
                    maximum = Convert.ToInt32(reader[1], CultureInfo.InvariantCulture);
                }
            }

            if (String.IsNullOrEmpty(loginId)) return true;
            using DbCommand running = Command(transaction, "SELECT COALESCE(SUM(active_mission_count + " + TurnMethods.RunningOnCaptain + "),0) FROM captains WHERE login_id=@value;", value: loginId);
            int count = Convert.ToInt32(await running.ExecuteScalarAsync(token).ConfigureAwait(false), CultureInfo.InvariantCulture);
            return count < maximum;
        }

        // The recorded decision must name this captain and mission, and both must share its tenant and owner.
        private async Task<bool> SelectionScopeMatchesAsync(DbTransaction transaction, CaptainSelectionRecordSet selection, string captainId, string missionId, bool pendingOnly, CancellationToken token)
        {
            bool supportedMode = selection.Decision.Mode == UsageSelectionModeEnum.Observe || selection.Decision.Mode == UsageSelectionModeEnum.Enforce;
            if (!supportedMode || selection.Decision.SelectedCaptainId != captainId || selection.Decision.MissionId != missionId)
                throw new ArgumentException("Selection admission must match its selected captain, mission and an Observe or Enforce mode.", nameof(selection));
            using DbCommand scope = Command(transaction, "SELECT COUNT(*) FROM captains c JOIN missions m ON m.id=@mission "
                + "WHERE c.id=@id AND c.tenant_id=@tenant AND m.tenant_id=@tenant AND ((m.user_id=@owner) OR (m.user_id IS NULL AND @owner IS NULL))"
                + (pendingOnly ? " AND m.status='Pending'" : "") + ";", captainId, missionId);
            DbParameter tenant = scope.CreateParameter();
            tenant.ParameterName = "@tenant";
            tenant.Value = selection.Decision.TenantId;
            scope.Parameters.Add(tenant);
            DbParameter owner = scope.CreateParameter();
            owner.ParameterName = "@owner";
            owner.Value = (object?)selection.Decision.UserId ?? DBNull.Value;
            scope.Parameters.Add(owner);
            return Convert.ToInt32(await scope.ExecuteScalarAsync(token).ConfigureAwait(false), CultureInfo.InvariantCulture) == 1;
        }

        private ValueTask<DbTransaction> BeginAdmissionTransactionAsync(CaptainSelectionRecordSet? selection, CancellationToken token)
        {
            if (selection?.Decision.Mode == UsageSelectionModeEnum.Enforce && _Connection.GetType().Name != "SqliteConnection")
                return _Connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
            return _Connection.BeginTransactionAsync(token);
        }

        private async Task<bool> LockSelectionMissionAsync(DbTransaction transaction, CaptainSelectionRecordSet records, string status, CancellationToken token)
        {
            if (!records.AdmissionMissionVersionUtc.HasValue) throw new ArgumentException("Enforcement requires a mission version.", nameof(records));
            // Acquire mission ownership before captain/account locks. A second admission cannot launch
            // from the same Pending/Verifying version, even when it selected another captain.
            using DbCommand locked = Command(transaction, "UPDATE missions SET last_update_utc=last_update_utc WHERE id=@mission AND last_update_utc=@value AND status='" + status + "';", missionId: records.Decision.MissionId,
                value: Timestamp(records.AdmissionMissionVersionUtc.Value));
            await locked.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            DbParameter tenant = locked.CreateParameter(); tenant.ParameterName = "@tenant"; tenant.Value = records.Decision.TenantId; locked.Parameters.Add(tenant);
            DbParameter owner = locked.CreateParameter(); owner.ParameterName = "@owner"; owner.Value = (object?)records.Decision.UserId ?? DBNull.Value; locked.Parameters.Add(owner);
            locked.CommandText = "SELECT COUNT(*) FROM missions WHERE id=@mission AND last_update_utc=@value AND status='" + status + "' AND tenant_id=@tenant AND ((user_id=@owner) OR (user_id IS NULL AND @owner IS NULL));";
            return Convert.ToInt32(await locked.ExecuteScalarAsync(token).ConfigureAwait(false), CultureInfo.InvariantCulture) == 1;
        }

        private async Task SetSelectionDecisionAsync(DbTransaction transaction, string missionId, string captainId, string decisionId, CancellationToken token)
        {
            using DbCommand command = Command(transaction, "UPDATE missions SET selection_decision_id=@value WHERE id=@mission AND captain_id=@id;", captainId, missionId, decisionId);
            if (await command.ExecuteNonQueryAsync(token).ConfigureAwait(false) != 1)
                throw new InvalidOperationException("Mission ownership changed before its selection decision could be recorded.");
        }

        private const string Count = "(SELECT COUNT(*) FROM captain_mission_slots s WHERE s.captain_id=captains.id AND (EXISTS (SELECT 1 FROM missions vm WHERE vm.id=s.mission_id AND vm.status IN ('Assigned','InProgress')) OR NOT EXISTS (SELECT 1 FROM missions vm WHERE vm.id=s.mission_id)))";
        private static readonly string Refresh = @"UPDATE captains SET
            state=CASE WHEN " + Count + @"=0 AND state IN ('Working','Stalled','Stopping') THEN 'Idle'
                       WHEN " + Count + @">0 AND state IN ('Idle','Stalled') THEN 'Working' ELSE state END,
            active_mission_count=" + Count + @",
            process_id=CASE WHEN current_session_id IS NULL THEN NULL ELSE process_id END,
            recovery_attempts=CASE WHEN " + Count + @"=0 AND current_session_id IS NULL THEN 0 ELSE recovery_attempts END,
            last_update_utc=@now";

        internal async Task<bool> ReleaseAsync(string captainId, string missionId, CancellationToken token, CaptainStateEnum? emptyState = null)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            // Take the same captain row lock as Claim before touching its slot rows.
            using DbCommand row = Command(tx, "UPDATE captains SET active_mission_count=active_mission_count WHERE id=@id;", captainId);
            await row.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand remove = Command(tx, "DELETE FROM captain_mission_slots WHERE captain_id=@id AND mission_id=@mission;", captainId, missionId);
            bool released = await remove.ExecuteNonQueryAsync(token).ConfigureAwait(false) > 0;
            if (released)
            {
                string refreshSql = emptyState.HasValue
                    ? Refresh.Replace("THEN 'Idle'", "THEN '" + emptyState.Value.ToString() + "'", StringComparison.Ordinal) : Refresh;
                using DbCommand refresh = Command(tx, refreshSql + " WHERE id=@id;", captainId);
                await refresh.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await tx.CommitAsync(token).ConfigureAwait(false);
            return released;
        }

        internal async Task<bool> ReleaseVerificationCapacityAsync(string captainId, string missionId, int processId, DateTime version, CancellationToken token)
        {
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand row = Command(tx, "UPDATE captains SET active_mission_count=active_mission_count WHERE id=@id;", captainId);
            await row.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand current = Command(tx, "SELECT COUNT(*) FROM missions WHERE id=@mission AND captain_id=@id AND status='Verifying' AND last_update_utc=@value;", captainId, missionId,
                Timestamp(version));
            if (Convert.ToInt32(await current.ExecuteScalarAsync(token).ConfigureAwait(false)) != 1) return false;
            using DbCommand insert = Command(tx, @"INSERT INTO captain_mission_slots(mission_id,captain_id,process_id,dock_id)
                SELECT m.id,m.captain_id,@value,m.dock_id FROM missions m WHERE m.id=@mission AND m.captain_id=@id AND m.status='Verifying'
                AND NOT EXISTS (SELECT 1 FROM captain_mission_slots s WHERE s.mission_id=@mission);", captainId, missionId, processId);
            await insert.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand retain = Command(tx, @"UPDATE captain_mission_slots SET process_id=@value WHERE captain_id=@id AND mission_id=@mission;", captainId, missionId, processId);
            await retain.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand refresh = Command(tx, Refresh + " WHERE id=@id;", captainId);
            await refresh.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            await tx.CommitAsync(token).ConfigureAwait(false);
            return true;
        }

        internal async Task<bool> ResumeVerificationAsync(string captainId, string missionId, DateTime version, int ceiling, CancellationToken token, CaptainSelectionRecordSet? selection = null, string? usageHostId = null)
        {
            using DbTransaction tx = await BeginAdmissionTransactionAsync(selection, token).ConfigureAwait(false);
            // As in ClaimAsync: the login lock first, so a resume and a claim on one capped login serialize on the login row.
            await LockCappedLoginAsync(tx, captainId, token).ConfigureAwait(false);
            if (selection != null && !await SelectionScopeMatchesAsync(tx, selection, captainId, missionId, pendingOnly: false, token).ConfigureAwait(false)) return false;
            if (selection?.Decision.Mode == UsageSelectionModeEnum.Enforce)
            {
                if (!await LockSelectionMissionAsync(tx, selection, "Verifying", token).ConfigureAwait(false)) return false;
                using DbCommand row = Command(tx, "UPDATE captains SET active_mission_count=active_mission_count WHERE id=@id;", captainId);
                await row.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                if (!await CaptainSelectionEnforcement.ValidateEnforcementAsync(_Connection, tx, selection, ceiling, token).ConfigureAwait(false)) return false;
            }
            // The resumed stage counts against its runtime login's MaxConcurrentMissions like a new claim (a Verifying
            // mission's slot is not counted while its checks run), and running turns count against the captain.
            if (!await LoginHasRoomAsync(tx, captainId, token).ConfigureAwait(false)) return false;
            using DbCommand claim = Command(tx, @"UPDATE captains SET active_mission_count=active_mission_count+1,state='Working',last_update_utc=@now,last_assigned_utc=@now
                WHERE id=@id AND active=" + (_Postgres ? "TRUE" : "1") + @" AND current_session_id IS NULL AND state IN ('Idle','Working')
                AND (quarantine_until_utc IS NULL OR quarantine_until_utc<=@now)
                AND active_mission_count + " + TurnMethods.RunningOnCaptain + @" < CASE WHEN max_concurrency<1 THEN 1 WHEN max_concurrency>256 THEN 256 ELSE max_concurrency END
                AND active_mission_count + " + TurnMethods.RunningOnCaptain + @" < @ceiling
                AND EXISTS (SELECT 1 FROM captain_mission_slots s JOIN missions m ON m.id=s.mission_id
                    WHERE s.captain_id=@id AND s.mission_id=@mission AND m.captain_id=@id AND m.status='Verifying'
                    AND m.process_id IS NULL AND m.last_update_utc=@value);", captainId, missionId,
                Timestamp(version));
            DbParameter maximum = claim.CreateParameter(); maximum.ParameterName = "@ceiling"; maximum.Value = Math.Clamp(ceiling, 1, 256); claim.Parameters.Add(maximum);
            if (await claim.ExecuteNonQueryAsync(token).ConfigureAwait(false) != 1) return false;
            using DbCommand mission = Command(tx, @"UPDATE missions SET status='InProgress',last_update_utc=@now,selection_decision_id=NULL,usage_execution_key=@execution
                WHERE id=@mission AND captain_id=@id AND status='Verifying' AND process_id IS NULL AND last_update_utc=@value;", captainId, missionId,
                Timestamp(version));
            DbParameter execution = mission.CreateParameter(); execution.ParameterName = "@execution"; execution.Value = selection?.Decision.ExecutionAttemptId ?? Constants.IdGenerator.GenerateKSortable("uex_", 24); mission.Parameters.Add(execution);
            if (await mission.ExecuteNonQueryAsync(token).ConfigureAwait(false) != 1) return false;
            using DbCommand refresh = Command(tx, Refresh + " WHERE id=@id;", captainId);
            await refresh.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            if (selection != null)
            {
                await CaptainSelectionMethods.WriteAggregateAsync(_Connection, tx, selection, token).ConfigureAwait(false);
                await SetSelectionDecisionAsync(tx, missionId, captainId, selection.Decision.Id, token).ConfigureAwait(false);
            }
            await CaptainSelectionUntrackedExecutions.TrackUnreservedExecutionAsync(_Connection, tx, missionId, selection, token, usageHostId).ConfigureAwait(false);
            await tx.CommitAsync(token).ConfigureAwait(false);
            return true;
        }

        internal async Task<bool> SetAssignmentAsync(string captainId, string missionId, string column, object value, CancellationToken token)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            if (value is string text && String.IsNullOrEmpty(text)) throw new ArgumentNullException(nameof(value));
            if (column != "process_id" && column != "dock_id") throw new ArgumentException("Unsupported assignment field", nameof(column));
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand row = Command(tx, "UPDATE captains SET active_mission_count=active_mission_count WHERE id=@id;", captainId);
            await row.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand slot = Command(tx, "UPDATE captain_mission_slots SET " + column + "=@value WHERE captain_id=@id AND mission_id=@mission;", captainId, missionId, value);
            bool result = await slot.ExecuteNonQueryAsync(token).ConfigureAwait(false) > 0;
            if (result)
            {
                using DbCommand mission = Command(tx, "UPDATE missions SET " + column + "=@value WHERE id=@mission AND captain_id=@id AND status IN ('Assigned','InProgress','Verifying');", captainId, missionId, value);
                await mission.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            await tx.CommitAsync(token).ConfigureAwait(false);
            return result;
        }

        internal async Task<int?> ReadProcessAsync(string captainId, string missionId, CancellationToken token)
        {
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand read = Command(tx, "SELECT process_id FROM captain_mission_slots WHERE captain_id=@id AND mission_id=@mission;", captainId, missionId);
            object? result = await read.ExecuteScalarAsync(token).ConfigureAwait(false);
            await tx.CommitAsync(token).ConfigureAwait(false);
            return result == null || result == DBNull.Value ? null : Convert.ToInt32(result);
        }

        internal async Task ReconcileAsync(CancellationToken token)
        {
            using DbTransaction tx = await _Connection.BeginTransactionAsync(token).ConfigureAwait(false);
            using DbCommand row = Command(tx, "UPDATE captains SET active_mission_count=active_mission_count;");
            await row.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand delete = Command(tx, @"DELETE FROM captain_mission_slots WHERE NOT EXISTS
                (SELECT 1 FROM missions m WHERE m.id=captain_mission_slots.mission_id AND m.captain_id=captain_mission_slots.captain_id AND m.status IN ('Assigned','InProgress','Verifying'));");
            await delete.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand insert = Command(tx, @"INSERT INTO captain_mission_slots(mission_id,captain_id,process_id,dock_id)
                SELECT m.id,m.captain_id,m.process_id,m.dock_id FROM missions m JOIN captains c ON c.id=m.captain_id WHERE m.status IN ('Assigned','InProgress','Verifying')
                AND NOT EXISTS (SELECT 1 FROM captain_mission_slots s WHERE s.mission_id=m.id);");
            await insert.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            using DbCommand refresh = Command(tx, Refresh + " WHERE active_mission_count>0 OR " + Count + ">0;");
            await refresh.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            await tx.CommitAsync(token).ConfigureAwait(false);
        }
    }
}
