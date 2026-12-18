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
    /// The agent audit on either provider.
    /// </summary>
    internal sealed class AgentActMethods : IAgentActMethods
    {
        #region Private-Members

        private static readonly string[] _Columns = new[]
        {
            "id", "tenant_id", "employee_id", "peer_id", "user_id", "run_token_id", "turn_id", "mission_id", "lineage_id", "tool", "read_only",
            "decision", "authority_item_id", "proposal_id", "result", "error_code", "subject_id", "summary", "duration_ms", "created_utc"
        };

        private static readonly string _Insert = "INSERT INTO " + AgentAuditSchema.Table + " (" + String.Join(", ", _Columns) + ") VALUES (@" + String.Join(", @", _Columns) + ");";

        private static readonly string _Complete = "UPDATE " + AgentAuditSchema.Table + " SET decision = @decision, authority_item_id = @authority_item_id, proposal_id = @proposal_id, "
            + "result = @result, error_code = @error_code, subject_id = @subject_id, duration_ms = @duration_ms WHERE id = @id AND result = 'Started';";

        private readonly BlackBoxSqlDialect _Sql;

        #endregion

        #region Constructors-and-Factories

        internal AgentActMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task CreateAsync(IReadOnlyList<AgentAct> acts, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(acts);
            if (acts.Count == 0) return;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (AgentAct act in acts) await _Sql.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, act), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> CompleteAsync(AgentAct act, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(act);
            int rows = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                rows = await _Sql.ExecuteAsync(conn, tx, _Complete, cmd =>
                {
                    _Sql.Add(cmd, "@id", act.Id);
                    BindOutcome(cmd, act);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return rows > 0;
        }

        /// <inheritdoc />
        public async Task<AgentAct?> ReadAsync(string id, AgentActScopeFilter scope, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            ArgumentNullException.ThrowIfNull(scope);
            List<string> conditions = new List<string> { "id = @id" };
            List<QueryParameter> parameters = new List<QueryParameter> { new QueryParameter("@id", id) };
            AddScope(conditions, parameters, scope);
            List<AgentAct> rows = await _Sql.QueryAsync("SELECT * FROM " + AgentAuditSchema.Table + " WHERE " + String.Join(" AND ", conditions) + ";",
                cmd => Bind(cmd, parameters), FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<AgentAct>> EnumerateAsync(AgentActQuery query, AgentActScopeFilter scope, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(scope);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            AddScope(conditions, parameters, scope);
            AddEqual(conditions, parameters, "employee_id", query.EmployeeId);
            AddEqual(conditions, parameters, "user_id", query.UserId);
            AddEqual(conditions, parameters, "turn_id", query.TurnId);
            AddEqual(conditions, parameters, "mission_id", query.MissionId);
            AddEqual(conditions, parameters, "lineage_id", query.LineageId);
            AddEqual(conditions, parameters, "tool", query.Tool);
            AddEqual(conditions, parameters, "decision", query.Decision?.ToString());
            AddEqual(conditions, parameters, "result", query.Result?.ToString());
            if (!query.IncludeReads) conditions.Add("read_only = 0");
            AddTime(conditions, parameters, "created_utc > @created_after", "@created_after", query.CreatedAfter);
            AddTime(conditions, parameters, "created_utc < @created_before", "@created_before", query.CreatedBefore);

            string where = conditions.Count == 0 ? String.Empty : " WHERE " + String.Join(" AND ", conditions);
            string binding = Binding(query, scope);
            bool ascending = query.Order == EnumerationOrderEnum.CreatedAscending;
            KeysetPage page = new KeysetPage("agent_audit", query, binding, "created_utc", ascending);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + AgentAuditSchema.Table + where + ";", cmd => Bind(cmd, parameters), token).ConfigureAwait(false);
            List<AgentAct> rows = await _Sql.QueryAsync("SELECT * FROM " + AgentAuditSchema.Table + page.Where(where) + page.Tail + ";", cmd =>
            {
                Bind(cmd, parameters);
                Bind(cmd, page.Parameters);
            }, FromReader, token).ConfigureAwait(false);
            return page.Result(rows, total, act => act.CreatedUtc, act => act.Id);
        }

        /// <inheritdoc />
        public async Task<List<AgentAct>> EnumerateMadeByRunAsync(string? turnId, string? missionId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId) == String.IsNullOrEmpty(missionId)) throw new ArgumentException("Give a turn or a mission, and not both.");
            string column = String.IsNullOrEmpty(turnId) ? "mission_id" : "turn_id";
            return await _Sql.QueryAsync("SELECT * FROM " + AgentAuditSchema.Table + " WHERE " + column + " = @run AND read_only = 0 AND result <> 'NotPerformed' ORDER BY created_utc, id"
                + _Sql.Page(0, Math.Clamp(limit, 1, 1000)) + ";", cmd => _Sql.Add(cmd, "@run", String.IsNullOrEmpty(turnId) ? missionId : turnId), FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, DateTime>> ReadLastUsesAsync(string tenantId, string employeeId, IReadOnlyCollection<string> itemIds, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            ArgumentNullException.ThrowIfNull(itemIds);
            Dictionary<string, DateTime> uses = new Dictionary<string, DateTime>(StringComparer.Ordinal);
            List<string> ids = itemIds.Where(id => !String.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToList();
            if (ids.Count == 0) return uses;
            string names = String.Join(", ", ids.Select((id, index) => "@item_" + index));
            // An act that waited for an approval or was refused did not use the item.
            List<KeyValuePair<string, DateTime?>> rows = await _Sql.QueryAsync("SELECT authority_item_id, MAX(created_utc) AS last_used FROM " + AgentAuditSchema.Table
                + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id AND decision = 'Allowed' AND result <> 'NotPerformed' AND authority_item_id IN (" + names + ") GROUP BY authority_item_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                for (int i = 0; i < ids.Count; i++) _Sql.Add(cmd, "@item_" + i, ids[i]);
            }, reader => new KeyValuePair<string, DateTime?>(BlackBoxSqlDialect.ReadString(reader["authority_item_id"]) ?? String.Empty, _Sql.ReadDate(reader["last_used"])), token).ConfigureAwait(false);
            foreach (KeyValuePair<string, DateTime?> row in rows)
                if (row.Value.HasValue) uses[row.Key] = row.Value.Value;
            return uses;
        }

        /// <inheritdoc />
        public async Task<int> DeleteBeforeAsync(DateTime cutoffUtc, int limit, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + AgentAuditSchema.Table + " WHERE id IN (SELECT id FROM " + AgentAuditSchema.Table
                    + " WHERE created_utc < @cutoff ORDER BY created_utc, id" + _Sql.Page(0, Math.Max(1, limit)) + ");", cmd => _Sql.AddDate(cmd, "@cutoff", cutoffUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        #endregion

        #region Private-Methods

        private static string Binding(AgentActQuery query, AgentActScopeFilter scope)
        {
            return String.Join("|", new[]
            {
                query.EmployeeId, query.UserId, query.TurnId, query.MissionId, query.LineageId, query.Tool, query.Decision?.ToString(), query.Result?.ToString(),
                query.IncludeReads.ToString(), query.CreatedAfter?.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture),
                query.CreatedBefore?.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture), query.Order.ToString(), scope.TenantId, scope.UserId,
                scope.EmployeeIds == null ? null : "only"
            });
        }

        private static void AddScope(List<string> conditions, List<QueryParameter> parameters, AgentActScopeFilter scope)
        {
            if (scope.TenantId != null)
            {
                conditions.Add("tenant_id = @scope_tenant_id");
                parameters.Add(new QueryParameter("@scope_tenant_id", scope.TenantId));
            }

            if (scope.UserId != null)
            {
                conditions.Add("user_id = @scope_user_id");
                parameters.Add(new QueryParameter("@scope_user_id", scope.UserId));
            }

            if (scope.EmployeeIds == null) return;
            if (scope.EmployeeIds.Count == 0)
            {
                conditions.Add("1 = 0");
                return;
            }

            List<string> names = new List<string>();
            foreach (string id in scope.EmployeeIds)
            {
                string name = "@scope_employee_" + names.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                names.Add(name);
                parameters.Add(new QueryParameter(name, id));
            }

            conditions.Add("employee_id IN (" + String.Join(", ", names) + ")");
        }

        private static void AddEqual(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (String.IsNullOrEmpty(value)) return;
            conditions.Add(column + " = @" + column);
            parameters.Add(new QueryParameter("@" + column, value));
        }

        private static void AddTime(List<string> conditions, List<QueryParameter> parameters, string condition, string name, DateTime? value)
        {
            if (!value.HasValue) return;
            conditions.Add(condition);
            parameters.Add(new QueryParameter(name, UtcClock.ToUtc(value.Value)));
        }

        private void Bind(DbCommand cmd, IEnumerable<QueryParameter> parameters)
        {
            foreach (QueryParameter parameter in parameters)
            {
                if (parameter.Value is DateTime time) _Sql.AddDate(cmd, parameter.Name, time);
                else _Sql.Add(cmd, parameter.Name, parameter.Value);
            }
        }

        private void Bind(DbCommand cmd, AgentAct act)
        {
            _Sql.Add(cmd, "@id", act.Id);
            _Sql.Add(cmd, "@tenant_id", act.TenantId);
            _Sql.Add(cmd, "@employee_id", act.EmployeeId);
            _Sql.Add(cmd, "@peer_id", act.PeerId);
            _Sql.Add(cmd, "@user_id", act.UserId);
            _Sql.Add(cmd, "@run_token_id", act.RunTokenId);
            _Sql.Add(cmd, "@turn_id", act.TurnId);
            _Sql.Add(cmd, "@mission_id", act.MissionId);
            _Sql.Add(cmd, "@lineage_id", act.LineageId);
            _Sql.Add(cmd, "@tool", act.Tool);
            _Sql.Add(cmd, "@read_only", act.ReadOnly ? 1 : 0);
            _Sql.Add(cmd, "@summary", act.Summary);
            _Sql.AddDate(cmd, "@created_utc", act.CreatedUtc);
            BindOutcome(cmd, act);
        }

        private void BindOutcome(DbCommand cmd, AgentAct act)
        {
            _Sql.Add(cmd, "@decision", act.Decision.ToString());
            _Sql.Add(cmd, "@authority_item_id", act.AuthorityItemId);
            _Sql.Add(cmd, "@proposal_id", act.ProposalId);
            _Sql.Add(cmd, "@result", act.Result.ToString());
            _Sql.Add(cmd, "@error_code", act.ErrorCode);
            _Sql.Add(cmd, "@subject_id", act.SubjectId);
            _Sql.Add(cmd, "@duration_ms", act.DurationMs);
        }

        private AgentAct FromReader(DbDataReader reader)
        {
            object duration = reader["duration_ms"];
            return new AgentAct
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                PeerId = BlackBoxSqlDialect.ReadString(reader["peer_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                RunTokenId = BlackBoxSqlDialect.ReadString(reader["run_token_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Tool = BlackBoxSqlDialect.ReadString(reader["tool"]) ?? String.Empty,
                ReadOnly = BlackBoxSqlDialect.ReadBool(reader["read_only"], false),
                Decision = BlackBoxSqlDialect.ReadEnum(reader["decision"], AgentActDecisionEnum.Refused),
                AuthorityItemId = BlackBoxSqlDialect.ReadString(reader["authority_item_id"]),
                ProposalId = BlackBoxSqlDialect.ReadString(reader["proposal_id"]),
                Result = BlackBoxSqlDialect.ReadEnum(reader["result"], AgentActResultEnum.Started),
                ErrorCode = BlackBoxSqlDialect.ReadString(reader["error_code"]),
                SubjectId = BlackBoxSqlDialect.ReadString(reader["subject_id"]),
                Summary = BlackBoxSqlDialect.ReadString(reader["summary"]),
                DurationMs = duration == DBNull.Value ? null : BlackBoxSqlDialect.ReadLong(duration, 0),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UnixEpoch
            };
        }

        #endregion
    }
}
