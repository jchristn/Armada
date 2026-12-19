namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Guard event persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class GuardEventMethods : IGuardEventMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal GuardEventMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<GuardEvent> CreateAsync(GuardEvent guardEvent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(guardEvent);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO guard_events (id, tenant_id, guard, action, lineage_id, root_lineage_id, employee_id, freeze_id, limit_value, used_value, detail, subject, other_employee_id, escalation_id, chain, created_utc, budget_id) "
                + "VALUES (@id, @tenant_id, @guard, @action, @lineage_id, @root_lineage_id, @employee_id, @freeze_id, @limit_value, @used_value, @detail, @subject, @other_employee_id, @escalation_id, @chain, @created_utc, @budget_id);", cmd =>
            {
                _Sql.Add(cmd, "@id", guardEvent.Id);
                _Sql.Add(cmd, "@tenant_id", guardEvent.TenantId);
                _Sql.Add(cmd, "@guard", guardEvent.Guard.ToString());
                _Sql.Add(cmd, "@action", guardEvent.Action.ToString());
                _Sql.Add(cmd, "@lineage_id", guardEvent.LineageId);
                _Sql.Add(cmd, "@root_lineage_id", guardEvent.RootLineageId);
                _Sql.Add(cmd, "@employee_id", guardEvent.EmployeeId);
                _Sql.Add(cmd, "@freeze_id", guardEvent.FreezeId);
                _Sql.Add(cmd, "@limit_value", guardEvent.Limit);
                _Sql.Add(cmd, "@used_value", guardEvent.Used);
                _Sql.Add(cmd, "@detail", guardEvent.Detail);
                _Sql.Add(cmd, "@subject", guardEvent.Subject);
                _Sql.Add(cmd, "@other_employee_id", guardEvent.OtherEmployeeId);
                _Sql.Add(cmd, "@escalation_id", guardEvent.EscalationId);
                _Sql.Add(cmd, "@chain", guardEvent.Chain.Count == 0 ? null : JsonSerializer.Serialize(guardEvent.Chain));
                _Sql.AddDate(cmd, "@created_utc", guardEvent.CreatedUtc);
                _Sql.Add(cmd, "@budget_id", guardEvent.BudgetId);
            }, token), token).ConfigureAwait(false);
            return guardEvent;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<GuardEvent>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, GuardEventCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            Equal(conditions, parameters, "guard", criteria?.Guard?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            Equal(conditions, parameters, "root_lineage_id", criteria?.RootLineageId);
            Equal(conditions, parameters, "employee_id", criteria?.EmployeeId);
            Equal(conditions, parameters, "freeze_id", criteria?.FreezeId);
            if (filter.RestrictToViewer)
            {
                conditions.Add("lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id)");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }
            ScopedEnumerationFilter tenant = new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, tenant, false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM guard_events" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<GuardEvent> page = await _Sql.QueryAsync("SELECT * FROM guard_events" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<GuardEvent>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsSinceAsync(GuardEnum guard, string? employeeId, DateTime sinceUtc, string? subject = null, CancellationToken token = default)
        {
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM guard_events WHERE guard = @guard AND " + (employeeId == null ? "employee_id IS NULL" : "employee_id = @employee_id") + " AND created_utc >= @since" + (subject == null ? "" : " AND subject = @subject") + ";", cmd =>
            {
                _Sql.Add(cmd, "@guard", guard.ToString());
                if (employeeId != null) _Sql.Add(cmd, "@employee_id", employeeId);
                if (subject != null) _Sql.Add(cmd, "@subject", subject);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<List<GuardAct>> ReadActsAsync(string lineageId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            List<GuardAct> acts = new List<GuardAct>();
            acts.AddRange(await _Sql.QueryAsync("SELECT id, title AS name, employee_id, hop, created_utc FROM missions WHERE lineage_id = @lineage_id ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@lineage_id", lineageId), r => ReadAct(r, GuardActKindEnum.Mission), token).ConfigureAwait(false));
            acts.AddRange(await _Sql.QueryAsync("SELECT id, kind AS name, employee_id, hop, created_utc FROM turns WHERE lineage_id = @lineage_id ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@lineage_id", lineageId), r => ReadAct(r, GuardActKindEnum.Turn), token).ConfigureAwait(false));
            return acts.OrderByDescending(a => a.CreatedUtc).Take(limit).OrderBy(a => a.CreatedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
        }

        private static List<GuardAct> ReadChain(string? json)
        {
            return String.IsNullOrEmpty(json) ? new List<GuardAct>() : JsonSerializer.Deserialize<List<GuardAct>>(json) ?? new List<GuardAct>();
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private GuardAct ReadAct(DbDataReader reader, GuardActKindEnum kind)
        {
            return new GuardAct
            {
                Kind = kind, Id = reader["id"].ToString()!, Title = reader["name"].ToString() ?? "", EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                Hop = BlackBoxSqlDialect.ReadNullableInt(reader["hop"]), CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }

        private GuardEvent FromReader(DbDataReader reader)
        {
            return new GuardEvent
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Guard = BlackBoxSqlDialect.ReadEnum(reader["guard"], GuardEnum.LineageWork),
                Action = BlackBoxSqlDialect.ReadEnum(reader["action"], GuardActionEnum.Refuse),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                RootLineageId = BlackBoxSqlDialect.ReadString(reader["root_lineage_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                FreezeId = BlackBoxSqlDialect.ReadString(reader["freeze_id"]),
                Limit = BlackBoxSqlDialect.ReadLong(reader["limit_value"], 0),
                Used = BlackBoxSqlDialect.ReadLong(reader["used_value"], 0),
                Detail = reader["detail"].ToString() ?? "",
                Subject = BlackBoxSqlDialect.ReadString(reader["subject"]),
                OtherEmployeeId = BlackBoxSqlDialect.ReadString(reader["other_employee_id"]),
                EscalationId = BlackBoxSqlDialect.ReadString(reader["escalation_id"]),
                Chain = ReadChain(BlackBoxSqlDialect.ReadString(reader["chain"])),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                BudgetId = BlackBoxSqlDialect.ReadString(reader["budget_id"])
            };
        }
    }
}
