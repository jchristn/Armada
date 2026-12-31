namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Standing orders on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class StandingOrderMethods : IStandingOrderMethods
    {
        private const string _Columns = "id, tenant_id, employee_id, title, objective, healthy, may_do, escalate_to, schedule, min_interval_minutes, max_interval_minutes, cron_expression, time_zone, action, vessel_id, pipeline, instructions, catch_up, state, revision, origin, requested_by_user_id, created_by_employee_id, current_interval_minutes, next_due_utc, last_wake_utc, last_outcome, last_wake_id, consecutive_failures, held_by_wake_id, held_condition, held_item_id, paused_reason, conversation_id, created_utc, last_update_utc, work_employee_id, work_duty";
        private const string _EmployeeName = ", (SELECT e.name FROM employees e WHERE e.id = standing_orders.employee_id) AS employee_name";
        private const string _Values = "@id, @tenant, @employee, @title, @objective, @healthy, @may_do, @escalate_to, @schedule, @min_interval, @max_interval, @cron, @time_zone, @action, @vessel, @pipeline, @instructions, @catch_up, @state, @revision, @origin, @requested_by, @created_by_employee, @current_interval, @next_due, @last_wake, @last_outcome, @last_wake_id, @failures, @held_by, @held_condition, @held_item, @paused_reason, @conversation, @created, @updated, @work_employee, @work_duty";
        private static readonly string _Scheduled = "state IN ('" + StandingOrderStateEnum.Active + "', '" + StandingOrderStateEnum.Frozen + "')";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        private readonly BlackBoxSqlDialect _Sql;

        internal StandingOrderMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<StandingOrder> CreateAsync(StandingOrder order, StandingOrderRevision revision, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(revision);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO standing_orders (" + _Columns + ") VALUES (" + _Values + ");", cmd => Bind(cmd, order), token).ConfigureAwait(false);
                await InsertRevisionAsync(conn, tx, revision, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return order;
        }

        /// <inheritdoc />
        public async Task<StandingOrder?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), "", 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<StandingOrder>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, StandingOrderCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            WakeQueries.RestrictToVisibleEmployees(filter, conditions, parameters);
            WakeQueries.Equal(conditions, parameters, "state", criteria?.State?.ToString());
            WakeQueries.Equal(conditions, parameters, "employee_id", criteria?.EmployeeId);
            WakeQueries.Equal(conditions, parameters, "action", criteria?.Action?.ToString());
            if (criteria?.HeldOnly == true) conditions.Add("held_by_wake_id IS NOT NULL");
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, WakeQueries.TenantOnly(filter), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM standing_orders" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<StandingOrder> page = total <= query.Offset ? new List<StandingOrder>() : await _Sql.QueryAsync("SELECT " + _Columns + _EmployeeName + " FROM standing_orders" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<StandingOrder>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<StandingOrder>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default)
        {
            // The oldest of every tenant, then the second oldest of every tenant, so a tenant with many due orders never keeps
            // another's from the page. An order whose wake is still open has nothing to claim.
            return QueryAsync(_Scheduled + " AND next_due_utc IS NOT NULL AND next_due_utc <= @now AND NOT EXISTS (SELECT 1 FROM wakes w WHERE w.standing_order_id = standing_orders.id AND w." + WakeMethods.Open + ")",
                cmd => _Sql.AddDate(cmd, "@now", nowUtc), " ORDER BY ROW_NUMBER() OVER (PARTITION BY tenant_id ORDER BY next_due_utc, id), next_due_utc, id", limit, token);
        }

        /// <inheritdoc />
        public async Task<DateTime?> ReadNextDueAsync(CancellationToken token = default)
        {
            List<DateTime?> found = await _Sql.QueryAsync("SELECT next_due_utc FROM standing_orders WHERE " + _Scheduled + " AND next_due_utc IS NOT NULL ORDER BY next_due_utc, id " + _Sql.Page(0, 1) + ";",
                null, reader => _Sql.ReadDate(reader["next_due_utc"]), token).ConfigureAwait(false);
            return found.FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<StandingOrder>> EnumerateHeldAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync("held_by_wake_id IS NOT NULL", null, " ORDER BY last_update_utc, id", limit, token);
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAsync(StandingOrder order, int expectedRevision, StandingOrderRevision? revision, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE standing_orders SET title = @title, objective = @objective, healthy = @healthy, may_do = @may_do, escalate_to = @escalate_to, schedule = @schedule, "
                    + "min_interval_minutes = @min_interval, max_interval_minutes = @max_interval, cron_expression = @cron, time_zone = @time_zone, action = @action, vessel_id = @vessel, pipeline = @pipeline, work_employee_id = @work_employee, work_duty = @work_duty, "
                    + "instructions = @instructions, catch_up = @catch_up, state = @state, revision = @revision, current_interval_minutes = @current_interval, next_due_utc = @next_due, last_wake_utc = @last_wake, "
                    + "last_outcome = @last_outcome, last_wake_id = @last_wake_id, consecutive_failures = @failures, held_by_wake_id = @held_by, held_condition = @held_condition, held_item_id = @held_item, paused_reason = @paused_reason, "
                    + "last_update_utc = @updated WHERE id = @id AND revision = @expected;", cmd =>
                    {
                        Bind(cmd, order);
                        _Sql.Add(cmd, "@expected", expectedRevision);
                    }, token).ConfigureAwait(false);
                if (changed == 1 && revision != null) await InsertRevisionAsync(conn, tx, revision, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<StandingOrderRevision>> EnumerateRevisionsAsync(string standingOrderId, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            query.BindTo(standingOrderId);
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM standing_order_revisions WHERE standing_order_id = @order;", cmd => _Sql.Add(cmd, "@order", standingOrderId), token).ConfigureAwait(false);
            List<StandingOrderRevision> page = await _Sql.QueryAsync("SELECT standing_order_id, revision_number, tenant_id, origin, user_id, employee_id, change_text, reason, state, definition_json, created_utc FROM standing_order_revisions "
                + "WHERE standing_order_id = @order ORDER BY revision_number " + direction + _Sql.Page(query.Offset, query.Limit) + ";", cmd => _Sql.Add(cmd, "@order", standingOrderId), MapRevision, token).ConfigureAwait(false);
            return EnumerationResult<StandingOrderRevision>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<StandingOrder>> EnumerateInForceAsync(string? afterId, int limit, CancellationToken token = default)
        {
            return QueryAsync("state <> @draft AND id > @after", cmd =>
            {
                _Sql.Add(cmd, "@draft", StandingOrderStateEnum.Draft.ToString());
                _Sql.Add(cmd, "@after", afterId ?? "");
            }, " ORDER BY id", limit, token);
        }

        /// <inheritdoc />
        public Task<long> CountInForceAsync(string tenantId, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM standing_orders WHERE tenant_id = @tenant AND state <> @draft;", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@draft", StandingOrderStateEnum.Draft.ToString());
            }, token);
        }

        /// <inheritdoc />
        public Task<long> CountRetunesSinceAsync(string tenantId, string employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM standing_order_revisions WHERE tenant_id = @tenant AND employee_id = @employee AND origin = @origin AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@employee", employeeId);
                _Sql.Add(cmd, "@origin", StandingOrderOriginEnum.Manager.ToString());
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        private Task InsertRevisionAsync(DbConnection conn, DbTransaction tx, StandingOrderRevision revision, CancellationToken token)
        {
            return _Sql.ExecuteAsync(conn, tx, "INSERT INTO standing_order_revisions (standing_order_id, revision_number, tenant_id, origin, user_id, employee_id, change_text, reason, state, definition_json, created_utc) "
                + "VALUES (@order, @number, @tenant, @origin, @user, @employee, @change, @reason, @state, @definition, @created);", cmd =>
                {
                    _Sql.Add(cmd, "@order", revision.StandingOrderId);
                    _Sql.Add(cmd, "@number", revision.Number);
                    _Sql.Add(cmd, "@tenant", revision.TenantId);
                    _Sql.Add(cmd, "@origin", revision.Origin.ToString());
                    _Sql.Add(cmd, "@user", revision.UserId);
                    _Sql.Add(cmd, "@employee", revision.EmployeeId);
                    _Sql.Add(cmd, "@change", revision.Change);
                    _Sql.Add(cmd, "@reason", revision.Reason);
                    _Sql.Add(cmd, "@state", revision.State.ToString());
                    _Sql.Add(cmd, "@definition", JsonSerializer.Serialize(revision.Definition, _Json));
                    _Sql.AddDate(cmd, "@created", revision.CreatedUtc);
                }, token);
        }

        private void Bind(DbCommand cmd, StandingOrder order)
        {
            StandingOrderDefinition d = order.Definition;
            _Sql.Add(cmd, "@id", order.Id);
            _Sql.Add(cmd, "@tenant", order.TenantId);
            _Sql.Add(cmd, "@employee", order.EmployeeId);
            _Sql.Add(cmd, "@title", d.Title);
            _Sql.Add(cmd, "@objective", d.Objective);
            _Sql.Add(cmd, "@healthy", d.Healthy);
            _Sql.Add(cmd, "@may_do", d.MayDo);
            _Sql.Add(cmd, "@escalate_to", d.EscalateTo);
            _Sql.Add(cmd, "@schedule", d.Schedule.ToString());
            _Sql.Add(cmd, "@min_interval", d.MinIntervalMinutes);
            _Sql.Add(cmd, "@max_interval", d.MaxIntervalMinutes);
            _Sql.Add(cmd, "@cron", d.CronExpression);
            _Sql.Add(cmd, "@time_zone", d.TimeZone);
            _Sql.Add(cmd, "@action", d.Action.ToString());
            _Sql.Add(cmd, "@vessel", d.VesselId);
            _Sql.Add(cmd, "@pipeline", d.Pipeline);
            _Sql.Add(cmd, "@work_employee", d.WorkEmployeeId);
            _Sql.Add(cmd, "@work_duty", d.WorkDuty?.ToString());
            _Sql.Add(cmd, "@instructions", d.Instructions);
            _Sql.Add(cmd, "@catch_up", d.CatchUp.ToString());
            _Sql.Add(cmd, "@state", order.State.ToString());
            _Sql.Add(cmd, "@revision", order.Revision);
            _Sql.Add(cmd, "@origin", order.Origin.ToString());
            _Sql.Add(cmd, "@requested_by", order.RequestedByUserId);
            _Sql.Add(cmd, "@created_by_employee", order.CreatedByEmployeeId);
            _Sql.Add(cmd, "@current_interval", order.CurrentIntervalMinutes);
            _Sql.AddDate(cmd, "@next_due", order.NextDueUtc);
            _Sql.AddDate(cmd, "@last_wake", order.LastWakeUtc);
            _Sql.Add(cmd, "@last_outcome", order.LastOutcome?.ToString());
            _Sql.Add(cmd, "@last_wake_id", order.LastWakeId);
            _Sql.Add(cmd, "@failures", order.ConsecutiveFailures);
            _Sql.Add(cmd, "@held_by", order.HeldByWakeId);
            _Sql.Add(cmd, "@held_condition", order.HeldCondition);
            _Sql.Add(cmd, "@held_item", order.HeldItemId);
            _Sql.Add(cmd, "@paused_reason", order.PausedReason);
            _Sql.Add(cmd, "@conversation", order.ConversationId);
            _Sql.AddDate(cmd, "@created", order.CreatedUtc);
            _Sql.AddDate(cmd, "@updated", order.LastUpdateUtc);
        }

        private Task<List<StandingOrder>> QueryAsync(string where, Action<DbCommand>? bind, string orderBy, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + _EmployeeName + " FROM standing_orders WHERE " + where + orderBy + " " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        private StandingOrder Map(DbDataReader reader)
        {
            return new StandingOrder
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? Constants.DefaultTenantId,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]) ?? String.Empty,
                EmployeeName = BlackBoxSqlDialect.ReadString(reader["employee_name"]),
                Definition = new StandingOrderDefinition
                {
                    Title = BlackBoxSqlDialect.ReadString(reader["title"]) ?? String.Empty,
                    Objective = BlackBoxSqlDialect.ReadString(reader["objective"]) ?? String.Empty,
                    Healthy = BlackBoxSqlDialect.ReadString(reader["healthy"]),
                    MayDo = BlackBoxSqlDialect.ReadString(reader["may_do"]),
                    EscalateTo = BlackBoxSqlDialect.ReadString(reader["escalate_to"]),
                    Schedule = BlackBoxSqlDialect.ReadEnum(reader["schedule"], StandingOrderScheduleEnum.Interval),
                    MinIntervalMinutes = BlackBoxSqlDialect.ReadNullableInt(reader["min_interval_minutes"]),
                    MaxIntervalMinutes = BlackBoxSqlDialect.ReadNullableInt(reader["max_interval_minutes"]),
                    CronExpression = BlackBoxSqlDialect.ReadString(reader["cron_expression"]),
                    TimeZone = BlackBoxSqlDialect.ReadString(reader["time_zone"]),
                    Action = BlackBoxSqlDialect.ReadEnum(reader["action"], StandingOrderActionEnum.Wake),
                    VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                    Pipeline = BlackBoxSqlDialect.ReadString(reader["pipeline"]),
                    WorkEmployeeId = BlackBoxSqlDialect.ReadString(reader["work_employee_id"]),
                    WorkDuty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["work_duty"]),
                    Instructions = BlackBoxSqlDialect.ReadString(reader["instructions"]),
                    CatchUp = BlackBoxSqlDialect.ReadEnum(reader["catch_up"], WakeCatchUpEnum.Skip)
                },
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], StandingOrderStateEnum.Paused),
                Revision = BlackBoxSqlDialect.ReadNullableInt(reader["revision"]) ?? 1,
                Origin = BlackBoxSqlDialect.ReadEnum(reader["origin"], StandingOrderOriginEnum.Person),
                RequestedByUserId = BlackBoxSqlDialect.ReadString(reader["requested_by_user_id"]),
                CreatedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["created_by_employee_id"]),
                CurrentIntervalMinutes = BlackBoxSqlDialect.ReadNullableInt(reader["current_interval_minutes"]) ?? 15,
                NextDueUtc = _Sql.ReadDate(reader["next_due_utc"]),
                LastWakeUtc = _Sql.ReadDate(reader["last_wake_utc"]),
                LastOutcome = BlackBoxSqlDialect.ReadNullableEnum<WakeOutcomeEnum>(reader["last_outcome"]),
                LastWakeId = BlackBoxSqlDialect.ReadString(reader["last_wake_id"]),
                ConsecutiveFailures = BlackBoxSqlDialect.ReadNullableInt(reader["consecutive_failures"]) ?? 0,
                HeldByWakeId = BlackBoxSqlDialect.ReadString(reader["held_by_wake_id"]),
                HeldCondition = BlackBoxSqlDialect.ReadString(reader["held_condition"]),
                HeldItemId = BlackBoxSqlDialect.ReadString(reader["held_item_id"]),
                PausedReason = BlackBoxSqlDialect.ReadString(reader["paused_reason"]),
                ConversationId = BlackBoxSqlDialect.ReadString(reader["conversation_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }

        private StandingOrderRevision MapRevision(DbDataReader reader)
        {
            string? json = BlackBoxSqlDialect.ReadString(reader["definition_json"]);
            StandingOrderDefinition? definition = null;
            try
            {
                definition = String.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<StandingOrderDefinition>(json, _Json);
            }
            catch (JsonException)
            {
                definition = null;
            }

            return new StandingOrderRevision
            {
                StandingOrderId = BlackBoxSqlDialect.ReadString(reader["standing_order_id"]) ?? String.Empty,
                Number = BlackBoxSqlDialect.ReadNullableInt(reader["revision_number"]) ?? 1,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? Constants.DefaultTenantId,
                Origin = BlackBoxSqlDialect.ReadEnum(reader["origin"], StandingOrderOriginEnum.Person),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                Change = BlackBoxSqlDialect.ReadString(reader["change_text"]) ?? String.Empty,
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], StandingOrderStateEnum.Draft),
                Definition = definition ?? new StandingOrderDefinition(),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
