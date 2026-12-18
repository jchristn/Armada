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
    /// Reveal scopes of personal tokens, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class SecretRevealScopeMethods : ISecretRevealScopeMethods
    {
        private const string _Table = SecretsSchema.ScopesTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal SecretRevealScopeMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task<List<SecretRevealScope>> EnumerateByCredentialAsync(string credentialId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE credential_id = @credential_id ORDER BY secret_id;", cmd => _Sql.Add(cmd, "@credential_id", credentialId), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<SecretRevealScope>> EnumerateBySecretAsync(string secretId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(secretId)) throw new ArgumentNullException(nameof(secretId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE secret_id = @secret_id ORDER BY credential_id;", cmd => _Sql.Add(cmd, "@secret_id", secretId), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<SecretRevealScope>> EnumerateByTenantAsync(string? tenantId, CancellationToken token = default)
        {
            return tenantId == null
                ? _Sql.QueryAsync("SELECT * FROM " + _Table + " ORDER BY tenant_id, credential_id, secret_id;", null, FromReader, token)
                : _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY credential_id, secret_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<SecretRevealScope?> ReadAsync(string credentialId, string secretId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            if (String.IsNullOrEmpty(secretId)) throw new ArgumentNullException(nameof(secretId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE credential_id = @credential_id AND secret_id = @secret_id;", cmd =>
            {
                _Sql.Add(cmd, "@credential_id", credentialId);
                _Sql.Add(cmd, "@secret_id", secretId);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, string credentialId, List<SecretRevealScope> scopes, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            ArgumentNullException.ThrowIfNull(scopes);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE credential_id = @credential_id;", cmd => _Sql.Add(cmd, "@credential_id", credentialId), token).ConfigureAwait(false);
                foreach (SecretRevealScope scope in scopes)
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (credential_id, secret_id, tenant_id, scoped_by_user_id, scoped_utc, last_revealed_utc) "
                        + "VALUES (@credential_id, @secret_id, @tenant_id, @scoped_by_user_id, @scoped_utc, @last_revealed_utc);", cmd =>
                        {
                            _Sql.Add(cmd, "@credential_id", credentialId);
                            _Sql.Add(cmd, "@secret_id", scope.SecretId);
                            _Sql.Add(cmd, "@tenant_id", tenantId);
                            _Sql.Add(cmd, "@scoped_by_user_id", scope.ScopedByUserId);
                            _Sql.AddDate(cmd, "@scoped_utc", scope.ScopedUtc);
                            _Sql.AddDate(cmd, "@last_revealed_utc", scope.LastRevealedUtc);
                        }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task MarkUsedAsync(string credentialId, string secretId, DateTime usedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(credentialId)) throw new ArgumentNullException(nameof(credentialId));
            if (String.IsNullOrEmpty(secretId)) throw new ArgumentNullException(nameof(secretId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) =>
                _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_revealed_utc = @now WHERE credential_id = @credential_id AND secret_id = @secret_id;", cmd =>
                {
                    _Sql.AddDate(cmd, "@now", usedUtc);
                    _Sql.Add(cmd, "@credential_id", credentialId);
                    _Sql.Add(cmd, "@secret_id", secretId);
                }, token), token);
        }

        private SecretRevealScope FromReader(DbDataReader reader)
        {
            return new SecretRevealScope
            {
                CredentialId = reader["credential_id"].ToString()!,
                SecretId = reader["secret_id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                ScopedByUserId = BlackBoxSqlDialect.ReadString(reader["scoped_by_user_id"]) ?? "",
                ScopedUtc = _Sql.ReadDate(reader["scoped_utc"]) ?? DateTime.UtcNow,
                LastRevealedUtc = _Sql.ReadDate(reader["last_revealed_utc"])
            };
        }
    }
}
