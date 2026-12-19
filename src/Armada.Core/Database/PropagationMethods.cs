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
    /// Propagations and their targets, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class PropagationMethods : IPropagationMethods
    {
        private const string _Table = PropagationsSchema.Table;
        private const string _Columns = "id, tenant_id, release_id, source_vessel_id, source_vessel_name, version, state, message, cause_lineage_id, root_lineage_id, hop, depth, batch_width, employee_id, revision_id, executive_id, user_id, target_count, left_for_person_count, created_utc, last_update_utc, completed_utc";
        private const string _Parameters = "@id, @tenant_id, @release_id, @source_vessel_id, @source_vessel_name, @version, @state, @message, @cause_lineage_id, @root_lineage_id, @hop, @depth, @batch_width, @employee_id, @revision_id, @executive_id, @user_id, @target_count, @left_for_person_count, @created_utc, @last_update_utc, @completed_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal PropagationMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateAsync(Propagation propagation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(propagation);
            bool created = false;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                // One release has one propagation. The loser of a race inserts nothing and reads the winner's.
                created = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES (" + _Parameters + ") ON CONFLICT (release_id) DO NOTHING;", cmd => Bind(cmd, propagation), token).ConfigureAwait(false) > 0;
                if (!created) return;
                foreach (string package in propagation.Packages.Distinct(StringComparer.Ordinal))
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + PropagationsSchema.PackagesTable + " (propagation_id, package_name) VALUES (@propagation_id, @package_name);", cmd =>
                    {
                        _Sql.Add(cmd, "@propagation_id", propagation.Id);
                        _Sql.Add(cmd, "@package_name", package);
                    }, token).ConfigureAwait(false);
                }

                foreach (PropagationTarget target in propagation.Targets)
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + PropagationsSchema.TargetsTable + " (propagation_id, vessel_id, tenant_id, vessel_name, position, batch, state, hold_reason, message, uses, lineage_id, fleet_action_run_id, voyage_id, created_utc, last_update_utc, completed_utc) VALUES (@propagation_id, @vessel_id, @tenant_id, @vessel_name, @position, @batch, @state, @hold_reason, @message, @uses, @lineage_id, @fleet_action_run_id, @voyage_id, @created_utc, @last_update_utc, @completed_utc);", cmd => BindTarget(cmd, target), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return created;
        }

        /// <inheritdoc />
        public Task UpdateAsync(Propagation propagation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(propagation);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + _Table + " SET state = @state, message = @message, left_for_person_count = @left_for_person_count, last_update_utc = @last_update_utc, completed_utc = @completed_utc WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@state", propagation.State.ToString());
                _Sql.Add(cmd, "@message", propagation.Message);
                _Sql.Add(cmd, "@left_for_person_count", propagation.LeftForPersonCount);
                _Sql.AddDate(cmd, "@last_update_utc", propagation.LastUpdateUtc);
                _Sql.AddDate(cmd, "@completed_utc", propagation.CompletedUtc);
                _Sql.Add(cmd, "@id", propagation.Id);
            }, token), token);
        }

        /// <inheritdoc />
        public Task UpdateTargetAsync(PropagationTarget target, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(target);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "UPDATE " + PropagationsSchema.TargetsTable + " SET state = @state, hold_reason = @hold_reason, message = @message, lineage_id = @lineage_id, fleet_action_run_id = @fleet_action_run_id, voyage_id = @voyage_id, last_update_utc = @last_update_utc, completed_utc = @completed_utc"
                + " WHERE propagation_id = @propagation_id AND vessel_id = @vessel_id;", cmd =>
            {
                _Sql.Add(cmd, "@state", target.State.ToString());
                _Sql.Add(cmd, "@hold_reason", target.HoldReason?.ToString());
                _Sql.Add(cmd, "@message", target.Message);
                _Sql.Add(cmd, "@lineage_id", target.LineageId);
                _Sql.Add(cmd, "@fleet_action_run_id", target.FleetActionRunId);
                _Sql.Add(cmd, "@voyage_id", target.VoyageId);
                _Sql.AddDate(cmd, "@last_update_utc", target.LastUpdateUtc);
                _Sql.AddDate(cmd, "@completed_utc", target.CompletedUtc);
                _Sql.Add(cmd, "@propagation_id", target.PropagationId);
                _Sql.Add(cmd, "@vessel_id", target.VesselId);
            }, token), token);
        }

        /// <inheritdoc />
        public Task<Propagation?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            return ReadOneAsync("id", tenantId, id, token);
        }

        /// <inheritdoc />
        public Task<Propagation?> ReadByReleaseAsync(string tenantId, string releaseId, CancellationToken token = default)
        {
            return ReadOneAsync("release_id", tenantId, releaseId, token);
        }

        /// <inheritdoc />
        public async Task<List<Propagation>> ListOpenAsync(int limit, CancellationToken token = default)
        {
            List<Propagation> open = await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE state = 'Open' ORDER BY created_utc, id" + _Sql.Page(0, limit) + ";", null, FromReader, token).ConfigureAwait(false);
            foreach (Propagation propagation in open) await FillAsync(propagation, token).ConfigureAwait(false);
            return open;
        }

        /// <inheritdoc />
        public async Task<PropagationTarget?> FindTargetByLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return (await _Sql.QueryAsync("SELECT * FROM " + PropagationsSchema.TargetsTable + " WHERE lineage_id = @lineage_id;", cmd => _Sql.Add(cmd, "@lineage_id", lineageId), TargetFromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Propagation>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? releaseId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (tenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            if (!String.IsNullOrWhiteSpace(query.Status)) conditions.Add("state = @state");
            if (releaseId != null) conditions.Add("release_id = @release_id");
            if (!String.IsNullOrEmpty(query.VesselId)) conditions.Add("source_vessel_id = @vessel_id");
            if (!String.IsNullOrEmpty(query.Employee)) conditions.Add("employee_id = @employee_id");
            if (!String.IsNullOrEmpty(query.UserId)) conditions.Add("user_id = @user_id");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
                if (!String.IsNullOrWhiteSpace(query.Status)) _Sql.Add(cmd, "@state", query.Status!.Trim());
                if (releaseId != null) _Sql.Add(cmd, "@release_id", releaseId);
                if (!String.IsNullOrEmpty(query.VesselId)) _Sql.Add(cmd, "@vessel_id", query.VesselId);
                if (!String.IsNullOrEmpty(query.Employee)) _Sql.Add(cmd, "@employee_id", query.Employee);
                if (!String.IsNullOrEmpty(query.UserId)) _Sql.Add(cmd, "@user_id", query.UserId);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<Propagation> page = total <= query.Offset ? new List<Propagation>() : await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            foreach (Propagation propagation in page) propagation.Packages = await PackagesAsync(propagation.Id, token).ConfigureAwait(false);
            return EnumerationResult<Propagation>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Propagation>> EnumerateLeftAsync(EnumerationQuery query, string? tenantId, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string> { "left_for_person_count > 0" };
            if (userId != null) conditions.Add("user_id = @left_user_id");
            Dictionary<string, string> excluded = new Dictionary<string, string>();
            string? exclusion = ExcludedIds.Condition("id", query.ExcludeIds, (name, value) => excluded[name] = value);
            if (exclusion != null) conditions.Add(exclusion);
            string where = " " + SqlPaging.Where(query, tenantId, conditions);
            Action<DbCommand> bind = cmd =>
            {
                SqlPaging.Bind(_Sql, cmd, query, tenantId);
                if (userId != null) _Sql.Add(cmd, "@left_user_id", userId);
                foreach (KeyValuePair<string, string> id in excluded) _Sql.Add(cmd, id.Key, id.Value);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<Propagation> page = total <= query.Offset ? new List<Propagation>() : await _Sql.QueryAsync("SELECT * FROM " + _Table + where + " ORDER BY created_utc DESC, id DESC" + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            foreach (Propagation propagation in page) await FillAsync(propagation, token).ConfigureAwait(false);
            return EnumerationResult<Propagation>.Create(query, page, total);
        }

        private async Task<Propagation?> ReadOneAsync(string column, string tenantId, string value, CancellationToken token)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(value));
            Propagation? propagation = (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND " + column + " = @value;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@value", value);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
            if (propagation != null) await FillAsync(propagation, token).ConfigureAwait(false);
            return propagation;
        }

        private async Task FillAsync(Propagation propagation, CancellationToken token)
        {
            propagation.Packages = await PackagesAsync(propagation.Id, token).ConfigureAwait(false);
            propagation.Targets = await _Sql.QueryAsync("SELECT * FROM " + PropagationsSchema.TargetsTable + " WHERE propagation_id = @id ORDER BY position, vessel_id;", cmd => _Sql.Add(cmd, "@id", propagation.Id), TargetFromReader, token).ConfigureAwait(false);
        }

        private Task<List<string>> PackagesAsync(string id, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT package_name FROM " + PropagationsSchema.PackagesTable + " WHERE propagation_id = @id ORDER BY package_name;", cmd => _Sql.Add(cmd, "@id", id), reader => reader["package_name"].ToString()!, token);
        }

        private void Bind(DbCommand cmd, Propagation propagation)
        {
            _Sql.Add(cmd, "@id", propagation.Id);
            _Sql.Add(cmd, "@tenant_id", propagation.TenantId);
            _Sql.Add(cmd, "@release_id", propagation.ReleaseId);
            _Sql.Add(cmd, "@source_vessel_id", propagation.SourceVesselId);
            _Sql.Add(cmd, "@source_vessel_name", propagation.SourceVesselName);
            _Sql.Add(cmd, "@version", propagation.Version);
            _Sql.Add(cmd, "@state", propagation.State.ToString());
            _Sql.Add(cmd, "@message", propagation.Message);
            _Sql.Add(cmd, "@cause_lineage_id", propagation.CauseLineageId);
            _Sql.Add(cmd, "@root_lineage_id", propagation.RootLineageId);
            _Sql.Add(cmd, "@hop", propagation.Hop);
            _Sql.Add(cmd, "@depth", propagation.Depth);
            _Sql.Add(cmd, "@batch_width", propagation.BatchWidth);
            _Sql.Add(cmd, "@employee_id", propagation.EmployeeId);
            _Sql.Add(cmd, "@revision_id", propagation.RevisionId);
            _Sql.Add(cmd, "@executive_id", propagation.ExecutiveId);
            _Sql.Add(cmd, "@user_id", propagation.UserId);
            _Sql.Add(cmd, "@target_count", propagation.TargetCount);
            _Sql.Add(cmd, "@left_for_person_count", propagation.LeftForPersonCount);
            _Sql.AddDate(cmd, "@created_utc", propagation.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", propagation.LastUpdateUtc);
            _Sql.AddDate(cmd, "@completed_utc", propagation.CompletedUtc);
        }

        private void BindTarget(DbCommand cmd, PropagationTarget target)
        {
            _Sql.Add(cmd, "@propagation_id", target.PropagationId);
            _Sql.Add(cmd, "@vessel_id", target.VesselId);
            _Sql.Add(cmd, "@tenant_id", target.TenantId);
            _Sql.Add(cmd, "@vessel_name", target.VesselName);
            _Sql.Add(cmd, "@position", target.Position);
            _Sql.Add(cmd, "@batch", target.Batch);
            _Sql.Add(cmd, "@state", target.State.ToString());
            _Sql.Add(cmd, "@hold_reason", target.HoldReason?.ToString());
            _Sql.Add(cmd, "@message", target.Message);
            _Sql.Add(cmd, "@uses", target.Uses);
            _Sql.Add(cmd, "@lineage_id", target.LineageId);
            _Sql.Add(cmd, "@fleet_action_run_id", target.FleetActionRunId);
            _Sql.Add(cmd, "@voyage_id", target.VoyageId);
            _Sql.AddDate(cmd, "@created_utc", target.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", target.LastUpdateUtc);
            _Sql.AddDate(cmd, "@completed_utc", target.CompletedUtc);
        }

        private Propagation FromReader(DbDataReader reader)
        {
            return new Propagation
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]) ?? "",
                SourceVesselId = BlackBoxSqlDialect.ReadString(reader["source_vessel_id"]) ?? "",
                SourceVesselName = BlackBoxSqlDialect.ReadString(reader["source_vessel_name"]) ?? "",
                Version = BlackBoxSqlDialect.ReadString(reader["version"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], PropagationStateEnum.Open),
                Message = BlackBoxSqlDialect.ReadString(reader["message"]),
                CauseLineageId = BlackBoxSqlDialect.ReadString(reader["cause_lineage_id"]) ?? "",
                RootLineageId = BlackBoxSqlDialect.ReadString(reader["root_lineage_id"]) ?? "",
                Hop = (int)BlackBoxSqlDialect.ReadLong(reader["hop"], 0),
                Depth = (int)BlackBoxSqlDialect.ReadLong(reader["depth"], 0),
                BatchWidth = (int)BlackBoxSqlDialect.ReadLong(reader["batch_width"], 0),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                TargetCount = (int)BlackBoxSqlDialect.ReadLong(reader["target_count"], 0),
                LeftForPersonCount = (int)BlackBoxSqlDialect.ReadLong(reader["left_for_person_count"], 0),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }

        private PropagationTarget TargetFromReader(DbDataReader reader)
        {
            return new PropagationTarget
            {
                PropagationId = BlackBoxSqlDialect.ReadString(reader["propagation_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                VesselName = BlackBoxSqlDialect.ReadString(reader["vessel_name"]) ?? "",
                Position = (int)BlackBoxSqlDialect.ReadLong(reader["position"], 0),
                Batch = (int)BlackBoxSqlDialect.ReadLong(reader["batch"], 0),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], PropagationTargetStateEnum.Waiting),
                HoldReason = BlackBoxSqlDialect.ReadNullableEnum<PropagationHoldReasonEnum>(reader["hold_reason"]),
                Message = BlackBoxSqlDialect.ReadString(reader["message"]),
                Uses = BlackBoxSqlDialect.ReadString(reader["uses"]) ?? "",
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                FleetActionRunId = BlackBoxSqlDialect.ReadString(reader["fleet_action_run_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }
    }
}
