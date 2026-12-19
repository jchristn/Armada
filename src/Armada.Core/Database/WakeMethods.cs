namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Wakes on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class WakeMethods : IWakeMethods
    {
        private const string _Columns = "id, tenant_id, standing_order_id, employee_id, due_utc, source, source_reference, request_note, state, outcome, summary, condition_text, requested_next_utc, attempt, claimed_by, inbox_item_id, turn_id, voyage_id, requested_by_user_id, interval_minutes, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, started_utc, ended_utc, last_update_utc";
        internal static readonly string Open = "state IN ('" + WakeStateEnum.Claimed + "', '" + WakeStateEnum.Running + "')";
        private readonly BlackBoxSqlDialect _Sql;

        internal WakeMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimAsync(Wake wake, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            int inserted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                inserted = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO wakes (" + _Columns + ") VALUES (@id, @tenant, @order, @employee, @due, @source, @source_reference, @request_note, @state, @outcome, @summary, @condition, @requested_next, "
                    + "@attempt, @claimed_by, @inbox, @turn, @voyage, @requested_by, @interval, @revision, @executive, @lineage, @objective, @duty, @trigger, @login, @created, @started, @ended, @updated) "
                    + "ON CONFLICT (standing_order_id, due_utc) DO NOTHING;", cmd => Bind(cmd, wake), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return inserted == 1;
        }

        /// <inheritdoc />
        public async Task<Wake?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), "", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Wake>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, WakeCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            WakeQueries.RestrictToVisibleEmployees(filter, conditions, parameters);
            WakeQueries.Equal(conditions, parameters, "state", criteria?.State?.ToString());
            WakeQueries.Equal(conditions, parameters, "outcome", criteria?.Outcome?.ToString());
            WakeQueries.Equal(conditions, parameters, "source", criteria?.Source?.ToString());
            WakeQueries.Equal(conditions, parameters, "employee_id", criteria?.EmployeeId);
            WakeQueries.Equal(conditions, parameters, "standing_order_id", criteria?.StandingOrderId);
            WakeQueries.Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, WakeQueries.TenantOnly(filter), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM wakes" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Wake> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM wakes" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<Wake>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<Wake>> EnumerateOpenAsync(int limit, CancellationToken token = default)
        {
            // Running wakes first, then the waiting ones of each tenant in turn.
            return QueryAsync(Open, null, " ORDER BY CASE WHEN state = '" + WakeStateEnum.Running + "' THEN 0 ELSE 1 END, ROW_NUMBER() OVER (PARTITION BY tenant_id, state ORDER BY created_utc, id), created_utc, id", limit, token);
        }

        /// <inheritdoc />
        public Task<long> CountRunningAsync(string tenantId, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM wakes w WHERE w.tenant_id = @tenant AND w.state = @running AND NOT EXISTS (SELECT 1 FROM employee_inbox_items i JOIN turns t ON t.id = i.turn_id WHERE i.id = w.inbox_item_id AND t.state = 'Queued' AND t.wait_reason IS NOT NULL);", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@running", WakeStateEnum.Running.ToString());
            }, token);
        }

        /// <inheritdoc />
        public async Task<Wake?> ReadOpenAsync(string standingOrderId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(standingOrderId)) return null;
            return (await QueryAsync("standing_order_id = @order AND " + Open, cmd => _Sql.Add(cmd, "@order", standingOrderId), " ORDER BY created_utc, id", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<long> CountStartedSinceAsync(string employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM wakes WHERE employee_id = @employee AND created_utc >= @since AND (outcome IS NULL OR outcome <> @skipped);", cmd =>
            {
                _Sql.Add(cmd, "@employee", employeeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
                _Sql.Add(cmd, "@skipped", WakeOutcomeEnum.Skipped.ToString());
            }, token);
        }

        /// <inheritdoc />
        public Task<long> CountTenantStartedSinceAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM wakes WHERE tenant_id = @tenant AND created_utc >= @since AND (outcome IS NULL OR outcome <> @skipped);", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
                _Sql.Add(cmd, "@skipped", WakeOutcomeEnum.Skipped.ToString());
            }, token);
        }

        /// <inheritdoc />
        public Task<List<Wake>> EnumerateRecentAsync(string standingOrderId, int limit, CancellationToken token = default)
        {
            return QueryAsync("standing_order_id = @order AND state = @ended", cmd =>
            {
                _Sql.Add(cmd, "@order", standingOrderId);
                _Sql.Add(cmd, "@ended", WakeStateEnum.Ended.ToString());
            }, " ORDER BY created_utc DESC, id DESC", limit, token);
        }

        /// <inheritdoc />
        public async Task<List<Wake>> EnumerateByInboxItemsAsync(List<string> inboxItemIds, CancellationToken token = default)
        {
            List<Wake> found = new List<Wake>();
            if (inboxItemIds == null) return found;
            foreach (string id in inboxItemIds.Where(i => !String.IsNullOrEmpty(i)).Distinct(StringComparer.Ordinal))
                found.AddRange(await QueryAsync("inbox_item_id = @item", cmd => _Sql.Add(cmd, "@item", id), "", 10, token).ConfigureAwait(false));
            return found;
        }

        /// <inheritdoc />
        public async Task<bool> TryUpdateAsync(Wake wake, WakeStateEnum expectedState, int expectedAttempt, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE wakes SET state = @state, outcome = @outcome, summary = @summary, condition_text = @condition, requested_next_utc = @requested_next, attempt = @attempt, "
                    + "claimed_by = @claimed_by, inbox_item_id = @inbox, turn_id = @turn, voyage_id = @voyage, lineage_id = @lineage, login_id = @login, started_utc = @started, ended_utc = @ended, last_update_utc = @updated "
                    + "WHERE id = @id AND state = @expected_state AND attempt = @expected_attempt;", cmd =>
                    {
                        Bind(cmd, wake);
                        _Sql.Add(cmd, "@expected_state", expectedState.ToString());
                        _Sql.Add(cmd, "@expected_attempt", expectedAttempt);
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public async Task<bool> TryStartDispatchAsync(Wake wake, int maxWakes, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await WakeRunLimit.LockAsync(_Sql, conn, tx, wake.TenantId, token).ConfigureAwait(false);
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE wakes SET state = 'Running', lineage_id = @lineage, started_utc = @started, last_update_utc = @started WHERE id = @id AND state = 'Claimed' AND attempt = @attempt AND " + WakeRunLimit.AtWork + " < @max_wakes;", cmd =>
                {
                    _Sql.Add(cmd, "@id", wake.Id);
                    _Sql.Add(cmd, "@attempt", wake.Attempt);
                    _Sql.Add(cmd, "@lineage", wake.LineageId);
                    _Sql.AddDate(cmd, "@started", wake.StartedUtc);
                    _Sql.Add(cmd, "@wake_tenant", wake.TenantId);
                    _Sql.Add(cmd, "@max_wakes", Math.Max(1, maxWakes));
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public async Task<int> DeleteEndedBeforeAsync(DateTime beforeUtc, int keepPerOrder, int limit, CancellationToken token = default)
        {
            // Which wakes are kept is decided here and not row by row after: a page of kept ones would be read again for ever.
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM wakes WHERE id IN (SELECT id FROM (SELECT id, created_utc, ROW_NUMBER() OVER (PARTITION BY standing_order_id ORDER BY created_utc DESC, id DESC) AS place FROM wakes WHERE state = @ended) ranked "
                    + "WHERE place > @keep AND created_utc < @before ORDER BY created_utc, id" + _Sql.Page(0, Math.Max(1, limit)) + ");", cmd =>
                {
                    _Sql.Add(cmd, "@keep", keepPerOrder);
                    _Sql.Add(cmd, "@ended", WakeStateEnum.Ended.ToString());
                    _Sql.AddDate(cmd, "@before", beforeUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private void Bind(DbCommand cmd, Wake wake)
        {
            _Sql.Add(cmd, "@id", wake.Id);
            _Sql.Add(cmd, "@tenant", wake.TenantId);
            _Sql.Add(cmd, "@order", wake.StandingOrderId);
            _Sql.Add(cmd, "@employee", wake.EmployeeId);
            _Sql.AddDate(cmd, "@due", wake.DueUtc);
            _Sql.Add(cmd, "@source", wake.Source.ToString());
            _Sql.Add(cmd, "@source_reference", wake.SourceReference);
            _Sql.Add(cmd, "@request_note", wake.Note);
            _Sql.Add(cmd, "@state", wake.State.ToString());
            _Sql.Add(cmd, "@outcome", wake.Outcome?.ToString());
            _Sql.Add(cmd, "@summary", wake.Summary);
            _Sql.Add(cmd, "@condition", wake.Condition);
            _Sql.AddDate(cmd, "@requested_next", wake.RequestedNextUtc);
            _Sql.Add(cmd, "@attempt", wake.Attempt);
            _Sql.Add(cmd, "@claimed_by", wake.ClaimedBy);
            _Sql.Add(cmd, "@inbox", wake.InboxItemId);
            _Sql.Add(cmd, "@turn", wake.TurnId);
            _Sql.Add(cmd, "@voyage", wake.VoyageId);
            _Sql.Add(cmd, "@requested_by", wake.RequestedByUserId);
            _Sql.Add(cmd, "@interval", wake.IntervalMinutes);
            _Sql.Add(cmd, "@revision", wake.RevisionId);
            _Sql.Add(cmd, "@executive", wake.ExecutiveId);
            _Sql.Add(cmd, "@lineage", wake.LineageId);
            _Sql.Add(cmd, "@objective", wake.ObjectiveId);
            _Sql.Add(cmd, "@duty", wake.Duty?.ToString());
            _Sql.Add(cmd, "@trigger", wake.TriggerKind.ToString());
            _Sql.Add(cmd, "@login", wake.LoginId);
            _Sql.AddDate(cmd, "@created", wake.CreatedUtc);
            _Sql.AddDate(cmd, "@started", wake.StartedUtc);
            _Sql.AddDate(cmd, "@ended", wake.EndedUtc);
            _Sql.AddDate(cmd, "@updated", wake.LastUpdateUtc);
        }

        private Task<List<Wake>> QueryAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM wakes WHERE " + where + orderBy + " " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private Wake Map(DbDataReader reader)
        {
            return new Wake
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? Constants.DefaultTenantId,
                StandingOrderId = BlackBoxSqlDialect.ReadString(reader["standing_order_id"]) ?? String.Empty,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]) ?? String.Empty,
                DueUtc = _Sql.ReadDate(reader["due_utc"]) ?? DateTime.MinValue,
                Source = BlackBoxSqlDialect.ReadEnum(reader["source"], WakeSourceEnum.Schedule),
                SourceReference = BlackBoxSqlDialect.ReadString(reader["source_reference"]),
                Note = BlackBoxSqlDialect.ReadString(reader["request_note"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], WakeStateEnum.Ended),
                Outcome = BlackBoxSqlDialect.ReadNullableEnum<WakeOutcomeEnum>(reader["outcome"]),
                Summary = BlackBoxSqlDialect.ReadString(reader["summary"]),
                Condition = BlackBoxSqlDialect.ReadString(reader["condition_text"]),
                RequestedNextUtc = _Sql.ReadDate(reader["requested_next_utc"]),
                Attempt = BlackBoxSqlDialect.ReadNullableInt(reader["attempt"]) ?? 1,
                ClaimedBy = BlackBoxSqlDialect.ReadString(reader["claimed_by"]),
                InboxItemId = BlackBoxSqlDialect.ReadString(reader["inbox_item_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                RequestedByUserId = BlackBoxSqlDialect.ReadString(reader["requested_by_user_id"]),
                IntervalMinutes = BlackBoxSqlDialect.ReadNullableInt(reader["interval_minutes"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                Duty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["duty"]),
                TriggerKind = BlackBoxSqlDialect.ReadEnum(reader["trigger_kind"], WorkTriggerKindEnum.StandingOrder),
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                StartedUtc = _Sql.ReadDate(reader["started_utc"]),
                EndedUtc = _Sql.ReadDate(reader["ended_utc"]),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
