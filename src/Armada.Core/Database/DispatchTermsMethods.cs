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
    /// Dispatch terms persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class DispatchTermsMethods : IDispatchTermsMethods
    {
        // Blocked work waits for a person and takes no captain, so it does not use up the limit.
        private static readonly string _RunningStatuses = String.Join(", ", new[]
        {
            MissionStatusEnum.Pending, MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Verifying, MissionStatusEnum.Testing, MissionStatusEnum.Review
        }.Select(s => "'" + s + "'"));

        private static readonly string _StartedStatuses = String.Join(", ", new[]
        {
            MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Verifying, MissionStatusEnum.Testing, MissionStatusEnum.Review
        }.Select(s => "'" + s + "'"));

        private readonly BlackBoxSqlDialect _Sql;

        internal DispatchTermsMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<string> CreateSetAsync(string? tenantId, IReadOnlyCollection<string> captainIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(captainIds);
            string id = Constants.IdGenerator.GenerateKSortable(Constants.AllowedCaptainSetIdPrefix, 24);
            DateTime now = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (string captainId in captainIds.Distinct(StringComparer.Ordinal))
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO allowed_captains (set_id, captain_id, tenant_id, created_utc) VALUES (@set_id, @captain_id, @tenant_id, @created_utc);", cmd =>
                    {
                        _Sql.Add(cmd, "@set_id", id);
                        _Sql.Add(cmd, "@captain_id", captainId);
                        _Sql.Add(cmd, "@tenant_id", tenantId);
                        _Sql.AddDate(cmd, "@created_utc", now);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return id;
        }

        /// <inheritdoc />
        public Task<List<string>> ReadSetAsync(string setId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(setId)) throw new ArgumentNullException(nameof(setId));
            return _Sql.QueryAsync("SELECT captain_id FROM allowed_captains WHERE set_id = @set_id ORDER BY captain_id;", cmd => _Sql.Add(cmd, "@set_id", setId), reader => reader["captain_id"].ToString()!, token);
        }

        /// <inheritdoc />
        public Task ApplyToMissionAsync(string missionId, DispatchTerms terms, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(terms);
            return UpdateAsync(missionId, "requested_by_employee_id = @requested_by, allowed_captain_set_id = COALESCE(@set_id, allowed_captain_set_id), landing_held = CASE WHEN @held = 1 THEN 1 ELSE landing_held END", "", cmd =>
            {
                _Sql.Add(cmd, "@requested_by", terms.RequestedByEmployeeId);
                _Sql.Add(cmd, "@set_id", terms.AllowedCaptainSetId);
                _Sql.Add(cmd, "@held", terms.LandingHeld ? 1 : 0);
            }, token);
        }

        /// <inheritdoc />
        public Task ClearAllowedSetAsync(string missionId, CancellationToken token = default)
        {
            return UpdateAsync(missionId, "allowed_captain_set_id = NULL", "", null, token);
        }

        /// <inheritdoc />
        public async Task<bool> ReleaseLandingAsync(string missionId, string? releasedBy, DateTime releasedUtc, CancellationToken token = default)
        {
            return await UpdateAsync(missionId, "landing_released_utc = @at, landing_released_by = @by", " AND landing_held = 1", cmd =>
            {
                _Sql.AddDate(cmd, "@at", releasedUtc);
                _Sql.Add(cmd, "@by", releasedBy);
            }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public Task MarkLandingProposedAsync(string missionId, DateTime proposedUtc, CancellationToken token = default)
        {
            return UpdateAsync(missionId, "landing_proposed_utc = @at", "", cmd => _Sql.AddDate(cmd, "@at", proposedUtc), token);
        }

        /// <inheritdoc />
        public Task<long> CountRunningAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.ScalarLongAsync("SELECT COUNT(DISTINCT COALESCE(voyage_id, id)) FROM missions WHERE requested_by_employee_id = @employee_id AND tenant_id = @tenant_id AND status IN (" + _RunningStatuses + ");", cmd =>
            {
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<DispatchRunningMission>> EnumerateStartedAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync("SELECT id, voyage_id FROM missions WHERE requested_by_employee_id = @employee_id AND tenant_id = @tenant_id AND status IN (" + _StartedStatuses + ") ORDER BY created_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@employee_id", employeeId);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, reader => new DispatchRunningMission
            {
                MissionId = reader["id"].ToString()!,
                VoyageId = reader["voyage_id"] == DBNull.Value ? null : reader["voyage_id"].ToString()
            }, token);
        }

        private async Task<int> UpdateAsync(string missionId, string set, string condition, Action<DbCommand>? bind, CancellationToken token)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE missions SET " + set + " WHERE id = @id" + condition + ";", cmd =>
                {
                    _Sql.Add(cmd, "@id", missionId);
                    bind?.Invoke(cmd);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed;
        }
    }
}
