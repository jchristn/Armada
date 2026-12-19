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
    using Armada.Core.Services.Publishing;

    /// <summary>
    /// The packages vessels publish and use, the same SQL for both providers. A dependency is matched with its publisher when it is read, so the order in which vessels are scanned does not matter. Thread safe.
    /// </summary>
    internal sealed class FleetDependencyMethods : IFleetDependencyMethods
    {
        // A vessel that a person deleted leaves with its name, so a row of it joins nothing. Two projects of one vessel may name
        // the same package, and then the publisher counts once.
        private const string _Select = "SELECT d.*, u.name AS vessel_name, p.vessel_id AS publisher_vessel_id, s.name AS publisher_vessel_name FROM " + FleetDependenciesSchema.Table + " d"
            + " JOIN (SELECT DISTINCT tenant_id, vessel_id, ecosystem, package_key FROM " + FleetDependenciesSchema.PackagesTable + ") p ON p.tenant_id = d.tenant_id AND p.ecosystem = d.ecosystem AND p.package_key = d.package_key AND p.vessel_id <> d.vessel_id"
            + " JOIN vessels u ON u.id = d.vessel_id JOIN vessels s ON s.id = p.vessel_id WHERE d.tenant_id = @tenant_id";
        private readonly BlackBoxSqlDialect _Sql;

        internal FleetDependencyMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task ReplaceForVesselAsync(string tenantId, string vesselId, IReadOnlyCollection<FleetPackage> packages, IReadOnlyCollection<FleetDependency> dependencies, DateTime scannedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            ArgumentNullException.ThrowIfNull(packages);
            ArgumentNullException.ThrowIfNull(dependencies);
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (string table in new[] { FleetDependenciesSchema.PackagesTable, FleetDependenciesSchema.Table, FleetDependenciesSchema.ScansTable })
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE vessel_id = @vessel_id;", cmd => _Sql.Add(cmd, "@vessel_id", vesselId), token).ConfigureAwait(false);
                foreach (FleetPackage package in packages)
                {
                    package.TenantId = tenantId;
                    package.VesselId = vesselId;
                    package.ScannedUtc = scannedUtc;
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + FleetDependenciesSchema.PackagesTable + " (tenant_id, vessel_id, ecosystem, package_name, package_key, package_version, manifest_path, scanned_utc) VALUES (@tenant_id, @vessel_id, @ecosystem, @package_name, @package_key, @package_version, @manifest_path, @scanned_utc);", cmd => BindPackage(cmd, package), token).ConfigureAwait(false);
                }

                foreach (FleetDependency dependency in dependencies)
                {
                    dependency.TenantId = tenantId;
                    dependency.VesselId = vesselId;
                    dependency.ScannedUtc = scannedUtc;
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + FleetDependenciesSchema.Table + " (tenant_id, vessel_id, ecosystem, package_name, package_key, version_spec, manifest_path, scanned_utc) VALUES (@tenant_id, @vessel_id, @ecosystem, @package_name, @package_key, @version_spec, @manifest_path, @scanned_utc);", cmd => BindDependency(cmd, dependency), token).ConfigureAwait(false);
                }

                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + FleetDependenciesSchema.ScansTable + " (vessel_id, tenant_id, scanned_utc) VALUES (@vessel_id, @tenant_id, @scanned_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@vessel_id", vesselId);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.AddDate(cmd, "@scanned_utc", scannedUtc);
                }, token).ConfigureAwait(false);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<FleetPackage>> ListPackagesAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return _Sql.QueryAsync("SELECT * FROM " + FleetDependenciesSchema.PackagesTable + " WHERE tenant_id = @tenant_id AND vessel_id = @vessel_id ORDER BY ecosystem, package_key, manifest_path;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@vessel_id", vesselId);
            }, PackageFromReader, token);
        }

        /// <inheritdoc />
        public Task<List<FleetDependency>> ListInternalAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync(_Select + " ORDER BY u.name, d.vessel_id, d.ecosystem, d.package_key, d.manifest_path, p.vessel_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), DependencyFromReader, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<FleetDependency>> EnumerateByFleetAsync(string tenantId, string fleetId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(fleetId)) throw new ArgumentNullException(nameof(fleetId));
            ArgumentNullException.ThrowIfNull(query);
            string source = _Select + " AND (u.fleet_id = @fleet_id OR s.fleet_id = @fleet_id)" + (String.IsNullOrEmpty(query.VesselId) ? "" : " AND (d.vessel_id = @vessel_id OR p.vessel_id = @vessel_id)");
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@fleet_id", fleetId);
                if (!String.IsNullOrEmpty(query.VesselId)) _Sql.Add(cmd, "@vessel_id", query.VesselId);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM (" + source + ") rows_of_fleet;", bind, token).ConfigureAwait(false);
            List<FleetDependency> page = await _Sql.QueryAsync(source + " ORDER BY u.name, d.vessel_id, d.ecosystem, d.package_key, d.manifest_path, p.vessel_id" + _Sql.Page(query.Offset, query.Limit) + ";", bind, DependencyFromReader, token).ConfigureAwait(false);
            return EnumerationResult<FleetDependency>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<DateTime?> ReadScannedAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT scanned_utc FROM " + FleetDependenciesSchema.ScansTable + " WHERE tenant_id = @tenant_id AND vessel_id = @vessel_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@vessel_id", vesselId);
            }, reader => _Sql.ReadDate(reader["scanned_utc"]), token).ConfigureAwait(false)).FirstOrDefault();
        }

        private void BindPackage(DbCommand cmd, FleetPackage package)
        {
            _Sql.Add(cmd, "@tenant_id", package.TenantId);
            _Sql.Add(cmd, "@vessel_id", package.VesselId);
            _Sql.Add(cmd, "@ecosystem", package.Ecosystem.ToString());
            _Sql.Add(cmd, "@package_name", package.Name);
            _Sql.Add(cmd, "@package_key", PackageNames.KeyOf(package.Ecosystem, package.Name));
            _Sql.Add(cmd, "@package_version", package.Version);
            _Sql.Add(cmd, "@manifest_path", package.ManifestPath);
            _Sql.AddDate(cmd, "@scanned_utc", package.ScannedUtc);
        }

        private void BindDependency(DbCommand cmd, FleetDependency dependency)
        {
            _Sql.Add(cmd, "@tenant_id", dependency.TenantId);
            _Sql.Add(cmd, "@vessel_id", dependency.VesselId);
            _Sql.Add(cmd, "@ecosystem", dependency.Ecosystem.ToString());
            _Sql.Add(cmd, "@package_name", dependency.PackageName);
            _Sql.Add(cmd, "@package_key", PackageNames.KeyOf(dependency.Ecosystem, dependency.PackageName));
            _Sql.Add(cmd, "@version_spec", dependency.VersionSpec);
            _Sql.Add(cmd, "@manifest_path", dependency.ManifestPath);
            _Sql.AddDate(cmd, "@scanned_utc", dependency.ScannedUtc);
        }

        private FleetPackage PackageFromReader(DbDataReader reader)
        {
            return new FleetPackage
            {
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                Ecosystem = BlackBoxSqlDialect.ReadEnum(reader["ecosystem"], PackageEcosystemEnum.NuGet),
                Name = BlackBoxSqlDialect.ReadString(reader["package_name"]) ?? "",
                Version = BlackBoxSqlDialect.ReadString(reader["package_version"]),
                ManifestPath = BlackBoxSqlDialect.ReadString(reader["manifest_path"]) ?? "",
                ScannedUtc = _Sql.ReadDate(reader["scanned_utc"]) ?? DateTime.UtcNow
            };
        }

        private FleetDependency DependencyFromReader(DbDataReader reader)
        {
            return new FleetDependency
            {
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                Ecosystem = BlackBoxSqlDialect.ReadEnum(reader["ecosystem"], PackageEcosystemEnum.NuGet),
                PackageName = BlackBoxSqlDialect.ReadString(reader["package_name"]) ?? "",
                VersionSpec = BlackBoxSqlDialect.ReadString(reader["version_spec"]),
                ManifestPath = BlackBoxSqlDialect.ReadString(reader["manifest_path"]) ?? "",
                ScannedUtc = _Sql.ReadDate(reader["scanned_utc"]) ?? DateTime.UtcNow,
                VesselName = BlackBoxSqlDialect.ReadString(reader["vessel_name"]),
                PublisherVesselId = BlackBoxSqlDialect.ReadString(reader["publisher_vessel_id"]),
                PublisherVesselName = BlackBoxSqlDialect.ReadString(reader["publisher_vessel_name"])
            };
        }
    }
}
