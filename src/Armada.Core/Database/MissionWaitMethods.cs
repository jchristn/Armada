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
    /// The waits of missions on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class MissionWaitMethods : IMissionWaitMethods
    {
        private const string _Columns = "mission_id, tenant_id, status, reference_id, captain_id, since_utc, dock_reclaimed_utc, manager_told_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal MissionWaitMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task SetAsync(MissionWait wait, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wait);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO mission_waits (" + _Columns + ") VALUES (@mission_id, @tenant_id, @status, @reference_id, @captain_id, @since_utc, @dock_reclaimed_utc, @manager_told_utc) ON CONFLICT (mission_id) DO UPDATE SET tenant_id = excluded.tenant_id, status = excluded.status, reference_id = excluded.reference_id, captain_id = excluded.captain_id, since_utc = excluded.since_utc, dock_reclaimed_utc = excluded.dock_reclaimed_utc, manager_told_utc = excluded.manager_told_utc;", cmd =>
                {
                    _Sql.Add(cmd, "@mission_id", wait.MissionId);
                    _Sql.Add(cmd, "@tenant_id", wait.TenantId);
                    _Sql.Add(cmd, "@status", wait.Status.ToString());
                    _Sql.Add(cmd, "@reference_id", wait.ReferenceId);
                    _Sql.Add(cmd, "@captain_id", wait.CaptainId);
                    _Sql.AddDate(cmd, "@since_utc", wait.SinceUtc);
                    _Sql.AddDate(cmd, "@dock_reclaimed_utc", wait.DockReclaimedUtc);
                    _Sql.AddDate(cmd, "@manager_told_utc", wait.ManagerToldUtc);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<MissionWait?> ReadAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM mission_waits WHERE mission_id = @mission;", cmd => _Sql.Add(cmd, "@mission", missionId), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<MissionWait>> EnumerateAsync(int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM mission_waits ORDER BY since_utc, mission_id " + _Sql.Page(0, limit) + ";", null, Map, token);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string missionId, CancellationToken token = default)
        {
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "DELETE FROM mission_waits WHERE mission_id = @mission;", cmd => _Sql.Add(cmd, "@mission", missionId), token), token);
        }

        private MissionWait Map(DbDataReader reader)
        {
            return new MissionWait
            {
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]) ?? String.Empty,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Status = BlackBoxSqlDialect.ReadEnum(reader["status"], MissionStatusEnum.WaitingForApproval),
                ReferenceId = BlackBoxSqlDialect.ReadString(reader["reference_id"]),
                CaptainId = BlackBoxSqlDialect.ReadString(reader["captain_id"]),
                SinceUtc = _Sql.ReadDate(reader["since_utc"]) ?? DateTime.MinValue,
                DockReclaimedUtc = _Sql.ReadDate(reader["dock_reclaimed_utc"]),
                ManagerToldUtc = _Sql.ReadDate(reader["manager_told_utc"])
            };
        }
    }
}
