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
    using Armada.Core.Services.Remote;

    /// <summary>
    /// The agents of remote employees and the remote side of agent tasks, the same SQL for both providers.
    /// </summary>
    internal sealed class RemoteAgentMethods : IRemoteAgentMethods
    {
        private const string _Table = RemoteEmployeesSchema.Table;
        private const string _Tasks = AgentTasksSchema.TasksTable;
        private const string _Columns = "employee_id, tenant_id, protocol, endpoint, mcp_tool, credential_secret_id, state, card_json, card_etag, card_signed, card_verified, card_note, "
            + "pending_card_json, pending_card_verified, card_fetched_utc, card_refresh_utc, announced_by_peer_id, announcement_expires_utc, accepted_utc, last_error, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal RemoteAgentMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<RemoteAgent> CreateAsync(RemoteAgent agent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(agent);
            string values = String.Join(", ", _Columns.Split(", ").Select(c => "@" + c));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (" + values + ");",
                cmd => Bind(cmd, agent), token), token).ConfigureAwait(false);
            return agent;
        }

        /// <inheritdoc />
        public async Task<RemoteAgent?> ReadAsync(string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE employee_id = @id;", cmd => _Sql.Add(cmd, "@id", employeeId), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<RemoteAgent?> ReadAnnouncedAsync(string peerId, string endpoint, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(peerId)) throw new ArgumentNullException(nameof(peerId));
            if (String.IsNullOrEmpty(endpoint)) throw new ArgumentNullException(nameof(endpoint));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE announced_by_peer_id = @peer AND endpoint = @endpoint ORDER BY created_utc;", cmd =>
            {
                _Sql.Add(cmd, "@peer", peerId);
                _Sql.Add(cmd, "@endpoint", endpoint);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<int> CountDraftsAsync(string peerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(peerId)) throw new ArgumentNullException(nameof(peerId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " a JOIN employees e ON e.id = a.employee_id WHERE a.announced_by_peer_id = @peer AND a.accepted_utc IS NULL AND e.status <> @retired;", cmd =>
            {
                _Sql.Add(cmd, "@peer", peerId);
                _Sql.Add(cmd, "@retired", nameof(EmployeeStatusEnum.Retired));
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<RemoteAgent> UpdateAsync(RemoteAgent agent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(agent);
            agent.LastUpdateUtc = DateTime.UtcNow;
            string set = String.Join(", ", _Columns.Split(", ").Where(c => c != "employee_id" && c != "created_utc").Select(c => c + " = @" + c));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET " + set + " WHERE employee_id = @employee_id;",
                cmd => Bind(cmd, agent), token), token).ConfigureAwait(false);
            return agent;
        }

        /// <inheritdoc />
        public Task<List<RemoteAgent>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY created_utc, employee_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<RemoteAgent>> EnumerateChangedCardsAsync(string? tenantId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE pending_card_json IS NOT NULL" + (tenantId == null ? "" : " AND tenant_id = @tenant_id") + " ORDER BY last_update_utc DESC, employee_id;",
                cmd => { if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId); }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<RemoteAgent>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE (card_refresh_utc IS NOT NULL AND card_refresh_utc <= @now) "
                + "OR (announcement_expires_utc IS NOT NULL AND announcement_expires_utc <= @now AND state <> @unavailable) ORDER BY card_refresh_utc, employee_id" + _Sql.Page(0, Math.Max(1, limit)) + ";", cmd =>
            {
                _Sql.AddDate(cmd, "@now", nowUtc);
                _Sql.Add(cmd, "@unavailable", nameof(RemoteAgentStateEnum.Unavailable));
            }, FromReader, token);
        }

        /// <inheritdoc />
        public async Task SetRemoteTaskAsync(string taskId, string? remoteTaskId, string? remoteContextId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(taskId)) throw new ArgumentNullException(nameof(taskId));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Tasks + " SET remote_task_id = @remote_task_id, remote_context_id = @remote_context_id WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", taskId);
                _Sql.Add(cmd, "@remote_task_id", remoteTaskId);
                _Sql.Add(cmd, "@remote_context_id", remoteContextId);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string?> FindPeerContextAsync(string tenantId, string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            List<string> contexts = await _Sql.QueryAsync("SELECT context_id FROM " + _Tasks + " WHERE tenant_id = @tenant_id AND lineage_id = @lineage AND caller_kind = @peer AND context_id IS NOT NULL "
                + "ORDER BY created_utc, id" + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@lineage", lineageId);
                _Sql.Add(cmd, "@peer", nameof(AgentTaskCallerKindEnum.Peer));
            }, r => r["context_id"].ToString()!, token).ConfigureAwait(false);
            return contexts.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<string?> FindSentTaskAsync(string tenantId, string contextId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(contextId)) return null;
            List<string> ids = await _Sql.QueryAsync("SELECT id FROM " + _Tasks + " WHERE tenant_id = @tenant_id AND (remote_context_id = @context OR (remote_task_id IS NOT NULL AND (id = @context OR lineage_id = @context))) "
                + "ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@context", contextId);
            }, r => r["id"].ToString()!, token).ConfigureAwait(false);
            return ids.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<int> CountUnreachedStageTasksAsync(string missionId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Tasks + " WHERE mission_id = @mission AND employee_id = @employee AND state = @failed AND error_text LIKE @mark;", cmd =>
            {
                _Sql.Add(cmd, "@mark", RemoteWorkMarks.NotReached + "%");
                _Sql.Add(cmd, "@mission", missionId);
                _Sql.Add(cmd, "@employee", employeeId);
                _Sql.Add(cmd, "@failed", nameof(AgentTaskStateEnum.Failed));
            }, token).ConfigureAwait(false);
        }

        private void Bind(DbCommand cmd, RemoteAgent agent)
        {
            _Sql.Add(cmd, "@employee_id", agent.EmployeeId);
            _Sql.Add(cmd, "@tenant_id", agent.TenantId);
            _Sql.Add(cmd, "@protocol", agent.Protocol.ToString());
            _Sql.Add(cmd, "@endpoint", agent.Endpoint);
            _Sql.Add(cmd, "@mcp_tool", agent.McpTool);
            _Sql.Add(cmd, "@credential_secret_id", agent.CredentialSecretId);
            _Sql.Add(cmd, "@state", agent.State.ToString());
            _Sql.Add(cmd, "@card_json", agent.CardJson);
            _Sql.Add(cmd, "@card_etag", agent.CardETag);
            _Sql.Add(cmd, "@card_signed", agent.CardSigned ? 1 : 0);
            _Sql.Add(cmd, "@card_verified", agent.CardVerified ? 1 : 0);
            _Sql.Add(cmd, "@card_note", agent.CardNote);
            _Sql.Add(cmd, "@pending_card_json", agent.PendingCardJson);
            _Sql.Add(cmd, "@pending_card_verified", agent.PendingCardVerified ? 1 : 0);
            _Sql.AddDate(cmd, "@card_fetched_utc", agent.CardFetchedUtc);
            _Sql.AddDate(cmd, "@card_refresh_utc", agent.CardRefreshUtc);
            _Sql.Add(cmd, "@announced_by_peer_id", agent.AnnouncedByPeerId);
            _Sql.AddDate(cmd, "@announcement_expires_utc", agent.AnnouncementExpiresUtc);
            _Sql.AddDate(cmd, "@accepted_utc", agent.AcceptedUtc);
            _Sql.Add(cmd, "@last_error", agent.LastError);
            _Sql.AddDate(cmd, "@created_utc", agent.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", agent.LastUpdateUtc);
        }

        private RemoteAgent FromReader(DbDataReader reader)
        {
            return new RemoteAgent
            {
                EmployeeId = reader["employee_id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Protocol = BlackBoxSqlDialect.ReadEnum(reader["protocol"], RemoteProtocolEnum.A2A),
                Endpoint = reader["endpoint"].ToString()!,
                McpTool = BlackBoxSqlDialect.ReadString(reader["mcp_tool"]),
                CredentialSecretId = BlackBoxSqlDialect.ReadString(reader["credential_secret_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], RemoteAgentStateEnum.Unavailable),
                CardJson = BlackBoxSqlDialect.ReadString(reader["card_json"]),
                CardETag = BlackBoxSqlDialect.ReadString(reader["card_etag"]),
                CardSigned = BlackBoxSqlDialect.ReadBool(reader["card_signed"], false),
                CardVerified = BlackBoxSqlDialect.ReadBool(reader["card_verified"], false),
                CardNote = BlackBoxSqlDialect.ReadString(reader["card_note"]),
                PendingCardJson = BlackBoxSqlDialect.ReadString(reader["pending_card_json"]),
                PendingCardVerified = BlackBoxSqlDialect.ReadBool(reader["pending_card_verified"], false),
                CardFetchedUtc = _Sql.ReadDate(reader["card_fetched_utc"]),
                CardRefreshUtc = _Sql.ReadDate(reader["card_refresh_utc"]),
                AnnouncedByPeerId = BlackBoxSqlDialect.ReadString(reader["announced_by_peer_id"]),
                AnnouncementExpiresUtc = _Sql.ReadDate(reader["announcement_expires_utc"]),
                AcceptedUtc = _Sql.ReadDate(reader["accepted_utc"]),
                LastError = BlackBoxSqlDialect.ReadString(reader["last_error"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
