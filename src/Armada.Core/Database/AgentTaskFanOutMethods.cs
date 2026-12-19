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
    /// Fan-outs of agent tasks on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class AgentTaskFanOutMethods : IAgentTaskFanOutMethods
    {
        private const string _Columns = "id, tenant_id, caller_employee_id, caller_user_id, caller_conversation_id, lineage_id, kind, title, join_policy, required, branches, deadline_utc, state, result_text, created_utc, last_update_utc, completed_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal AgentTaskFanOutMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<AgentTaskFanOut> CreateAsync(AgentTaskFanOut fanOut, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(fanOut);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO agent_task_fan_outs (" + _Columns + ") VALUES (@id, @tenant, @caller_employee, @caller_user, @caller_conversation, @lineage, @kind, @title, @join, @required, @branches, @deadline, @state, @result, @created, @updated, @completed);", cmd =>
                {
                    _Sql.Add(cmd, "@id", fanOut.Id);
                    _Sql.Add(cmd, "@tenant", fanOut.TenantId);
                    _Sql.Add(cmd, "@caller_employee", fanOut.CallerEmployeeId);
                    _Sql.Add(cmd, "@caller_user", fanOut.CallerUserId);
                    _Sql.Add(cmd, "@caller_conversation", fanOut.CallerConversationId);
                    _Sql.Add(cmd, "@lineage", fanOut.LineageId);
                    _Sql.Add(cmd, "@kind", fanOut.Kind.ToString());
                    _Sql.Add(cmd, "@title", fanOut.Title);
                    _Sql.Add(cmd, "@join", fanOut.Join.ToString());
                    _Sql.Add(cmd, "@required", fanOut.Required);
                    _Sql.Add(cmd, "@branches", fanOut.Branches);
                    _Sql.AddDate(cmd, "@deadline", fanOut.DeadlineUtc);
                    _Sql.Add(cmd, "@state", fanOut.State.ToString());
                    _Sql.Add(cmd, "@result", fanOut.ResultText);
                    _Sql.AddDate(cmd, "@created", fanOut.CreatedUtc);
                    _Sql.AddDate(cmd, "@updated", fanOut.LastUpdateUtc);
                    _Sql.AddDate(cmd, "@completed", fanOut.CompletedUtc);
                }, token), token).ConfigureAwait(false);
            return fanOut;
        }

        /// <inheritdoc />
        public async Task<AgentTaskFanOut?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM agent_task_fan_outs WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<bool> TryCloseAsync(AgentTaskFanOut fanOut, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(fanOut);
            if (fanOut.State == FanOutStateEnum.Open) throw new ArgumentException("A fan-out closes as Met, Failed or TimedOut.", nameof(fanOut));
            fanOut.LastUpdateUtc = DateTime.UtcNow;
            fanOut.CompletedUtc ??= fanOut.LastUpdateUtc;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE agent_task_fan_outs SET state = @state, result_text = @result, completed_utc = @completed, last_update_utc = @now WHERE id = @id AND state = @open;", cmd =>
                {
                    _Sql.Add(cmd, "@id", fanOut.Id);
                    _Sql.Add(cmd, "@state", fanOut.State.ToString());
                    _Sql.Add(cmd, "@result", fanOut.ResultText);
                    _Sql.AddDate(cmd, "@completed", fanOut.CompletedUtc);
                    _Sql.AddDate(cmd, "@now", fanOut.LastUpdateUtc);
                    _Sql.Add(cmd, "@open", FanOutStateEnum.Open.ToString());
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task<List<AgentTaskFanOut>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM agent_task_fan_outs WHERE state = @open AND deadline_utc <= @now ORDER BY deadline_utc, id " + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@open", FanOutStateEnum.Open.ToString());
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, Map, token);
        }

        private AgentTaskFanOut Map(DbDataReader reader)
        {
            return new AgentTaskFanOut
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                CallerEmployeeId = BlackBoxSqlDialect.ReadString(reader["caller_employee_id"]),
                CallerUserId = BlackBoxSqlDialect.ReadString(reader["caller_user_id"]),
                CallerConversationId = BlackBoxSqlDialect.ReadString(reader["caller_conversation_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], AgentTaskKindEnum.Question),
                Title = BlackBoxSqlDialect.ReadString(reader["title"]) ?? String.Empty,
                Join = BlackBoxSqlDialect.ReadEnum(reader["join_policy"], JoinPolicyEnum.All),
                Required = BlackBoxSqlDialect.ReadNullableInt(reader["required"]) ?? 1,
                Branches = BlackBoxSqlDialect.ReadNullableInt(reader["branches"]) ?? 0,
                DeadlineUtc = _Sql.ReadDate(reader["deadline_utc"]) ?? DateTime.MinValue,
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], FanOutStateEnum.Failed),
                ResultText = BlackBoxSqlDialect.ReadString(reader["result_text"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }
    }
}
