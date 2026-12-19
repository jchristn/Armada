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

    /// <summary>
    /// The A2A binding's rows on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class A2AMethods : IA2AMethods
    {
        private const string _BindingColumns = "task_id, protocol_task_id, tenant_id, agent_id, principal, context_id, binding, protocol_state, proposal_id, metadata, created_utc, last_update_utc";
        private const string _KeyColumns = "id, tenant_id, algorithm, public_jwk, secret_id, state, created_by_user_id, created_utc, retired_utc, valid_until_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal A2AMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task CreateBindingAsync(A2ATaskBinding binding, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(binding);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO " + A2ATasksSchema.BindingsTable + " (" + _BindingColumns + ") VALUES (@task, @protocol, @tenant, @agent, @principal, @context, @binding, @state, @proposal, @metadata, @created, @updated);", cmd =>
                {
                    _Sql.Add(cmd, "@task", binding.TaskId);
                    _Sql.Add(cmd, "@protocol", binding.ProtocolTaskId);
                    _Sql.Add(cmd, "@tenant", binding.TenantId);
                    _Sql.Add(cmd, "@agent", binding.AgentId);
                    _Sql.Add(cmd, "@principal", binding.Principal);
                    _Sql.Add(cmd, "@context", binding.ContextId);
                    _Sql.Add(cmd, "@binding", binding.Binding);
                    _Sql.Add(cmd, "@state", binding.ProtocolState.ToString());
                    _Sql.Add(cmd, "@proposal", binding.ProposalId);
                    _Sql.Add(cmd, "@metadata", binding.Metadata);
                    _Sql.AddDate(cmd, "@created", binding.CreatedUtc);
                    _Sql.AddDate(cmd, "@updated", binding.LastUpdateUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<A2ATaskBinding?> ReadBindingAsync(string agentId, string protocolTaskId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(agentId) || String.IsNullOrEmpty(protocolTaskId)) return null;
            return (await _Sql.QueryAsync("SELECT " + _BindingColumns + " FROM " + A2ATasksSchema.BindingsTable + " WHERE agent_id = @agent AND protocol_task_id = @protocol;", cmd =>
            {
                _Sql.Add(cmd, "@agent", agentId);
                _Sql.Add(cmd, "@protocol", protocolTaskId);
            }, MapBinding, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<A2ATaskBinding?> ReadBindingByTaskAsync(string taskId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(taskId)) return null;
            return (await _Sql.QueryAsync("SELECT " + _BindingColumns + " FROM " + A2ATasksSchema.BindingsTable + " WHERE task_id = @task;",
                cmd => _Sql.Add(cmd, "@task", taskId), MapBinding, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<A2ATaskBinding>> EnumerateBindingsByProposalAsync(string proposalId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(proposalId)) return Task.FromResult(new List<A2ATaskBinding>());
            return _Sql.QueryAsync("SELECT " + _BindingColumns + " FROM " + A2ATasksSchema.BindingsTable + " WHERE proposal_id = @proposal;",
                cmd => _Sql.Add(cmd, "@proposal", proposalId), MapBinding, token);
        }

        /// <inheritdoc />
        public Task UpdateBindingAsync(A2ATaskBinding binding, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(binding);
            binding.LastUpdateUtc = DateTime.UtcNow;
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE " + A2ATasksSchema.BindingsTable + " SET protocol_state = @state, metadata = @metadata, last_update_utc = @updated WHERE task_id = @task;", cmd =>
                {
                    _Sql.Add(cmd, "@task", binding.TaskId);
                    _Sql.Add(cmd, "@state", binding.ProtocolState.ToString());
                    _Sql.Add(cmd, "@metadata", binding.Metadata);
                    _Sql.AddDate(cmd, "@updated", binding.LastUpdateUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public Task SetBindingProposalAsync(string taskId, string? proposalId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(taskId);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE " + A2ATasksSchema.BindingsTable + " SET proposal_id = @proposal, last_update_utc = @updated WHERE task_id = @task;", cmd =>
                {
                    _Sql.Add(cmd, "@task", taskId);
                    _Sql.Add(cmd, "@proposal", proposalId);
                    _Sql.AddDate(cmd, "@updated", DateTime.UtcNow);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<A2ATaskBindingPage> EnumerateBindingsAsync(A2ATaskBindingQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string> { "agent_id = @agent" };
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@agent", query.AgentId);
                if (query.ScopeToPrincipal && query.Principal != null) _Sql.Add(cmd, "@principal", query.Principal);
                if (query.ContextId != null) _Sql.Add(cmd, "@context", query.ContextId);
                if (query.State != null) _Sql.Add(cmd, "@state", query.State.Value.ToString());
                if (query.ChangedAfterUtc != null) _Sql.AddDate(cmd, "@after", query.ChangedAfterUtc.Value);
            };
            if (query.ScopeToPrincipal) conditions.Add(query.Principal == null ? "principal IS NULL" : "principal = @principal");
            if (query.ContextId != null) conditions.Add("context_id = @context");
            if (query.State != null) conditions.Add("protocol_state = @state");
            if (query.ChangedAfterUtc != null) conditions.Add("last_update_utc > @after");
            string where = " WHERE " + String.Join(" AND ", conditions);
            A2ATaskBindingPage page = new A2ATaskBindingPage();
            page.Total = (int)await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + A2ATasksSchema.BindingsTable + where + ";", bind, token).ConfigureAwait(false);
            page.Bindings = await _Sql.QueryAsync("SELECT " + _BindingColumns + " FROM " + A2ATasksSchema.BindingsTable + where + " ORDER BY created_utc DESC, task_id DESC " + _Sql.Page(Math.Max(0, query.Offset), Math.Max(1, query.Limit)) + ";",
                bind, MapBinding, token).ConfigureAwait(false);
            return page;
        }

        /// <inheritdoc />
        public async Task<string?> ClaimMessageAsync(string claimKey, string? tenantId, string protocolTaskId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(claimKey)) throw new ArgumentNullException(nameof(claimKey));
            if (String.IsNullOrEmpty(protocolTaskId)) throw new ArgumentNullException(nameof(protocolTaskId));
            string? owner = null;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                int inserted = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + A2ATasksSchema.ClaimsTable + " (claim_key, tenant_id, protocol_task_id, created_utc) VALUES (@key, @tenant, @task, @now) ON CONFLICT (claim_key) DO NOTHING;", cmd =>
                {
                    _Sql.Add(cmd, "@key", claimKey);
                    _Sql.Add(cmd, "@tenant", tenantId);
                    _Sql.Add(cmd, "@task", protocolTaskId);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
                if (inserted == 1) return;
                List<string> rows = await _Sql.QueryAsync(conn, tx, "SELECT protocol_task_id FROM " + A2ATasksSchema.ClaimsTable + " WHERE claim_key = @key;", cmd => _Sql.Add(cmd, "@key", claimKey),
                    reader => Convert.ToString(reader[0], CultureInfo.InvariantCulture)!, token).ConfigureAwait(false);
                owner = rows.FirstOrDefault();
            }, token).ConfigureAwait(false);
            return owner;
        }

        /// <inheritdoc />
        public Task ReleaseMessageAsync(string claimKey, string protocolTaskId, CancellationToken token = default)
        {
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "DELETE FROM " + A2ATasksSchema.ClaimsTable + " WHERE claim_key = @key AND protocol_task_id = @task;", cmd =>
                {
                    _Sql.Add(cmd, "@key", claimKey);
                    _Sql.Add(cmd, "@task", protocolTaskId);
                }, token), token);
        }

        /// <inheritdoc />
        public Task AddPayloadEventAsync(AgentTask task, AgentTaskEventKindEnum kind, string? text, string payload, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(payload);
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                long next = await _Sql.ScalarLongAsync(conn, tx, "SELECT COALESCE(MAX(sequence), 0) + 1 FROM " + AgentTasksSchema.EventsTable + " WHERE task_id = @task;", cmd => _Sql.Add(cmd, "@task", task.Id), token).ConfigureAwait(false);
                AgentTaskEvent entry = new AgentTaskEvent { TaskId = task.Id, TenantId = task.TenantId, Sequence = (int)next, State = task.State, Text = text, TurnId = task.TurnId, Kind = kind, Payload = payload };
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + AgentTasksSchema.EventsTable + " (id, task_id, tenant_id, sequence, state, text, turn_id, created_utc, kind, payload) VALUES (@id, @task, @tenant, @sequence, @state, @text, @turn, @created, @kind, @payload);", cmd =>
                {
                    _Sql.Add(cmd, "@id", entry.Id);
                    _Sql.Add(cmd, "@task", entry.TaskId);
                    _Sql.Add(cmd, "@tenant", entry.TenantId);
                    _Sql.Add(cmd, "@sequence", entry.Sequence);
                    _Sql.Add(cmd, "@state", entry.State.ToString());
                    _Sql.Add(cmd, "@text", entry.Text);
                    _Sql.Add(cmd, "@turn", entry.TurnId);
                    _Sql.AddDate(cmd, "@created", entry.CreatedUtc);
                    _Sql.Add(cmd, "@kind", entry.Kind.ToString());
                    _Sql.Add(cmd, "@payload", entry.Payload);
                }, token).ConfigureAwait(false);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<AgentTaskEvent>> EnumeratePayloadEventsAsync(string taskId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT id, task_id, tenant_id, sequence, state, text, turn_id, created_utc, kind, payload FROM " + AgentTasksSchema.EventsTable
                + " WHERE task_id = @task AND payload IS NOT NULL ORDER BY sequence " + _Sql.Page(0, Math.Max(1, limit)) + ";",
                cmd => _Sql.Add(cmd, "@task", taskId), reader => new AgentTaskEvent
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    TaskId = BlackBoxSqlDialect.ReadString(reader["task_id"]) ?? String.Empty,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                    Sequence = BlackBoxSqlDialect.ReadNullableInt(reader["sequence"]) ?? 0,
                    State = BlackBoxSqlDialect.ReadEnum(reader["state"], AgentTaskStateEnum.Submitted),
                    Text = BlackBoxSqlDialect.ReadString(reader["text"]),
                    TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                    Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], AgentTaskEventKindEnum.State),
                    Payload = BlackBoxSqlDialect.ReadString(reader["payload"])
                }, token);
        }

        /// <inheritdoc />
        public Task SavePushConfigAsync(A2APushConfigRecord record, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(record);
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + A2APushSchema.ConfigsTable + " WHERE agent_id = @agent AND protocol_task_id = @task AND config_id = @config;", cmd =>
                {
                    _Sql.Add(cmd, "@agent", record.AgentId);
                    _Sql.Add(cmd, "@task", record.ProtocolTaskId);
                    _Sql.Add(cmd, "@config", record.ConfigId);
                }, token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + A2APushSchema.ConfigsTable + " (id, tenant_id, agent_id, protocol_task_id, config_id, principal, url, secret_id, created_utc) VALUES (@id, @tenant, @agent, @task, @config, @principal, @url, @secrets, @created);", cmd =>
                {
                    _Sql.Add(cmd, "@id", record.Id);
                    _Sql.Add(cmd, "@tenant", record.TenantId);
                    _Sql.Add(cmd, "@agent", record.AgentId);
                    _Sql.Add(cmd, "@task", record.ProtocolTaskId);
                    _Sql.Add(cmd, "@config", record.ConfigId);
                    _Sql.Add(cmd, "@principal", record.Principal);
                    _Sql.Add(cmd, "@url", record.Url);
                    _Sql.Add(cmd, "@secrets", record.SecretId);
                    _Sql.AddDate(cmd, "@created", record.CreatedUtc);
                }, token).ConfigureAwait(false);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<A2APushConfigRecord>> EnumeratePushConfigsAsync(string agentId, string protocolTaskId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT id, tenant_id, agent_id, protocol_task_id, config_id, principal, url, secret_id, created_utc FROM " + A2APushSchema.ConfigsTable
                + " WHERE agent_id = @agent AND protocol_task_id = @task ORDER BY config_id;", cmd =>
                {
                    _Sql.Add(cmd, "@agent", agentId);
                    _Sql.Add(cmd, "@task", protocolTaskId);
                }, reader => new A2APushConfigRecord
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                    AgentId = BlackBoxSqlDialect.ReadString(reader["agent_id"]) ?? String.Empty,
                    ProtocolTaskId = BlackBoxSqlDialect.ReadString(reader["protocol_task_id"]) ?? String.Empty,
                    ConfigId = BlackBoxSqlDialect.ReadString(reader["config_id"]) ?? String.Empty,
                    Principal = BlackBoxSqlDialect.ReadString(reader["principal"]),
                    Url = BlackBoxSqlDialect.ReadString(reader["url"]) ?? String.Empty,
                    SecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
                }, token);
        }

        /// <inheritdoc />
        public Task DeletePushConfigAsync(string agentId, string protocolTaskId, string configId, CancellationToken token = default)
        {
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "DELETE FROM " + A2APushSchema.ConfigsTable + " WHERE agent_id = @agent AND protocol_task_id = @task AND config_id = @config;", cmd =>
                {
                    _Sql.Add(cmd, "@agent", agentId);
                    _Sql.Add(cmd, "@task", protocolTaskId);
                    _Sql.Add(cmd, "@config", configId ?? String.Empty);
                }, token), token);
        }

        /// <inheritdoc />
        public Task AddDeliveryAsync(A2APushDelivery delivery, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(delivery);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO " + A2APushSchema.DeliveriesTable + " (id, tenant_id, agent_id, protocol_task_id, config_id, delivery_id, attempt, succeeded, status_code, error, will_retry, duration_ms, created_utc) "
                + "VALUES (@id, @tenant, @agent, @task, @config, @delivery, @attempt, @succeeded, @status, @error, @retry, @duration, @created);", cmd =>
                {
                    _Sql.Add(cmd, "@id", delivery.Id);
                    _Sql.Add(cmd, "@tenant", delivery.TenantId);
                    _Sql.Add(cmd, "@agent", delivery.AgentId);
                    _Sql.Add(cmd, "@task", delivery.ProtocolTaskId);
                    _Sql.Add(cmd, "@config", delivery.ConfigId);
                    _Sql.Add(cmd, "@delivery", delivery.DeliveryId);
                    _Sql.Add(cmd, "@attempt", delivery.Attempt);
                    _Sql.Add(cmd, "@succeeded", delivery.Succeeded ? 1 : 0);
                    _Sql.Add(cmd, "@status", delivery.StatusCode);
                    _Sql.Add(cmd, "@error", delivery.Error);
                    _Sql.Add(cmd, "@retry", delivery.WillRetry ? 1 : 0);
                    _Sql.Add(cmd, "@duration", delivery.DurationMs);
                    _Sql.AddDate(cmd, "@created", delivery.CreatedUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public Task<List<A2APushDelivery>> EnumerateDeliveriesAsync(string agentId, string protocolTaskId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT id, tenant_id, agent_id, protocol_task_id, config_id, delivery_id, attempt, succeeded, status_code, error, will_retry, duration_ms, created_utc FROM " + A2APushSchema.DeliveriesTable
                + " WHERE agent_id = @agent AND protocol_task_id = @task ORDER BY created_utc, id " + _Sql.Page(0, Math.Max(1, limit)) + ";", cmd =>
                {
                    _Sql.Add(cmd, "@agent", agentId);
                    _Sql.Add(cmd, "@task", protocolTaskId);
                }, reader => new A2APushDelivery
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                    AgentId = BlackBoxSqlDialect.ReadString(reader["agent_id"]) ?? String.Empty,
                    ProtocolTaskId = BlackBoxSqlDialect.ReadString(reader["protocol_task_id"]) ?? String.Empty,
                    ConfigId = BlackBoxSqlDialect.ReadString(reader["config_id"]) ?? String.Empty,
                    DeliveryId = BlackBoxSqlDialect.ReadString(reader["delivery_id"]) ?? String.Empty,
                    Attempt = BlackBoxSqlDialect.ReadNullableInt(reader["attempt"]) ?? 1,
                    Succeeded = BlackBoxSqlDialect.ReadBool(reader["succeeded"], false),
                    StatusCode = BlackBoxSqlDialect.ReadNullableInt(reader["status_code"]),
                    Error = BlackBoxSqlDialect.ReadString(reader["error"]),
                    WillRetry = BlackBoxSqlDialect.ReadBool(reader["will_retry"], false),
                    DurationMs = BlackBoxSqlDialect.ReadNullableInt(reader["duration_ms"]) ?? 0,
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
                }, token);
        }

        /// <inheritdoc />
        public Task CreateSigningKeyAsync(A2ASigningKey key, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO " + A2ASigningKeysSchema.KeysTable + " (" + _KeyColumns + ") VALUES (@id, @tenant, @algorithm, @jwk, @secret, @state, @user, @created, @retired, @until);", cmd =>
                {
                    _Sql.Add(cmd, "@id", key.Id);
                    _Sql.Add(cmd, "@tenant", key.TenantId);
                    _Sql.Add(cmd, "@algorithm", key.Algorithm);
                    _Sql.Add(cmd, "@jwk", key.PublicJwk);
                    _Sql.Add(cmd, "@secret", key.SecretId);
                    _Sql.Add(cmd, "@state", key.State.ToString());
                    _Sql.Add(cmd, "@user", key.CreatedByUserId);
                    _Sql.AddDate(cmd, "@created", key.CreatedUtc);
                    _Sql.AddDate(cmd, "@retired", key.RetiredUtc);
                    _Sql.AddDate(cmd, "@until", key.ValidUntilUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public Task<List<A2ASigningKey>> EnumerateSigningKeysAsync(string tenantId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _KeyColumns + " FROM " + A2ASigningKeysSchema.KeysTable + " WHERE tenant_id = @tenant ORDER BY created_utc DESC, id DESC;",
                cmd => _Sql.Add(cmd, "@tenant", tenantId), reader => new A2ASigningKey
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                    Algorithm = BlackBoxSqlDialect.ReadString(reader["algorithm"]) ?? "ES256",
                    PublicJwk = BlackBoxSqlDialect.ReadString(reader["public_jwk"]) ?? String.Empty,
                    SecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]),
                    State = BlackBoxSqlDialect.ReadEnum(reader["state"], A2ASigningKeyStateEnum.Retired),
                    CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                    RetiredUtc = _Sql.ReadDate(reader["retired_utc"]),
                    ValidUntilUtc = _Sql.ReadDate(reader["valid_until_utc"])
                }, token);
        }

        /// <inheritdoc />
        public Task UpdateSigningKeyAsync(A2ASigningKey key, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE " + A2ASigningKeysSchema.KeysTable + " SET state = @state, retired_utc = @retired, valid_until_utc = @until WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", key.Id);
                    _Sql.Add(cmd, "@state", key.State.ToString());
                    _Sql.AddDate(cmd, "@retired", key.RetiredUtc);
                    _Sql.AddDate(cmd, "@until", key.ValidUntilUtc);
                }, token), token);
        }

        private A2ATaskBinding MapBinding(DbDataReader reader)
        {
            return new A2ATaskBinding
            {
                TaskId = BlackBoxSqlDialect.ReadString(reader["task_id"])!,
                ProtocolTaskId = BlackBoxSqlDialect.ReadString(reader["protocol_task_id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                AgentId = BlackBoxSqlDialect.ReadString(reader["agent_id"]) ?? String.Empty,
                Principal = BlackBoxSqlDialect.ReadString(reader["principal"]),
                ContextId = BlackBoxSqlDialect.ReadString(reader["context_id"]) ?? String.Empty,
                Binding = BlackBoxSqlDialect.ReadString(reader["binding"]),
                ProtocolState = BlackBoxSqlDialect.ReadEnum(reader["protocol_state"], AgentTaskStateEnum.Submitted),
                ProposalId = BlackBoxSqlDialect.ReadString(reader["proposal_id"]),
                Metadata = BlackBoxSqlDialect.ReadString(reader["metadata"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
