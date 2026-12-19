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
    /// Registries and the packages vessels publish to them. The same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class RegistryMethods : IRegistryMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal RegistryMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<PackageRegistry> CreateAsync(PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            SqlRow row = RowOf(registry);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, row.Insert(RegistriesSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
                await WritePackagesAsync(conn, tx, registry, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return registry;
        }

        /// <inheritdoc />
        public async Task<PackageRegistry> UpdateAsync(PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(registry);
            registry.LastUpdateUtc = DateTime.UtcNow;
            SqlRow row = RowOf(registry);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                if (await _Sql.ExecuteAsync(conn, tx, row.Update(RegistriesSchema.Table, null, "id", "tenant_id"), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false) == 0) return;
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + RegistriesSchema.PackagesTable + " WHERE registry_id = @id;", cmd => _Sql.Add(cmd, "@id", registry.Id), token).ConfigureAwait(false);
                await WritePackagesAsync(conn, tx, registry, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return registry;
        }

        /// <inheritdoc />
        public async Task<bool> SetKeyStateAsync(string id, RegistryKeyStateEnum state, string? reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx,
                "UPDATE " + RegistriesSchema.Table + " SET key_state = @state, key_suspect_reason = @reason, last_update_utc = @now WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@state", state.ToString());
                    _Sql.Add(cmd, "@reason", reason);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task<PackageRegistry?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await SelectAsync("WHERE tenant_id = @tenant_id AND id = @id", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@id", id);
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<PackageRegistry?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            return (await SelectAsync("WHERE tenant_id = @tenant_id AND name = @name", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@name", name);
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + RegistriesSchema.Table + " WHERE tenant_id = @tenant_id AND id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@id", id);
                }, token).ConfigureAwait(false);
                if (deleted > 0) await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + RegistriesSchema.PackagesTable + " WHERE registry_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public async Task<List<PackageRegistry>> EnumerateForVesselAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            List<PackageRegistry> found = await SelectAsync("WHERE tenant_id = @tenant_id AND id IN (SELECT registry_id FROM " + RegistriesSchema.PackagesTable + " WHERE vessel_id = @vessel_id) ORDER BY name", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@vessel_id", vesselId);
            }, token).ConfigureAwait(false);
            foreach (PackageRegistry registry in found) registry.Packages = registry.Packages.Where(p => p.VesselId == vesselId).ToList();
            return found;
        }

        /// <inheritdoc />
        public Task<List<PackageRegistry>> EnumerateWithExpiryAsync(string? tenantId, CancellationToken token = default)
        {
            return SelectAsync("WHERE key_expires_utc IS NOT NULL" + (tenantId == null ? "" : " AND tenant_id = @tenant_id") + " ORDER BY key_expires_utc, id", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<PackageRegistry>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            string where = SqlPaging.Where(query, tenantId, null);
            Action<DbCommand> bind = cmd => SqlPaging.Bind(_Sql, cmd, query, tenantId);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + RegistriesSchema.Table + " " + where + ";", bind, token).ConfigureAwait(false);
            List<PackageRegistry> page = total <= query.Offset ? new List<PackageRegistry>() : await SelectAsync(where + SqlPaging.Order(_Sql, query), bind, token).ConfigureAwait(false);
            return EnumerationResult<PackageRegistry>.Create(query, page, total);
        }

        private async Task<List<PackageRegistry>> SelectAsync(string clause, Action<DbCommand> bind, CancellationToken token)
        {
            List<PackageRegistry> registries = await _Sql.QueryAsync("SELECT * FROM " + RegistriesSchema.Table + " " + clause + ";", bind, ReadPackageRegistry, token).ConfigureAwait(false);
            foreach (PackageRegistry registry in registries)
            {
                registry.Packages = await _Sql.QueryAsync("SELECT * FROM " + RegistriesSchema.PackagesTable + " WHERE registry_id = @id ORDER BY vessel_id, package;",
                    cmd => _Sql.Add(cmd, "@id", registry.Id), ReadRegistryPackage, token).ConfigureAwait(false);
            }

            return registries;
        }

        private async Task WritePackagesAsync(DbConnection conn, DbTransaction tx, PackageRegistry registry, CancellationToken token)
        {
            foreach (RegistryPackage package in registry.Packages)
            {
                package.RegistryId = registry.Id;
                package.TenantId = registry.TenantId;
                SqlRow row = RowOf(package);
                await _Sql.ExecuteAsync(conn, tx, row.Insert(RegistriesSchema.PackagesTable), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
            }
        }

        private static SqlRow RowOf(PackageRegistry registry)
        {
            return new SqlRow()
                .Value("id", registry.Id)
                .Value("tenant_id", registry.TenantId)
                .Value("name", registry.Name)
                .Value("kind", registry.Kind.ToString())
                .Value("url", registry.Url)
                .Value("publish_url", registry.PublishUrl)
                .Value("key_page_url", registry.KeyPageUrl)
                .Value("secret_id", registry.SecretId)
                .Value("key_reach", registry.KeyReach)
                .Date("key_issued_utc", registry.KeyIssuedUtc)
                .Date("key_expires_utc", registry.KeyExpiresUtc)
                .Value("key_state", registry.KeyState.ToString())
                .Value("key_suspect_reason", registry.KeySuspectReason)
                .Flag("brokered", registry.Brokered)
                .Flag("enabled", registry.Enabled)
                .Date("created_utc", registry.CreatedUtc)
                .Date("last_update_utc", registry.LastUpdateUtc);
        }

        private PackageRegistry ReadPackageRegistry(DbDataReader reader)
        {
            return new PackageRegistry
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], RegistryKindEnum.NuGet),
                Url = BlackBoxSqlDialect.ReadString(reader["url"]) ?? "",
                PublishUrl = BlackBoxSqlDialect.ReadString(reader["publish_url"]),
                KeyPageUrl = BlackBoxSqlDialect.ReadString(reader["key_page_url"]),
                SecretId = BlackBoxSqlDialect.ReadString(reader["secret_id"]),
                KeyReach = BlackBoxSqlDialect.ReadString(reader["key_reach"]),
                KeyIssuedUtc = _Sql.ReadDate(reader["key_issued_utc"]),
                KeyExpiresUtc = _Sql.ReadDate(reader["key_expires_utc"]),
                KeyState = BlackBoxSqlDialect.ReadEnum(reader["key_state"], RegistryKeyStateEnum.Unknown),
                KeySuspectReason = BlackBoxSqlDialect.ReadString(reader["key_suspect_reason"]),
                Brokered = BlackBoxSqlDialect.ReadBool(reader["brokered"], false),
                Enabled = BlackBoxSqlDialect.ReadBool(reader["enabled"], false),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        private static SqlRow RowOf(RegistryPackage package)
        {
            return new SqlRow()
                .Value("registry_id", package.RegistryId)
                .Value("vessel_id", package.VesselId)
                .Value("tenant_id", package.TenantId)
                .Value("package", package.Package)
                .Value("artifact_pattern", package.ArtifactPattern)
                .Value("publish_command", package.PublishCommand)
                .Value("install_command", package.InstallCommand)
                .Value("withdraw_command", package.WithdrawCommand)
                .Value("platforms", package.Platforms);
        }

        private RegistryPackage ReadRegistryPackage(DbDataReader reader)
        {
            return new RegistryPackage
            {
                RegistryId = BlackBoxSqlDialect.ReadString(reader["registry_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Package = BlackBoxSqlDialect.ReadString(reader["package"]) ?? "",
                ArtifactPattern = BlackBoxSqlDialect.ReadString(reader["artifact_pattern"]) ?? "",
                PublishCommand = BlackBoxSqlDialect.ReadString(reader["publish_command"]),
                InstallCommand = BlackBoxSqlDialect.ReadString(reader["install_command"]),
                WithdrawCommand = BlackBoxSqlDialect.ReadString(reader["withdraw_command"]),
                Platforms = BlackBoxSqlDialect.ReadString(reader["platforms"])
            };
        }
    }
}
