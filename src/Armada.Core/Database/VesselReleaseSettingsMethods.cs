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
    /// How vessels are released, and the versions people let objectives write. The same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class VesselReleaseSettingsMethods : IVesselReleaseSettingsMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal VesselReleaseSettingsMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<VesselReleaseSettings?> ReadAsync(string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            VesselReleaseSettings? settings = (await _Sql.QueryAsync("SELECT * FROM " + VesselReleaseSettingsSchema.Table + " WHERE vessel_id = @id;", cmd => _Sql.Add(cmd, "@id", vesselId), ReadVesselReleaseSettings, token).ConfigureAwait(false)).FirstOrDefault();
            if (settings != null)
                settings.Locations = await _Sql.QueryAsync("SELECT * FROM " + VesselReleaseSettingsSchema.LocationsTable + " WHERE vessel_id = @id ORDER BY ordinal;", cmd => _Sql.Add(cmd, "@id", vesselId), ReadVersionLocation, token).ConfigureAwait(false);
            return settings;
        }

        /// <inheritdoc />
        public async Task<VesselReleaseSettings> SaveAsync(VesselReleaseSettings settings, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            settings.LastUpdateUtc = DateTime.UtcNow;
            SqlRow row = RowOf(settings);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (string table in new[] { VesselReleaseSettingsSchema.LocationsTable, VesselReleaseSettingsSchema.Table })
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE vessel_id = @id;", cmd => _Sql.Add(cmd, "@id", settings.VesselId), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, row.Insert(VesselReleaseSettingsSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
                for (int i = 0; i < settings.Locations.Count; i++)
                {
                    settings.Locations[i].VesselId = settings.VesselId;
                    settings.Locations[i].Ordinal = i;
                    SqlRow location = RowOf(settings.Locations[i]);
                    await _Sql.ExecuteAsync(conn, tx, location.Insert(VesselReleaseSettingsSchema.LocationsTable), cmd => location.Bind(_Sql, cmd), token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return settings;
        }

        /// <inheritdoc />
        public Task<List<ObjectiveVersionApproval>> EnumerateObjectiveVersionsAsync(string objectiveId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(objectiveId)) throw new ArgumentNullException(nameof(objectiveId));
            return _Sql.QueryAsync("SELECT * FROM " + ObjectiveVersionApprovalsSchema.Table + " WHERE objective_id = @id ORDER BY approved_utc, version;", cmd => _Sql.Add(cmd, "@id", objectiveId), ReadObjectiveVersionApproval, token);
        }

        /// <inheritdoc />
        public async Task<ObjectiveVersionApproval> SaveObjectiveVersionAsync(ObjectiveVersionApproval approval, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            SqlRow row = RowOf(approval);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await DeleteVersionAsync(conn, tx, approval.ObjectiveId, approval.Version, token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, row.Insert(ObjectiveVersionApprovalsSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return approval;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteObjectiveVersionAsync(string objectiveId, string version, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => deleted = await DeleteVersionAsync(conn, tx, objectiveId, version, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return deleted > 0;
        }

        private Task<int> DeleteVersionAsync(DbConnection conn, DbTransaction tx, string objectiveId, string version, CancellationToken token)
        {
            return _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + ObjectiveVersionApprovalsSchema.Table + " WHERE objective_id = @id AND version = @version;", cmd =>
            {
                _Sql.Add(cmd, "@id", objectiveId);
                _Sql.Add(cmd, "@version", version);
            }, token);
        }

        private static SqlRow RowOf(VesselReleaseSettings settings)
        {
            return new SqlRow()
                .Value("vessel_id", settings.VesselId)
                .Value("tenant_id", settings.TenantId)
                .Value("tag_pattern", settings.TagPattern)
                .Value("smoke_command", settings.SmokeCommand)
                .Value("changelog_path", settings.ChangelogPath)
                .Flag("guard_versions", settings.GuardVersions)
                .Date("last_update_utc", settings.LastUpdateUtc);
        }

        private VesselReleaseSettings ReadVesselReleaseSettings(DbDataReader reader)
        {
            return new VesselReleaseSettings
            {
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                TagPattern = BlackBoxSqlDialect.ReadString(reader["tag_pattern"]) ?? "",
                SmokeCommand = BlackBoxSqlDialect.ReadString(reader["smoke_command"]),
                ChangelogPath = BlackBoxSqlDialect.ReadString(reader["changelog_path"]),
                GuardVersions = BlackBoxSqlDialect.ReadBool(reader["guard_versions"], false),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        private static SqlRow RowOf(VersionLocation location)
        {
            return new SqlRow()
                .Value("vessel_id", location.VesselId)
                .Value("ordinal", location.Ordinal)
                .Value("path", location.Path)
                .Value("pattern", location.Pattern)
                .Value("description", location.Description);
        }

        private VersionLocation ReadVersionLocation(DbDataReader reader)
        {
            return new VersionLocation
            {
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                Ordinal = (int)BlackBoxSqlDialect.ReadLong(reader["ordinal"], 0),
                Path = BlackBoxSqlDialect.ReadString(reader["path"]) ?? "",
                Pattern = BlackBoxSqlDialect.ReadString(reader["pattern"]) ?? "",
                Description = BlackBoxSqlDialect.ReadString(reader["description"])
            };
        }

        private static SqlRow RowOf(ObjectiveVersionApproval approval)
        {
            return new SqlRow()
                .Value("objective_id", approval.ObjectiveId)
                .Value("tenant_id", approval.TenantId)
                .Value("version", approval.Version)
                .Value("approved_by_user_id", approval.ApprovedByUserId)
                .Date("approved_utc", approval.ApprovedUtc);
        }

        private ObjectiveVersionApproval ReadObjectiveVersionApproval(DbDataReader reader)
        {
            return new ObjectiveVersionApproval
            {
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                Version = BlackBoxSqlDialect.ReadString(reader["version"]) ?? "",
                ApprovedByUserId = BlackBoxSqlDialect.ReadString(reader["approved_by_user_id"]) ?? "",
                ApprovedUtc = _Sql.ReadDate(reader["approved_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
