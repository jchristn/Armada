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
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO guard_events (id, tenant_id, guard, action, lineage_id, root_lineage_id, employee_id, freeze_id, limit_value, used_value, detail, created_utc) "
                + "VALUES (@id, @tenant_id, @guard, @action, @lineage_id, @root_lineage_id, @employee_id, @freeze_id, @limit_value, @used_value, @detail, @created_utc);", cmd =>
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
                _Sql.AddDate(cmd, "@created_utc", guardEvent.CreatedUtc);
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
        public async Task<bool> ExistsSinceAsync(GuardEnum guard, string? employeeId, DateTime sinceUtc, CancellationToken token = default)
        {
            return await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM guard_events WHERE guard = @guard AND employee_id = @employee_id AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@guard", guard.ToString());
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token).ConfigureAwait(false) > 0;
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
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
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
