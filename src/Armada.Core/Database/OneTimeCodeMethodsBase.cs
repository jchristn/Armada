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
    /// One-time code database operations shared by both providers. Thread safe.
    /// </summary>
    public abstract class OneTimeCodeMethodsBase : IOneTimeCodeMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected OneTimeCodeMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<OneTimeCode> CreateAsync(OneTimeCode code, CancellationToken token = default)
        {
            if (code == null) throw new ArgumentNullException(nameof(code));
            if (String.IsNullOrEmpty(code.CodeHash)) throw new ArgumentException("The code has no hash.", nameof(code));
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO one_time_codes (id, tenant_id, user_id, kind, credential_kind, scope, name, code_hash, created_by_user_id, expires_utc, created_utc) "
                + "VALUES (@id, @tenant_id, @user_id, @kind, @credential_kind, @scope, @name, @code_hash, @created_by_user_id, @expires_utc, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", code.Id);
                    _Sql.Add(cmd, "@tenant_id", code.TenantId);
                    _Sql.Add(cmd, "@user_id", code.UserId);
                    _Sql.Add(cmd, "@kind", code.Kind.ToString());
                    _Sql.Add(cmd, "@credential_kind", code.CredentialKind.ToString());
                    _Sql.Add(cmd, "@scope", code.Scope);
                    _Sql.Add(cmd, "@name", code.Name);
                    _Sql.Add(cmd, "@code_hash", code.CodeHash);
                    _Sql.Add(cmd, "@created_by_user_id", code.CreatedByUserId);
                    _Sql.AddDate(cmd, "@expires_utc", code.ExpiresUtc);
                    _Sql.AddDate(cmd, "@created_utc", code.CreatedUtc);
                }, token), token).ConfigureAwait(false);
            return code;
        }

        /// <inheritdoc />
        public async Task<OneTimeCode?> ReadByHashAsync(string codeHash, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(codeHash)) throw new ArgumentNullException(nameof(codeHash));
            return (await _Sql.QueryAsync("SELECT * FROM one_time_codes WHERE code_hash = @code_hash;", cmd => _Sql.Add(cmd, "@code_hash", codeHash), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<OneTimeCode?> RedeemAsync(string codeHash, OneTimeCodeKindEnum kind, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(codeHash)) throw new ArgumentNullException(nameof(codeHash));
            int changed = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx,
                    "UPDATE one_time_codes SET used_utc = @now WHERE code_hash = @code_hash AND kind = @kind AND used_utc IS NULL AND (expires_utc IS NULL OR expires_utc > @now);", cmd =>
                    {
                        _Sql.AddDate(cmd, "@now", nowUtc);
                        _Sql.Add(cmd, "@code_hash", codeHash);
                        _Sql.Add(cmd, "@kind", kind.ToString());
                    }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1 ? await ReadByHashAsync(codeHash, token).ConfigureAwait(false) : null;
        }

        /// <inheritdoc />
        public async Task<List<OneTimeCode>> EnumerateRunningAsync(string userId, OneTimeCodeKindEnum kind, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await _Sql.QueryAsync("SELECT * FROM one_time_codes WHERE user_id = @user_id AND kind = @kind AND used_utc IS NULL AND expires_utc > @now;", cmd =>
            {
                _Sql.Add(cmd, "@user_id", userId);
                _Sql.Add(cmd, "@kind", kind.ToString());
                _Sql.AddDate(cmd, "@now", nowUtc);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> DeleteUnusedAsync(string userId, OneTimeCodeKindEnum kind, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await DeleteAsync("user_id = @key AND kind = @kind AND used_utc IS NULL", userId, kind, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> DeleteByTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await DeleteAsync("tenant_id = @key", tenantId, null, token).ConfigureAwait(false);
        }

        private async Task<int> DeleteAsync(string where, string key, OneTimeCodeKindEnum? kind, CancellationToken token)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM one_time_codes WHERE " + where + ";", cmd =>
                {
                    _Sql.Add(cmd, "@key", key);
                    if (kind != null) _Sql.Add(cmd, "@kind", kind.Value.ToString());
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private OneTimeCode FromReader(DbDataReader reader)
        {
            return new OneTimeCode
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"])!,
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"])!,
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], OneTimeCodeKindEnum.Enrollment),
                CredentialKind = BlackBoxSqlDialect.ReadEnum(reader["credential_kind"], CredentialKindEnum.Personal),
                Scope = BlackBoxSqlDialect.ReadString(reader["scope"]),
                Name = BlackBoxSqlDialect.ReadString(reader["name"]),
                CodeHash = BlackBoxSqlDialect.ReadString(reader["code_hash"])!,
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                UsedUtc = _Sql.ReadDate(reader["used_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
