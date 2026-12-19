namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Run sessions on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class RunSessionMethods : IRunSessionMethods
    {
        private const string _Columns = "owner_kind, owner_id, tenant_id, captain_id, runtime, session_id, turns, last_sequence, reported_cost_usd, created_utc, last_update_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal RunSessionMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<RunSession?> ReadAsync(RunSessionOwnerEnum ownerKind, string ownerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(ownerId)) throw new ArgumentNullException(nameof(ownerId));
            List<RunSession> rows = await _Sql.QueryAsync("SELECT " + _Columns + " FROM run_sessions WHERE owner_kind = @kind AND owner_id = @owner;",
                cmd => Key(cmd, ownerKind, ownerId), reader => new RunSession
                {
                    OwnerKind = BlackBoxSqlDialect.ReadEnum(reader["owner_kind"], RunSessionOwnerEnum.Conversation),
                    OwnerId = reader["owner_id"].ToString()!,
                    TenantId = reader["tenant_id"].ToString() ?? "",
                    CaptainId = reader["captain_id"].ToString() ?? "",
                    Runtime = BlackBoxSqlDialect.ReadEnum(reader["runtime"], AgentRuntimeEnum.ClaudeCode),
                    SessionId = reader["session_id"].ToString() ?? "",
                    Turns = (int)BlackBoxSqlDialect.ReadLong(reader["turns"], 0),
                    LastSequence = reader["last_sequence"] is DBNull || reader["last_sequence"] == null ? null : BlackBoxSqlDialect.ReadLong(reader["last_sequence"], 0),
                    ReportedCostUsd = reader["reported_cost_usd"] is DBNull || reader["reported_cost_usd"] == null ? null : Convert.ToDouble(reader["reported_cost_usd"], System.Globalization.CultureInfo.InvariantCulture),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                    LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
                }, token).ConfigureAwait(false);
            return rows.Count == 0 ? null : rows[0];
        }

        /// <inheritdoc />
        public async Task UpsertAsync(RunSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            if (String.IsNullOrEmpty(session.OwnerId)) throw new ArgumentException("A session needs an owner.", nameof(session));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO run_sessions (" + _Columns + ") VALUES (@kind, @owner, @tenant, @captain, @runtime, @session, @turns, @last_sequence, @cost, @created, @updated) "
                    + "ON CONFLICT (owner_kind, owner_id) DO UPDATE SET tenant_id = @tenant, captain_id = @captain, runtime = @runtime, session_id = @session, turns = @turns, last_sequence = @last_sequence, reported_cost_usd = @cost, last_update_utc = @updated;", cmd =>
                {
                    Key(cmd, session.OwnerKind, session.OwnerId);
                    _Sql.Add(cmd, "@tenant", session.TenantId);
                    _Sql.Add(cmd, "@captain", session.CaptainId);
                    _Sql.Add(cmd, "@runtime", session.Runtime.ToString());
                    _Sql.Add(cmd, "@session", session.SessionId);
                    _Sql.Add(cmd, "@turns", session.Turns);
                    _Sql.Add(cmd, "@last_sequence", session.LastSequence);
                    _Sql.Add(cmd, "@cost", session.ReportedCostUsd);
                    _Sql.AddDate(cmd, "@created", session.CreatedUtc);
                    _Sql.AddDate(cmd, "@updated", session.LastUpdateUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(RunSessionOwnerEnum ownerKind, string ownerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(ownerId)) throw new ArgumentNullException(nameof(ownerId));
            int rows = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                rows = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM run_sessions WHERE owner_kind = @kind AND owner_id = @owner;", cmd => Key(cmd, ownerKind, ownerId), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return rows > 0;
        }

        /// <inheritdoc />
        public async Task<bool> MarkTurnAsync(string turnId, TurnSessionMark mark, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) throw new ArgumentNullException(nameof(turnId));
            ArgumentNullException.ThrowIfNull(mark);
            int rows = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                rows = await _Sql.ExecuteAsync(conn, tx, "UPDATE turns SET session_resumed = @resumed, prompt_chars = @chars WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@resumed", mark.Resumed ? 1 : 0);
                    _Sql.Add(cmd, "@chars", mark.PromptChars);
                    _Sql.Add(cmd, "@id", turnId);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return rows > 0;
        }

        /// <inheritdoc />
        public async Task<TurnSessionMark?> ReadTurnMarkAsync(string turnId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(turnId)) throw new ArgumentNullException(nameof(turnId));
            List<TurnSessionMark> rows = await _Sql.QueryAsync("SELECT session_resumed, prompt_chars FROM turns WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", turnId),
                reader => new TurnSessionMark
                {
                    Resumed = BlackBoxSqlDialect.ReadLong(reader["session_resumed"], 0) != 0,
                    PromptChars = BlackBoxSqlDialect.ReadNullableInt(reader["prompt_chars"])
                }, token).ConfigureAwait(false);
            return rows.Count == 0 ? null : rows[0];
        }

        private void Key(DbCommand cmd, RunSessionOwnerEnum ownerKind, string ownerId)
        {
            _Sql.Add(cmd, "@kind", ownerKind.ToString());
            _Sql.Add(cmd, "@owner", ownerId);
        }
    }
}
