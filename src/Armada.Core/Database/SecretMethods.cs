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
    /// Secrets in the vault, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class SecretMethods : ISecretMethods
    {
        private const string _Table = SecretsSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal SecretMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Secret> CreateAsync(Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table
                + " (id, tenant_id, name, kind, description, encrypted_value, value_preview, lookup_hash, created_by_user_id, value_set_by_user_id, value_set_utc, last_revealed_utc, created_utc, last_update_utc) "
                + "VALUES (@id, @tenant_id, @name, @kind, @description, @encrypted_value, @value_preview, @lookup_hash, @created_by_user_id, @value_set_by_user_id, @value_set_utc, @last_revealed_utc, @created_utc, @last_update_utc);",
                cmd => Bind(cmd, secret), token), token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public async Task<Secret> UpdateAsync(Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            secret.LastUpdateUtc = DateTime.UtcNow;
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table
                + " SET name = @name, description = @description, encrypted_value = @encrypted_value, value_preview = @value_preview, lookup_hash = @lookup_hash, "
                + "value_set_by_user_id = @value_set_by_user_id, value_set_utc = @value_set_utc, last_revealed_utc = @last_revealed_utc, last_update_utc = @last_update_utc "
                + "WHERE id = @id AND tenant_id = @tenant_id;", cmd => Bind(cmd, secret), token), token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public async Task<Secret?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Secret?> ReadByIdAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Secret?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND name = @name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<Secret>> ReadByLookupHashAsync(string lookupHash, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lookupHash)) throw new ArgumentNullException(nameof(lookupHash));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE lookup_hash = @lookup_hash;", cmd => _Sql.Add(cmd, "@lookup_hash", lookupHash), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + SecretsSchema.ScopesTable + " WHERE secret_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Secret>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<Secret> page = await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<Secret>.Create(query, page, total);
        }

        private void Bind(DbCommand cmd, Secret secret)
        {
            _Sql.Add(cmd, "@id", secret.Id);
            _Sql.Add(cmd, "@tenant_id", secret.TenantId);
            _Sql.Add(cmd, "@name", secret.Name);
            _Sql.Add(cmd, "@kind", secret.Kind.ToString());
            _Sql.Add(cmd, "@description", secret.Description);
            _Sql.Add(cmd, "@encrypted_value", secret.EncryptedValue);
            _Sql.Add(cmd, "@value_preview", secret.ValuePreview);
            _Sql.Add(cmd, "@lookup_hash", secret.LookupHash);
            _Sql.Add(cmd, "@created_by_user_id", secret.CreatedByUserId);
            _Sql.Add(cmd, "@value_set_by_user_id", secret.ValueSetByUserId);
            _Sql.AddDate(cmd, "@value_set_utc", secret.ValueSetUtc);
            _Sql.AddDate(cmd, "@last_revealed_utc", secret.LastRevealedUtc);
            _Sql.AddDate(cmd, "@created_utc", secret.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", secret.LastUpdateUtc);
        }

        private Secret FromReader(DbDataReader reader)
        {
            string? encrypted = BlackBoxSqlDialect.ReadString(reader["encrypted_value"]);
            return new Secret
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], SecretKindEnum.Other),
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                EncryptedValue = encrypted,
                HasValue = !String.IsNullOrEmpty(encrypted),
                ValuePreview = BlackBoxSqlDialect.ReadString(reader["value_preview"]),
                LookupHash = BlackBoxSqlDialect.ReadString(reader["lookup_hash"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                ValueSetByUserId = BlackBoxSqlDialect.ReadString(reader["value_set_by_user_id"]),
                ValueSetUtc = _Sql.ReadDate(reader["value_set_utc"]),
                LastRevealedUtc = _Sql.ReadDate(reader["last_revealed_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
