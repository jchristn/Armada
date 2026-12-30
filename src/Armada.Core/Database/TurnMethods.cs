namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Stored turns on either provider. Thread safe.
    /// </summary>
    internal sealed class TurnMethods : ITurnMethods
    {
        /// <summary>
        /// Running turns of the captain row a statement reads or updates.
        /// </summary>
        internal const string RunningOnCaptain = "(SELECT COUNT(*) FROM turns rt WHERE rt.captain_id=captains.id AND rt.state='Running')";

        // The tenant of the wake that started a turn. The wake may not be Running yet: its item is filed first.
        private const string _WakeTenant = "SELECT w.tenant_id FROM wakes w JOIN turns t ON t.inbox_item_id = w.inbox_item_id WHERE t.id = @id;";
        private const string Columns = "id, tenant_id, user_id, employee_id, revision_id, kind, state, conversation_id, inbox_item_id, reply_message_id, lineage_id, hop, depth, run_token_id, captain_id, wait_reason, wait_detail, end_reason, told_by_turn_id, created_utc, started_utc, ended_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal TurnMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Turn> CreateAsync(Turn turn, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            await _Sql.WriteAsync((connection, transaction) => _Sql.ExecuteAsync(connection, transaction,
                "INSERT INTO turns (" + Columns + ") VALUES (@id, @tenant, @user, @employee, @revision, @kind, @state, @conversation, @inbox, @reply, @lineage, @hop, @depth, @runtoken, @captain, @wait, @detail, @reason, @told, @created, @started, @ended, @updated);",
                cmd =>
                {
                    _Sql.Add(cmd, "@id", turn.Id);
                    _Sql.Add(cmd, "@tenant", turn.TenantId);
                    _Sql.Add(cmd, "@user", turn.UserId);
                    _Sql.Add(cmd, "@employee", turn.EmployeeId);
                    _Sql.Add(cmd, "@revision", turn.RevisionId);
                    _Sql.Add(cmd, "@kind", turn.Kind.ToString());
                    _Sql.Add(cmd, "@state", turn.State.ToString());
                    _Sql.Add(cmd, "@conversation", turn.ConversationId);
                    _Sql.Add(cmd, "@inbox", turn.InboxItemId);
                    _Sql.Add(cmd, "@reply", turn.ReplyMessageId);
                    _Sql.Add(cmd, "@lineage", turn.LineageId);
                    _Sql.Add(cmd, "@hop", turn.Hop);
                    _Sql.Add(cmd, "@depth", turn.Depth);
                    _Sql.Add(cmd, "@runtoken", turn.RunTokenId);
                    _Sql.Add(cmd, "@captain", turn.CaptainId);
                    _Sql.Add(cmd, "@wait", turn.WaitReason?.ToString());
                    _Sql.Add(cmd, "@detail", turn.WaitDetail);
                    _Sql.Add(cmd, "@reason", turn.EndReason);
                    _Sql.Add(cmd, "@told", turn.ToldByTurnId);
                    _Sql.AddDate(cmd, "@created", turn.CreatedUtc);
                    _Sql.AddDate(cmd, "@started", turn.StartedUtc);
                    _Sql.AddDate(cmd, "@ended", turn.EndedUtc);
                    _Sql.AddDate(cmd, "@updated", turn.LastUpdateUtc);
                }, token), token).ConfigureAwait(false);
            return turn;
        }

        /// <inheritdoc />
        public async Task<Turn?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + Columns + " FROM turns WHERE id=@id;", cmd => _Sql.Add(cmd, "@id", id), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Turn?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            Turn? turn = await ReadAsync(id, token).ConfigureAwait(false);
            return turn != null && String.Equals(turn.TenantId, tenantId, StringComparison.Ordinal) ? turn : null;
        }

        /// <inheritdoc />
        public Task<List<Turn>> EnumerateByStateAsync(TurnStateEnum state, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + Columns + " FROM turns WHERE state=@state ORDER BY created_utc, id " + _Sql.Page(0, limit) + ";", cmd => _Sql.Add(cmd, "@state", state.ToString()), Map, token);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, int>> CountRunningByCaptainAsync(CancellationToken token = default)
        {
            List<KeyValuePair<string, int>> rows = await _Sql.QueryAsync("SELECT captain_id, COUNT(*) FROM turns WHERE state='Running' AND captain_id IS NOT NULL GROUP BY captain_id;", null,
                reader => new KeyValuePair<string, int>(Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, Convert.ToInt32(reader[1], CultureInfo.InvariantCulture)), token).ConfigureAwait(false);
            return new Dictionary<string, int>(rows, StringComparer.Ordinal);
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimAsync(string turnId, string captainId, int ceiling, int maxWakes, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) throw new ArgumentNullException(nameof(turnId));
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            bool claimed = false;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                string? wakeTenant = await WakeTenantAsync(connection, transaction, turnId, token).ConfigureAwait(false);
                if (wakeTenant != null) await WakeRunLimit.LockAsync(_Sql, connection, transaction, wakeTenant, token).ConfigureAwait(false);
                // The same lock order as CaptainSlotStore.ClaimAsync: the login's row, then the captain's.
                await _Sql.ExecuteAsync(connection, transaction, "UPDATE runtime_logins SET max_concurrent_missions=max_concurrent_missions WHERE max_concurrent_missions IS NOT NULL AND id=(SELECT login_id FROM captains WHERE id=@captain);",
                    cmd => _Sql.Add(cmd, "@captain", captainId), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(connection, transaction, "UPDATE captains SET active_mission_count=active_mission_count WHERE id=@captain;", cmd => _Sql.Add(cmd, "@captain", captainId), token).ConfigureAwait(false);
                int changed = await _Sql.ExecuteAsync(connection, transaction,
                    "UPDATE turns SET state='Running', captain_id=@captain, started_utc=@now, last_update_utc=@now, wait_reason=NULL, wait_detail=NULL WHERE id=@id AND state='Queued'"
                    // A turn that was moved to another captain while this claim was prepared is not started on the old one.
                    + " AND (captain_id IS NULL OR captain_id=@captain)"
                    + " AND EXISTS (SELECT 1 FROM captains WHERE captains.id=@captain AND captains.active=" + _Sql.True + " AND captains.current_session_id IS NULL"
                    + " AND (captains.quarantine_until_utc IS NULL OR captains.quarantine_until_utc<=@now)"
                    + " AND captains.active_mission_count + " + RunningOnCaptain + " < CASE WHEN captains.max_concurrency<1 THEN 1 WHEN captains.max_concurrency>@ceiling THEN @ceiling ELSE captains.max_concurrency END)"
                    + " AND NOT EXISTS (SELECT 1 FROM runtime_logins l JOIN captains c ON c.login_id=l.id WHERE c.id=@captain AND l.max_concurrent_missions IS NOT NULL"
                    + " AND l.max_concurrent_missions <= (SELECT COALESCE(SUM(o.active_mission_count),0) FROM captains o WHERE o.login_id=l.id)"
                    + " + (SELECT COUNT(*) FROM turns t JOIN captains o ON o.id=t.captain_id WHERE o.login_id=l.id AND t.state='Running'))"
                    + (wakeTenant == null ? ";" : " AND " + WakeRunLimit.AtWork + " < @max_wakes;"),
                    cmd =>
                    {
                        _Sql.Add(cmd, "@id", turnId);
                        _Sql.Add(cmd, "@captain", captainId);
                        _Sql.Add(cmd, "@ceiling", Math.Clamp(ceiling, 1, 256));
                        if (wakeTenant != null)
                        {
                            _Sql.Add(cmd, "@wake_tenant", wakeTenant);
                            _Sql.Add(cmd, "@max_wakes", Math.Max(1, maxWakes));
                        }
                        _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    }, token).ConfigureAwait(false);
                claimed = changed == 1;
            }, token).ConfigureAwait(false);
            return claimed;
        }

        /// <inheritdoc />
        public async Task<bool> TryReassignAsync(string turnId, string? captainId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) throw new ArgumentNullException(nameof(turnId));
            bool moved = false;
            void Bind(DbCommand cmd)
            {
                _Sql.Add(cmd, "@id", turnId);
                _Sql.Add(cmd, "@captain", String.IsNullOrEmpty(captainId) ? null : captainId);
                _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
            }

            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                moved = await _Sql.ExecuteAsync(connection, transaction, "UPDATE turns SET captain_id=@captain, wait_reason=NULL, wait_detail=NULL, last_update_utc=@now WHERE id=@id AND state='Queued';", Bind, token).ConfigureAwait(false) == 1;
                if (moved) await _Sql.ExecuteAsync(connection, transaction, "UPDATE conversations SET captain_id=@captain, last_update_utc=@now WHERE id=(SELECT conversation_id FROM turns WHERE id=@id);", Bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return moved;
        }

        /// <inheritdoc />
        public async Task<bool> IsOverWakeLimitAsync(string turnId, int maxWakes, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) return false;
            string? tenant = (await _Sql.QueryAsync(_WakeTenant, cmd => _Sql.Add(cmd, "@id", turnId), reader => BlackBoxSqlDialect.ReadString(reader[0]), token).ConfigureAwait(false)).FirstOrDefault();
            if (tenant == null) return false;
            return await _Sql.ScalarLongAsync("SELECT " + WakeRunLimit.AtWork + ";", cmd => _Sql.Add(cmd, "@wake_tenant", tenant), token).ConfigureAwait(false) >= Math.Max(1, maxWakes);
        }

        /// <inheritdoc />
        public Task<bool> TryTransitionAsync(string id, TurnStateEnum from, TurnStateEnum to, string? reason, CancellationToken token = default)
        {
            if (!TurnStateMachine.IsAllowed(from, to)) throw new InvalidOperationException("A turn cannot change from " + from + " to " + to + ".");
            if (to == TurnStateEnum.Running) throw new InvalidOperationException("A turn starts only through TryClaimAsync, which takes a slot of its captain.");
            return UpdateAsync("UPDATE turns SET state=@to, end_reason=COALESCE(@reason, end_reason), ended_utc=@ended, last_update_utc=@now WHERE id=@id AND state=@from;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@from", from.ToString());
                _Sql.Add(cmd, "@to", to.ToString());
                _Sql.Add(cmd, "@reason", reason);
                _Sql.AddDate(cmd, "@ended", DateTime.UtcNow);
                _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
            }, token);
        }

        /// <inheritdoc />
        public Task SetWaitAsync(string id, MissionAssignmentBlockerReasonEnum reason, string? detail, CancellationToken token = default)
        {
            return UpdateAsync("UPDATE turns SET wait_reason=@reason, wait_detail=@detail, last_update_utc=@now WHERE id=@id AND state='Queued';", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@reason", reason.ToString());
                _Sql.Add(cmd, "@detail", detail);
                _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
            }, token);
        }

        /// <inheritdoc />
        public Task SetRunTokenAsync(string id, string runTokenId, CancellationToken token = default)
        {
            return SetAsync(id, "run_token_id", runTokenId, token);
        }

        /// <inheritdoc />
        public Task SetReplyMessageAsync(string id, string messageId, CancellationToken token = default)
        {
            return SetAsync(id, "reply_message_id", messageId, token);
        }

        /// <inheritdoc />
        public Task SetUserAsync(string id, string userId, CancellationToken token = default)
        {
            return SetAsync(id, "user_id", userId, token);
        }

        /// <inheritdoc />
        public Task<List<Turn>> EnumerateUntoldInterruptedAsync(string tenantId, string? employeeId, string? conversationId, int limit, CancellationToken token = default)
        {
            string sql = "SELECT " + Columns + " FROM turns WHERE tenant_id=@tenant AND state='Interrupted' AND started_utc IS NOT NULL AND told_by_turn_id IS NULL AND "
                + (employeeId == null ? "employee_id IS NULL" : "employee_id=@employee") + " AND " + (conversationId == null ? "conversation_id IS NULL" : "conversation_id=@conversation")
                + " ORDER BY created_utc, id " + _Sql.Page(0, limit) + ";";
            return _Sql.QueryAsync(sql, cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                if (employeeId != null) _Sql.Add(cmd, "@employee", employeeId);
                if (conversationId != null) _Sql.Add(cmd, "@conversation", conversationId);
            }, Map, token);
        }

        /// <inheritdoc />
        public Task MarkToldAsync(string id, string toldByTurnId, CancellationToken token = default)
        {
            return SetAsync(id, "told_by_turn_id", toldByTurnId, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteEndedAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                deleted = await _Sql.ExecuteAsync(connection, transaction, "DELETE FROM turns WHERE ended_utc IS NOT NULL AND ended_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(connection, transaction, "DELETE FROM turn_speakers WHERE created_utc < @before AND NOT EXISTS (SELECT 1 FROM turns t WHERE t.id=turn_speakers.turn_id);", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public async Task<Turn?> ReadLatestWithLineageAsync(string tenantId, string conversationId, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT " + Columns + " FROM turns WHERE tenant_id=@tenant AND conversation_id=@conversation AND lineage_id IS NOT NULL ORDER BY created_utc DESC, id DESC " + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@conversation", conversationId);
            }, Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Turn?> ReadStartedByAsync(string tenantId, string conversationId, DateTime atUtc, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT " + Columns + " FROM turns WHERE tenant_id=@tenant AND conversation_id=@conversation AND started_utc IS NOT NULL AND started_utc<=@at ORDER BY started_utc DESC, id DESC " + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@conversation", conversationId);
                _Sql.AddDate(cmd, "@at", atUtc);
            }, Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Turn?> ReadFirstStartedSinceAsync(string tenantId, string conversationId, DateTime sinceUtc, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT " + Columns + " FROM turns WHERE tenant_id=@tenant AND conversation_id=@conversation AND started_utc IS NOT NULL AND started_utc>=@since ORDER BY started_utc, id " + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@conversation", conversationId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<long> CountForRootAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(rootEmployeeId)) throw new ArgumentNullException(nameof(rootEmployeeId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM turns t JOIN lineages l ON l.id=t.lineage_id WHERE l.root_employee_id=@employee AND l.tenant_id=@tenant AND t.created_utc>=@since AND t.kind NOT IN ('Summary','Narration');", cmd =>
            {
                _Sql.Add(cmd, "@employee", rootEmployeeId);
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        /// <inheritdoc />
        public async Task<List<string>> FindOpenLineagesAsync(List<string> lineageIds, CancellationToken token = default)
        {
            if (lineageIds == null) throw new ArgumentNullException(nameof(lineageIds));
            List<string> open = new List<string>();
            foreach (string[] batch in lineageIds.Chunk(200))
            {
                open.AddRange(await _Sql.QueryAsync("SELECT DISTINCT lineage_id FROM turns WHERE state IN ('Queued','Running') AND lineage_id IN (" + String.Join(",", batch.Select((string id, int index) => "@l" + index)) + ");", cmd =>
                {
                    for (int index = 0; index < batch.Length; index++) _Sql.Add(cmd, "@l" + index, batch[index]);
                }, reader => Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, token).ConfigureAwait(false));
            }
            return open;
        }

        private Task<bool> SetAsync(string id, string column, string value, CancellationToken token)
        {
            return UpdateAsync("UPDATE turns SET " + column + "=@value, last_update_utc=@now WHERE id=@id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@value", value);
                _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
            }, token);
        }

        private async Task<bool> UpdateAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (connection, transaction) =>
            {
                changed = await _Sql.ExecuteAsync(connection, transaction, sql, bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        private async Task<string?> WakeTenantAsync(DbConnection connection, DbTransaction transaction, string turnId, CancellationToken token)
        {
            return (await _Sql.QueryAsync(connection, transaction, _WakeTenant, cmd => _Sql.Add(cmd, "@id", turnId), reader => BlackBoxSqlDialect.ReadString(reader[0]), token).ConfigureAwait(false)).FirstOrDefault();
        }

        private Turn Map(DbDataReader reader)
        {
            return new Turn
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]) ?? String.Empty,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], TurnKindEnum.Message),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], TurnStateEnum.Interrupted),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                InboxItemId = BlackBoxSqlDialect.ReadString(reader["inbox_item_id"]),
                ReplyMessageId = BlackBoxSqlDialect.ReadString(reader["reply_message_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Hop = BlackBoxSqlDialect.ReadNullableInt(reader["hop"]) ?? 0,
                Depth = BlackBoxSqlDialect.ReadNullableInt(reader["depth"]) ?? 0,
                RunTokenId = BlackBoxSqlDialect.ReadString(reader["run_token_id"]),
                CaptainId = BlackBoxSqlDialect.ReadString(reader["captain_id"]),
                WaitReason = BlackBoxSqlDialect.ReadNullableEnum<MissionAssignmentBlockerReasonEnum>(reader["wait_reason"]),
                WaitDetail = BlackBoxSqlDialect.ReadString(reader["wait_detail"]),
                EndReason = BlackBoxSqlDialect.ReadString(reader["end_reason"]),
                ToldByTurnId = BlackBoxSqlDialect.ReadString(reader["told_by_turn_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                StartedUtc = _Sql.ReadDate(reader["started_utc"]),
                EndedUtc = _Sql.ReadDate(reader["ended_utc"]),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
