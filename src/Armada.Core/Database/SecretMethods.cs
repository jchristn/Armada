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
        private const string _PlacementColumns = "provider, harbor_id, reference_key, reference_field, expires_utc, expiry_stage, lease_lifetime_seconds, lease_arguments, lease_revoke_command, lease_revoke_arguments, "
            + "lease_subject_provider, lease_subject_key, lease_audience, lease_scope, lease_revocation_url";
        private readonly BlackBoxSqlDialect _Sql;

        internal SecretMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Secret> CreateAsync(Secret secret, SecretValueChange? change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table
                    + " (id, tenant_id, name, kind, description, encrypted_value, value_preview, lookup_hash, created_by_user_id, value_set_by_user_id, value_set_utc, last_revealed_utc, created_utc, last_update_utc, " + _PlacementColumns + ") "
                    + "VALUES (@id, @tenant_id, @name, @kind, @description, @encrypted_value, @value_preview, @lookup_hash, @created_by_user_id, @value_set_by_user_id, @value_set_utc, @last_revealed_utc, @created_utc, @last_update_utc, @"
                    + _PlacementColumns.Replace(", ", ", @", StringComparison.Ordinal) + ");",
                    cmd => Bind(cmd, secret), token).ConfigureAwait(false);
                await AddChangeAsync(conn, tx, secret, change, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public async Task<Secret> UpdateAsync(Secret secret, SecretValueChange? change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            secret.LastUpdateUtc = DateTime.UtcNow;
            // The value columns are written only with a new value: a rename must not put back a value that was replaced meanwhile.
            string value = change == null ? "" : "encrypted_value = @encrypted_value, value_preview = @value_preview, lookup_hash = @lookup_hash, value_set_by_user_id = @value_set_by_user_id, value_set_utc = @value_set_utc, ";
            string placement = String.Join(", ", _PlacementColumns.Split(", ").Select(column => column + " = @" + column));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET name = @name, description = @description, " + value + placement + ", last_update_utc = @last_update_utc "
                    + "WHERE id = @id AND tenant_id = @tenant_id;", cmd => Bind(cmd, secret), token).ConfigureAwait(false);
                await AddChangeAsync(conn, tx, secret, change, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public Task MarkRevealedAsync(string id, DateTime revealedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET last_revealed_utc = @last_revealed_utc WHERE id = @id;", cmd =>
            {
                _Sql.AddDate(cmd, "@last_revealed_utc", revealedUtc);
                _Sql.Add(cmd, "@id", id);
            }, token), token);
        }

        /// <inheritdoc />
        public Task MarkExpiryStageAsync(string id, SecretExpiryStageEnum stage, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET expiry_stage = @expiry_stage WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@expiry_stage", stage.ToString());
                _Sql.Add(cmd, "@id", id);
            }, token), token);
        }

        /// <inheritdoc />
        public async Task<bool> ReplaceEncryptedAsync(string id, string expected, string encrypted, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (String.IsNullOrEmpty(expected)) throw new ArgumentNullException(nameof(expected));
            if (String.IsNullOrEmpty(encrypted)) throw new ArgumentNullException(nameof(encrypted));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET encrypted_value = @encrypted WHERE id = @id AND encrypted_value = @expected;", cmd =>
                {
                    _Sql.Add(cmd, "@encrypted", encrypted);
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@expected", expected);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public Task<List<Secret>> EnumerateAfterAsync(string? afterId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id > @id ORDER BY id" + _Sql.Page(0, Math.Clamp(limit, 1, 1000)) + ";", cmd => _Sql.Add(cmd, "@id", afterId ?? ""), FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<Secret>> EnumerateByHarborAsync(string tenantId, string harborId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(harborId)) throw new ArgumentNullException(nameof(harborId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND harbor_id = @harbor_id ORDER BY name;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@harbor_id", harborId);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<Secret>> EnumerateExpiringAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE expires_utc IS NOT NULL AND expires_utc <= @before ORDER BY expires_utc, id" + _Sql.Page(0, 1000) + ";", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), FromReader, token);
        }

        /// <inheritdoc />
        public Task<long> CountAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + " WHERE tenant_id = @tenant_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), token);
        }

        /// <inheritdoc />
        public Task<List<SecretValueChange>> ReadChangesAsync(string secretId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(secretId)) throw new ArgumentNullException(nameof(secretId));
            return _Sql.QueryAsync("SELECT * FROM " + SecretPlacementSchema.ChangesTable + " WHERE secret_id = @secret_id ORDER BY change_number DESC, secret_id" + _Sql.Page(0, Math.Clamp(limit, 1, 1000)) + ";",
                cmd => _Sql.Add(cmd, "@secret_id", secretId), reader => new SecretValueChange
                {
                    ChangeNumber = Convert.ToInt32(reader["change_number"]),
                    SetByUserId = BlackBoxSqlDialect.ReadString(reader["set_by_user_id"]),
                    HarborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"]),
                    SetUtc = _Sql.ReadDate(reader["set_utc"]) ?? DateTime.UtcNow
                }, token);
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
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + SecretPlacementSchema.ChangesTable + " WHERE secret_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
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
            _Sql.Add(cmd, "@provider", secret.Provider.ToString());
            _Sql.Add(cmd, "@harbor_id", secret.HarborId);
            _Sql.Add(cmd, "@reference_key", secret.ReferenceKey);
            _Sql.Add(cmd, "@reference_field", secret.ReferenceField);
            _Sql.AddDate(cmd, "@expires_utc", secret.ExpiresUtc);
            _Sql.Add(cmd, "@expiry_stage", secret.ExpiryStage.ToString());
            _Sql.Add(cmd, "@lease_lifetime_seconds", secret.Lease?.LifetimeSeconds);
            _Sql.Add(cmd, "@lease_arguments", Lines(secret.Lease?.Arguments));
            _Sql.Add(cmd, "@lease_revoke_command", secret.Lease?.RevokeCommand);
            _Sql.Add(cmd, "@lease_revoke_arguments", Lines(secret.Lease?.RevokeArguments));
            _Sql.Add(cmd, "@lease_subject_provider", secret.Lease?.SubjectProvider.ToString());
            _Sql.Add(cmd, "@lease_subject_key", secret.Lease?.SubjectKey);
            _Sql.Add(cmd, "@lease_audience", secret.Lease?.Audience);
            _Sql.Add(cmd, "@lease_scope", secret.Lease?.Scope);
            _Sql.Add(cmd, "@lease_revocation_url", secret.Lease?.RevocationUrl);
        }

        // An argument has no line breaks (SecretRules), so one column holds the list.
        private static string? Lines(List<string>? arguments)
        {
            return arguments == null || arguments.Count == 0 ? null : String.Join("\n", arguments);
        }

        private static List<string> FromLines(object value)
        {
            string? text = BlackBoxSqlDialect.ReadString(value);
            return String.IsNullOrEmpty(text) ? new List<string>() : text.Split('\n').ToList();
        }

        private async Task AddChangeAsync(DbConnection conn, DbTransaction tx, Secret secret, SecretValueChange? change, CancellationToken token)
        {
            if (change == null) return;
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + SecretPlacementSchema.ChangesTable + " (secret_id, change_number, tenant_id, set_by_user_id, harbor_id, set_utc) "
                + "VALUES (@secret_id, (SELECT COALESCE(MAX(change_number), 0) + 1 FROM " + SecretPlacementSchema.ChangesTable + " WHERE secret_id = @secret_id), @tenant_id, @set_by_user_id, @harbor_id, @set_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@secret_id", secret.Id);
                    _Sql.Add(cmd, "@tenant_id", secret.TenantId);
                    _Sql.Add(cmd, "@set_by_user_id", change.SetByUserId);
                    _Sql.Add(cmd, "@harbor_id", change.HarborId);
                    _Sql.AddDate(cmd, "@set_utc", change.SetUtc);
                }, token).ConfigureAwait(false);
        }

        private static SecretLeaseOptions? LeaseFrom(DbDataReader reader, SecretProviderEnum provider)
        {
            if (SecretReference.SourceOf(provider) != SecretSourceEnum.Leased) return null;
            SecretLeaseOptions lease = new SecretLeaseOptions
            {
                Arguments = FromLines(reader["lease_arguments"]),
                RevokeCommand = BlackBoxSqlDialect.ReadString(reader["lease_revoke_command"]),
                RevokeArguments = FromLines(reader["lease_revoke_arguments"]),
                SubjectProvider = BlackBoxSqlDialect.ReadEnum(reader["lease_subject_provider"], SecretProviderEnum.EnvironmentVariable),
                SubjectKey = BlackBoxSqlDialect.ReadString(reader["lease_subject_key"]),
                Audience = BlackBoxSqlDialect.ReadString(reader["lease_audience"]),
                Scope = BlackBoxSqlDialect.ReadString(reader["lease_scope"]),
                RevocationUrl = BlackBoxSqlDialect.ReadString(reader["lease_revocation_url"])
            };
            if (reader["lease_lifetime_seconds"] != DBNull.Value) lease.LifetimeSeconds = Convert.ToInt32(reader["lease_lifetime_seconds"]);
            return lease;
        }

        private Secret FromReader(DbDataReader reader)
        {
            string? encrypted = BlackBoxSqlDialect.ReadString(reader["encrypted_value"]);
            SecretProviderEnum provider = BlackBoxSqlDialect.ReadEnum(reader["provider"], SecretProviderEnum.Stored);
            string? harborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"]);
            DateTime? valueSetUtc = _Sql.ReadDate(reader["value_set_utc"]);
            return new Secret
            {
                Provider = provider,
                HarborId = harborId,
                ReferenceKey = BlackBoxSqlDialect.ReadString(reader["reference_key"]),
                ReferenceField = BlackBoxSqlDialect.ReadString(reader["reference_field"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                ExpiryStage = BlackBoxSqlDialect.ReadEnum(reader["expiry_stage"], SecretExpiryStageEnum.None),
                Lease = LeaseFrom(reader, provider),
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], SecretKindEnum.Other),
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                EncryptedValue = encrypted,
                HasValue = provider != SecretProviderEnum.Stored || (harborId == null ? !String.IsNullOrEmpty(encrypted) : valueSetUtc != null),
                ValuePreview = BlackBoxSqlDialect.ReadString(reader["value_preview"]),
                LookupHash = BlackBoxSqlDialect.ReadString(reader["lookup_hash"]),
                CreatedByUserId = BlackBoxSqlDialect.ReadString(reader["created_by_user_id"]),
                ValueSetByUserId = BlackBoxSqlDialect.ReadString(reader["value_set_by_user_id"]),
                ValueSetUtc = valueSetUtc,
                LastRevealedUtc = _Sql.ReadDate(reader["last_revealed_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
