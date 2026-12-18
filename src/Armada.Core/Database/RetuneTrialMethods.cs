namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Trials and shadow runs on both providers. The SQL is shared and the dialect supplies the rest. Thread safe.
    /// </summary>
    public sealed class RetuneTrialMethods : IRetuneTrialMethods
    {
        private const string Columns = "id, tenant_id, employee_id, kind, state, outcome, revision_id, revision_number, baseline_revision_id, origin, share_percent, window_missions, deadline_utc, "
            + "source_missions_json, pack_id, voyage_id, candidate_runs, candidate_passed, baseline_runs, baseline_passed, summary, started_by_user_id, started_by_employee_id, executive_id, "
            + "lineage_id, stopped_by_user_id, stopped_by_employee_id, reason, created_utc, finished_utc, last_update_utc";

        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        public RetuneTrialMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<RetuneTrial> CreateAsync(RetuneTrial trial, CancellationToken token = default)
        {
            if (trial == null) throw new ArgumentNullException(nameof(trial));
            if (String.IsNullOrEmpty(trial.TenantId)) throw new ArgumentException("A trial needs a tenant.", nameof(trial));
            string values = String.Join(", ", Columns.Split(',').Select(c => "@" + c.Trim()));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) =>
                _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + RetuneTrialsSchema.Table + " (" + Columns + ") VALUES (" + values + ");", cmd => Bind(cmd, trial), token), token).ConfigureAwait(false);
            return trial;
        }

        /// <inheritdoc />
        public async Task<bool> UpdateAsync(RetuneTrial trial, CancellationToken token = default)
        {
            if (trial == null) throw new ArgumentNullException(nameof(trial));
            trial.LastUpdateUtc = DateTime.UtcNow;
            string sets = String.Join(", ", Columns.Split(',').Select(c => c.Trim()).Where(c => c != "id" && c != "tenant_id").Select(c => c + " = @" + c));
            int written = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                written = await _Sql.ExecuteAsync(conn, tx, "UPDATE " + RetuneTrialsSchema.Table + " SET " + sets + " WHERE id = @id AND tenant_id = @tenant_id;", cmd => Bind(cmd, trial), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return written == 1;
        }

        /// <inheritdoc />
        public async Task<RetuneTrial?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            List<RetuneTrial> rows = await _Sql.QueryAsync("SELECT * FROM " + RetuneTrialsSchema.Table + " WHERE id = @id AND tenant_id = @tenant_id;", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<RetuneTrial?> ReadByVoyageAsync(string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) return null;
            List<RetuneTrial> rows = await _Sql.QueryAsync("SELECT * FROM " + RetuneTrialsSchema.Table + " WHERE voyage_id = @voyage_id;",
                cmd => _Sql.Add(cmd, "@voyage_id", voyageId), FromReader, token).ConfigureAwait(false);
            return rows.FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<RetuneTrial>> EnumerateRunningAsync(CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + RetuneTrialsSchema.Table + " WHERE state = @state ORDER BY created_utc ASC;",
                cmd => _Sql.Add(cmd, "@state", RetuneTrialStateEnum.Running.ToString()), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<RetuneTrial>> EnumerateAsync(string tenantId, IReadOnlyCollection<string>? employeeIds, RetuneTrialKindEnum? kind, RetuneTrialStateEnum? state, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (query == null) throw new ArgumentNullException(nameof(query));
            List<string> ids = employeeIds?.ToList() ?? new List<string>();
            query.BindTo(tenantId, String.Join(",", ids), kind?.ToString(), state?.ToString());
            if (employeeIds != null && ids.Count == 0) return EnumerationResult<RetuneTrial>.Create(query, new List<RetuneTrial>(), 0);
            string where = " WHERE tenant_id = @tenant_id";
            if (employeeIds != null) where += " AND employee_id IN (" + String.Join(", ", ids.Select((_, i) => "@e" + i)) + ")";
            if (kind.HasValue) where += " AND kind = @kind";
            if (state.HasValue) where += " AND state = @state";
            if (query.CreatedAfter.HasValue) where += " AND created_utc > @created_after";
            if (query.CreatedBefore.HasValue) where += " AND created_utc < @created_before";
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                for (int i = 0; i < ids.Count; i++) _Sql.Add(cmd, "@e" + i, ids[i]);
                if (kind.HasValue) _Sql.Add(cmd, "@kind", kind.Value.ToString());
                if (state.HasValue) _Sql.Add(cmd, "@state", state.Value.ToString());
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + RetuneTrialsSchema.Table + where + ";", bind, token).ConfigureAwait(false);
            List<RetuneTrial> page = await _Sql.QueryAsync("SELECT * FROM " + RetuneTrialsSchema.Table + where + " ORDER BY created_utc "
                + (query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC") + ", id" + _Sql.Page(query.Offset, query.Limit) + ";", bind, FromReader, token).ConfigureAwait(false);
            return EnumerationResult<RetuneTrial>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<long> CountReplaysSinceAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<RetuneTrial> runs = await _Sql.QueryAsync("SELECT * FROM " + RetuneTrialsSchema.Table + " WHERE tenant_id = @tenant_id AND kind = @kind AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@kind", RetuneTrialKindEnum.Shadow.ToString());
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, FromReader, token).ConfigureAwait(false);
            return runs.Sum(r => (long)Math.Max(r.SourceMissionIds.Count, r.CandidateRuns));
        }

        private void Bind(DbCommand cmd, RetuneTrial trial)
        {
            _Sql.Add(cmd, "@id", trial.Id);
            _Sql.Add(cmd, "@tenant_id", trial.TenantId);
            _Sql.Add(cmd, "@employee_id", trial.EmployeeId);
            _Sql.Add(cmd, "@kind", trial.Kind.ToString());
            _Sql.Add(cmd, "@state", trial.State.ToString());
            _Sql.Add(cmd, "@outcome", trial.Outcome?.ToString());
            _Sql.Add(cmd, "@revision_id", trial.RevisionId);
            _Sql.Add(cmd, "@revision_number", trial.RevisionNumber);
            _Sql.Add(cmd, "@baseline_revision_id", trial.BaselineRevisionId);
            _Sql.Add(cmd, "@origin", trial.Origin.ToString());
            _Sql.Add(cmd, "@share_percent", trial.SharePercent);
            _Sql.Add(cmd, "@window_missions", trial.WindowMissions);
            _Sql.AddDate(cmd, "@deadline_utc", trial.DeadlineUtc);
            _Sql.Add(cmd, "@source_missions_json", trial.SourceMissionIds.Count == 0 ? null : JsonSerializer.Serialize(trial.SourceMissionIds));
            _Sql.Add(cmd, "@pack_id", trial.PackId);
            _Sql.Add(cmd, "@voyage_id", trial.VoyageId);
            _Sql.Add(cmd, "@candidate_runs", trial.CandidateRuns);
            _Sql.Add(cmd, "@candidate_passed", trial.CandidatePassed);
            _Sql.Add(cmd, "@baseline_runs", trial.BaselineRuns);
            _Sql.Add(cmd, "@baseline_passed", trial.BaselinePassed);
            _Sql.Add(cmd, "@summary", trial.Summary);
            _Sql.Add(cmd, "@started_by_user_id", trial.StartedByUserId);
            _Sql.Add(cmd, "@started_by_employee_id", trial.StartedByEmployeeId);
            _Sql.Add(cmd, "@executive_id", trial.ExecutiveId);
            _Sql.Add(cmd, "@lineage_id", trial.LineageId);
            _Sql.Add(cmd, "@stopped_by_user_id", trial.StoppedByUserId);
            _Sql.Add(cmd, "@stopped_by_employee_id", trial.StoppedByEmployeeId);
            _Sql.Add(cmd, "@reason", trial.Reason);
            _Sql.AddDate(cmd, "@created_utc", trial.CreatedUtc);
            _Sql.AddDate(cmd, "@finished_utc", trial.FinishedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", trial.LastUpdateUtc);
        }

        private RetuneTrial FromReader(DbDataReader reader)
        {
            string? sources = BlackBoxSqlDialect.ReadString(reader["source_missions_json"]);
            return new RetuneTrial
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                EmployeeId = reader["employee_id"].ToString()!,
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], RetuneTrialKindEnum.Trial),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], RetuneTrialStateEnum.Running),
                Outcome = BlackBoxSqlDialect.ReadNullableEnum<RetuneTrialOutcomeEnum>(reader["outcome"]),
                RevisionId = reader["revision_id"].ToString()!,
                RevisionNumber = (int)BlackBoxSqlDialect.ReadLong(reader["revision_number"], 0),
                BaselineRevisionId = BlackBoxSqlDialect.ReadString(reader["baseline_revision_id"]),
                Origin = BlackBoxSqlDialect.ReadEnum(reader["origin"], EmployeeRevisionOriginEnum.SelfInitiated),
                SharePercent = (int)BlackBoxSqlDialect.ReadLong(reader["share_percent"], 20),
                WindowMissions = (int)BlackBoxSqlDialect.ReadLong(reader["window_missions"], 10),
                DeadlineUtc = _Sql.ReadDate(reader["deadline_utc"]),
                SourceMissionIds = sources == null ? new List<string>() : JsonSerializer.Deserialize<List<string>>(sources) ?? new List<string>(),
                PackId = BlackBoxSqlDialect.ReadString(reader["pack_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                CandidateRuns = (int)BlackBoxSqlDialect.ReadLong(reader["candidate_runs"], 0),
                CandidatePassed = (int)BlackBoxSqlDialect.ReadLong(reader["candidate_passed"], 0),
                BaselineRuns = (int)BlackBoxSqlDialect.ReadLong(reader["baseline_runs"], 0),
                BaselinePassed = (int)BlackBoxSqlDialect.ReadLong(reader["baseline_passed"], 0),
                Summary = BlackBoxSqlDialect.ReadString(reader["summary"]),
                StartedByUserId = BlackBoxSqlDialect.ReadString(reader["started_by_user_id"]),
                StartedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["started_by_employee_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                StoppedByUserId = BlackBoxSqlDialect.ReadString(reader["stopped_by_user_id"]),
                StoppedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["stopped_by_employee_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                FinishedUtc = _Sql.ReadDate(reader["finished_utc"]),
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
