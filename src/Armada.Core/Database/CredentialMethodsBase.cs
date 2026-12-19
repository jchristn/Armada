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
    using Armada.Core.Services;

    /// <summary>
    /// Credential database operations shared by both providers. Thread safe.
    /// </summary>
    public abstract class CredentialMethodsBase : ICredentialMethods
    {
        #region Private-Members

        private readonly BlackBoxSqlDialect _Sql;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected CredentialMethodsBase(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<Credential> CreateAsync(Credential credential, CancellationToken token = default)
        {
            if (credential == null) throw new ArgumentNullException(nameof(credential));
            credential.LastUpdateUtc = DateTime.UtcNow;
            if (String.IsNullOrEmpty(credential.TokenHash))
            {
                if (String.IsNullOrEmpty(credential.BearerToken)) credential.BearerToken = CredentialTokens.Create(credential.Kind);
                credential.TokenHash = CredentialTokens.Hash(credential.BearerToken);
            }

            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO credentials (id, tenant_id, user_id, name, kind, scope, expires_utc, client, token_hash, encrypted_token, elevation_secret_hash, issued_before_upgrade, last_used_utc, is_protected, active, created_utc, last_update_utc) "
                + "VALUES (@id, @tenant_id, @user_id, @name, @kind, @scope, @expires_utc, @client, @token_hash, @encrypted_token, @elevation_secret_hash, @issued_before_upgrade, @last_used_utc, @is_protected, @active, @created_utc, @last_update_utc);",
                cmd =>
                {
                    Bind(cmd, credential);
                    _Sql.AddDate(cmd, "@created_utc", credential.CreatedUtc);
                }, token), token).ConfigureAwait(false);
            return credential;
        }

        /// <inheritdoc />
        public async Task<Credential?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM credentials WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Credential?> ReadByIdAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM credentials WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Credential?> ReadByBearerTokenAsync(string bearerToken, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(bearerToken)) throw new ArgumentNullException(nameof(bearerToken));
            string hash = CredentialTokens.Hash(bearerToken);
            return (await _Sql.QueryAsync("SELECT * FROM credentials WHERE token_hash = @token_hash;", cmd => _Sql.Add(cmd, "@token_hash", hash), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task TouchAsync(string id, DateTime usedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE credentials SET last_used_utc = @last_used_utc WHERE id = @id;", cmd =>
            {
                _Sql.AddDate(cmd, "@last_used_utc", usedUtc);
                _Sql.Add(cmd, "@id", id);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> DeleteExpiredSessionsAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM credentials WHERE kind = 'Session' AND expires_utc IS NOT NULL AND expires_utc < @before;",
                    cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public async Task<List<Credential>> EnumerateIssuedBeforeUpgradeAsync(string? tenantId, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT * FROM credentials WHERE issued_before_upgrade = 1" + (tenantId != null ? " AND tenant_id = @tenant_id" : "") + " ORDER BY created_utc, id;", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Credential> UpdateAsync(Credential credential, CancellationToken token = default)
        {
            if (credential == null) throw new ArgumentNullException(nameof(credential));
            if (String.IsNullOrEmpty(credential.TokenHash)) throw new ArgumentException("The credential has no hash. Change the one that was read from the database.", nameof(credential));
            credential.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE credentials SET tenant_id = @tenant_id, user_id = @user_id, name = @name, kind = @kind, scope = @scope, expires_utc = @expires_utc, client = @client, token_hash = @token_hash, "
                + "encrypted_token = @encrypted_token, elevation_secret_hash = @elevation_secret_hash, issued_before_upgrade = @issued_before_upgrade, last_used_utc = @last_used_utc, "
                + "is_protected = @is_protected, active = @active, last_update_utc = @last_update_utc WHERE id = @id;",
                cmd => Bind(cmd, credential), token), token).ConfigureAwait(false);
            return credential;
        }

        /// <inheritdoc />
        public Task<List<Credential>> EnumerateAfterAsync(string? afterId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM credentials WHERE id > @id ORDER BY id" + _Sql.Page(0, Math.Clamp(limit, 1, 1000)) + ";", cmd => _Sql.Add(cmd, "@id", afterId ?? ""), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<bool> ReplaceEncryptedTokenAsync(string id, string expected, string encrypted, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(expected)) throw new ArgumentNullException(nameof(expected));
            if (String.IsNullOrEmpty(encrypted)) throw new ArgumentNullException(nameof(encrypted));
            int changed = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE credentials SET encrypted_token = @encrypted WHERE id = @id AND encrypted_token = @expected;", cmd =>
                {
                    _Sql.Add(cmd, "@encrypted", encrypted);
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@expected", expected);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            await _Sql.WriteAsync((conn, tx) => _Sql.ExecuteAsync(conn, tx, "DELETE FROM credentials WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, token), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Credential>> EnumerateAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await _Sql.QueryAsync("SELECT * FROM credentials WHERE tenant_id = @tenant_id ORDER BY created_utc DESC;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Credential>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (query == null) query = new EnumerationQuery();
            query.BindTo(tenantId);
            return await ReadRowsAsync(tenantId, null, query, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Credential>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default)
        {
            return await ReadRowsAsync(null, null, query ?? new EnumerationQuery(), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<List<Credential>> EnumerateByUserAsync(string tenantId, string userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return await _Sql.QueryAsync("SELECT * FROM credentials WHERE tenant_id = @tenant_id AND user_id = @user_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@user_id", userId);
            }, FromReader, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Credential>> EnumerateByUserAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (query == null) query = new EnumerationQuery();
            query.BindTo(tenantId, userId);
            return await ReadRowsAsync(tenantId, userId, query, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<EnumerationResult<Credential>> ReadRowsAsync(string? tenantId, string? userId, EnumerationQuery query, CancellationToken token)
        {
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (userId != null) conditions.Add("user_id = @user_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (userId != null) _Sql.Add(cmd, "@user_id", userId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM credentials" + where + ";", bind, token).ConfigureAwait(false);
            List<Credential> page = await _Sql.QueryAsync("SELECT * FROM credentials" + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<Credential>.Create(query, page, total);
        }

        private void Bind(DbCommand cmd, Credential credential)
        {
            _Sql.Add(cmd, "@id", credential.Id);
            _Sql.Add(cmd, "@tenant_id", credential.TenantId);
            _Sql.Add(cmd, "@user_id", credential.UserId);
            _Sql.Add(cmd, "@name", credential.Name);
            _Sql.Add(cmd, "@kind", credential.Kind.ToString());
            _Sql.Add(cmd, "@scope", credential.Scope);
            _Sql.AddDate(cmd, "@expires_utc", credential.ExpiresUtc);
            _Sql.Add(cmd, "@client", credential.Client?.ToString());
            _Sql.Add(cmd, "@token_hash", credential.TokenHash);
            _Sql.Add(cmd, "@encrypted_token", credential.EncryptedToken);
            _Sql.Add(cmd, "@elevation_secret_hash", credential.ElevationSecretHash);
            _Sql.Add(cmd, "@issued_before_upgrade", credential.IssuedBeforeUpgrade ? 1 : 0);
            _Sql.AddDate(cmd, "@last_used_utc", credential.LastUsedUtc);
            _Sql.Add(cmd, "@is_protected", credential.IsProtected);
            _Sql.Add(cmd, "@active", credential.Active);
            _Sql.AddDate(cmd, "@last_update_utc", credential.LastUpdateUtc);
        }

        private Credential FromReader(DbDataReader reader)
        {
            return new Credential
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"])!,
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"])!,
                Name = BlackBoxSqlDialect.ReadString(reader["name"]),

                // A kind this release does not know is the one that may do least.
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], CredentialKindEnum.Provisioning),
                Scope = BlackBoxSqlDialect.ReadString(reader["scope"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                Client = BlackBoxSqlDialect.ReadNullableEnum<CredentialClientEnum>(reader["client"]),
                TokenHash = BlackBoxSqlDialect.ReadString(reader["token_hash"]),
                EncryptedToken = BlackBoxSqlDialect.ReadString(reader["encrypted_token"]),
                ElevationSecretHash = BlackBoxSqlDialect.ReadString(reader["elevation_secret_hash"]),
                IssuedBeforeUpgrade = BlackBoxSqlDialect.ReadLong(reader["issued_before_upgrade"], 0) == 1,
                LastUsedUtc = _Sql.ReadDate(reader["last_used_utc"]),
                IsProtected = BlackBoxSqlDialect.ReadBool(reader["is_protected"], false),
                Active = BlackBoxSqlDialect.ReadBool(reader["active"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        #endregion
    }
}
