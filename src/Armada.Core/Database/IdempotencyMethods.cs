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
    using Armada.Core.Models;

    /// <summary>
    /// Idempotency keys on either provider.
    /// </summary>
    internal sealed class IdempotencyMethods : IIdempotencyMethods
    {
        #region Private-Members

        private const string _ByKey = " WHERE caller = @caller AND idempotency_key = @key";
        private readonly BlackBoxSqlDialect _Sql;

        #endregion

        #region Constructors-and-Factories

        internal IdempotencyMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<IdempotencyRecord> ClaimAsync(IdempotencyRecord record, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(record);
            IdempotencyRecord? stored = null;
            // On PostgreSQL the call that holds the key may release it between the insert and the read. The key is free then, so try again.
            for (int attempt = 0; attempt < 5 && stored == null; attempt++) await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + IdempotencySchema.Table + _ByKey + " AND expires_utc <= @now;", cmd =>
                {
                    BindKey(cmd, record.Caller, record.Key);
                    _Sql.AddDate(cmd, "@now", nowUtc);
                }, token).ConfigureAwait(false);
                // The key decides between two calls that arrive together: one insert succeeds and the other does nothing.
                int added = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + IdempotencySchema.Table
                    + " (caller, idempotency_key, tenant_id, operation, request_hash, claimed_by, created_utc, expires_utc) "
                    + "VALUES (@caller, @key, @tenant_id, @operation, @request_hash, @claimed_by, @created_utc, @expires_utc) ON CONFLICT (caller, idempotency_key) DO NOTHING;", cmd =>
                {
                    BindKey(cmd, record.Caller, record.Key);
                    _Sql.Add(cmd, "@tenant_id", record.TenantId);
                    _Sql.Add(cmd, "@operation", record.Operation);
                    _Sql.Add(cmd, "@request_hash", record.RequestHash);
                    _Sql.Add(cmd, "@claimed_by", record.ClaimedBy);
                    _Sql.AddDate(cmd, "@created_utc", record.CreatedUtc);
                    _Sql.AddDate(cmd, "@expires_utc", record.ExpiresUtc);
                }, token).ConfigureAwait(false);
                if (added > 0)
                {
                    stored = record;
                    return;
                }

                List<IdempotencyRecord> rows = await _Sql.QueryAsync(conn, tx, "SELECT * FROM " + IdempotencySchema.Table + _ByKey + ";",
                    cmd => BindKey(cmd, record.Caller, record.Key), FromReader, token).ConfigureAwait(false);
                stored = rows.FirstOrDefault();
            }, token).ConfigureAwait(false);
            return stored ?? throw new InvalidOperationException("An idempotency key was neither free nor taken.");
        }

        /// <inheritdoc />
        public async Task<IdempotencyRecord?> ReadAsync(string caller, string key, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(caller)) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key));
            List<IdempotencyRecord> rows = await _Sql.QueryAsync("SELECT * FROM " + IdempotencySchema.Table + _ByKey + ";", cmd => BindKey(cmd, caller, key), FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task CompleteAsync(IdempotencyRecord record, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(record);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE " + IdempotencySchema.Table + " SET status_code = @status_code, answer = @answer, subject_id = @subject_id, completed_utc = @completed_utc"
                    + _ByKey + " AND claimed_by = @claimed_by;", cmd =>
                {
                    BindKey(cmd, record.Caller, record.Key);
                    _Sql.Add(cmd, "@claimed_by", record.ClaimedBy);
                    _Sql.Add(cmd, "@status_code", record.StatusCode);
                    _Sql.Add(cmd, "@answer", record.Answer);
                    _Sql.Add(cmd, "@subject_id", record.SubjectId);
                    _Sql.AddDate(cmd, "@completed_utc", record.CompletedUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task ReleaseAsync(IdempotencyRecord record, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(record);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + IdempotencySchema.Table + _ByKey + " AND claimed_by = @claimed_by AND completed_utc IS NULL;", cmd =>
                {
                    BindKey(cmd, record.Caller, record.Key);
                    _Sql.Add(cmd, "@claimed_by", record.ClaimedBy);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + IdempotencySchema.Table + " WHERE expires_utc <= @now;", cmd => _Sql.AddDate(cmd, "@now", nowUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        #endregion

        #region Private-Methods

        private void BindKey(DbCommand cmd, string caller, string key)
        {
            _Sql.Add(cmd, "@caller", caller);
            _Sql.Add(cmd, "@key", key);
        }

        private IdempotencyRecord FromReader(DbDataReader reader)
        {
            object answer = reader["answer"];
            return new IdempotencyRecord
            {
                Caller = BlackBoxSqlDialect.ReadString(reader["caller"])!,
                Key = BlackBoxSqlDialect.ReadString(reader["idempotency_key"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Operation = BlackBoxSqlDialect.ReadString(reader["operation"]) ?? String.Empty,
                RequestHash = BlackBoxSqlDialect.ReadString(reader["request_hash"]) ?? String.Empty,
                ClaimedBy = BlackBoxSqlDialect.ReadString(reader["claimed_by"]) ?? String.Empty,
                StatusCode = BlackBoxSqlDialect.ReadNullableInt(reader["status_code"]),
                // An empty answer is an answer, and null says that none was kept.
                Answer = answer == DBNull.Value ? null : Convert.ToString(answer, System.Globalization.CultureInfo.InvariantCulture),
                SubjectId = BlackBoxSqlDialect.ReadString(reader["subject_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UnixEpoch,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]) ?? DateTime.UnixEpoch
            };
        }

        #endregion
    }
}
