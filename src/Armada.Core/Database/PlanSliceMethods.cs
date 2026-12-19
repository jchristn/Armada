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
    /// Plan slices, the same SQL for both providers.
    /// </summary>
    internal sealed class PlanSliceMethods : IPlanSliceMethods
    {
        private const string _Table = PlanSlicesSchema.Table;
        // employee_id and duty are the slice's own. The revision is that of the mission that runs the slice, never the planner's,
        // and the login is the one its captain target names or its captain uses.
        private static readonly IReadOnlyList<string> _Attribution = new[] { "executive_id", "lineage_id", "objective_id", AttributionColumns.TriggerColumn };
        private static readonly IReadOnlyList<string> _Kept = _Attribution.Append("revision_id").ToList();
        private static readonly IReadOnlyList<string> _Read = _Kept.Append("login_id").ToList();
        private readonly BlackBoxSqlDialect _Sql;

        internal PlanSliceMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<PlanSlice> UpsertAsync(PlanSlice slice, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(slice);
            if (String.IsNullOrEmpty(slice.PlanId)) throw new ArgumentException("A plan slice needs its plan.", nameof(slice));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table
                + " (plan_id, slice_number, tenant_id, title, duty, employee_id, employee_name, " + SliceTargetColumns.Names + ", tier, estimate_files, estimate_steps, estimate_context_tokens, "
                + "verifier, fit_result, chosen_by, chosen_by_user_id, chosen_by_employee_id, reason, mission_id, created_utc, last_update_utc, revision_id, login_id" + AttributionColumns.Names(_Attribution) + ") "
                + "VALUES (@plan_id, @slice_number, @tenant_id, @title, @duty, @employee_id, @employee_name, " + SliceTargetColumns.Parameters + ", @tier, @files, @steps, @context, "
                + "@verifier, @fit_result, @chosen_by, @chosen_by_user_id, @chosen_by_employee_id, @reason, @mission_id, @created_utc, @last_update_utc, COALESCE(@revision_id, (SELECT revision_id FROM missions WHERE id = @mission_id)), COALESCE(@target_login_id, (SELECT login_id FROM captains WHERE id = @target_captain_id))" + AttributionColumns.Values(_Attribution) + ") "
                + "ON CONFLICT (plan_id, slice_number) DO UPDATE SET tenant_id = @tenant_id, title = @title, duty = @duty, employee_id = @employee_id, employee_name = @employee_name, "
                + SliceTargetColumns.Updates + ", tier = @tier, estimate_files = @files, estimate_steps = @steps, estimate_context_tokens = @context, verifier = @verifier, "
                + "fit_result = @fit_result, chosen_by = @chosen_by, chosen_by_user_id = @chosen_by_user_id, chosen_by_employee_id = @chosen_by_employee_id, reason = @reason, "
                + "mission_id = @mission_id, last_update_utc = @last_update_utc, login_id = excluded.login_id" + String.Concat(_Kept.Select(c => ", " + c + " = COALESCE(excluded." + c + ", " + _Table + "." + c + ")")) + ";", cmd =>
            {
                _Sql.Add(cmd, "@plan_id", slice.PlanId);
                _Sql.Add(cmd, "@slice_number", slice.SliceNumber);
                _Sql.Add(cmd, "@tenant_id", slice.TenantId);
                _Sql.Add(cmd, "@title", slice.Title);
                _Sql.Add(cmd, "@duty", slice.Duty?.ToString());
                _Sql.Add(cmd, "@employee_id", slice.EmployeeId);
                _Sql.Add(cmd, "@employee_name", slice.EmployeeName);
                SliceTargetColumns.Add(_Sql, cmd, slice.CaptainTarget);
                _Sql.Add(cmd, "@tier", slice.Tier?.ToString());
                _Sql.Add(cmd, "@files", slice.Estimate?.Files);
                _Sql.Add(cmd, "@steps", slice.Estimate?.Steps);
                _Sql.Add(cmd, "@context", slice.Estimate?.ContextTokens);
                _Sql.Add(cmd, "@verifier", slice.Verifier);
                _Sql.Add(cmd, "@fit_result", slice.FitResult?.ToString());
                _Sql.Add(cmd, "@chosen_by", slice.ChosenBy.ToString());
                _Sql.Add(cmd, "@chosen_by_user_id", slice.ChosenByUserId);
                _Sql.Add(cmd, "@chosen_by_employee_id", slice.ChosenByEmployeeId);
                _Sql.Add(cmd, "@reason", slice.Reason);
                _Sql.Add(cmd, "@mission_id", slice.MissionId);
                _Sql.AddDate(cmd, "@created_utc", slice.CreatedUtc);
                _Sql.AddDate(cmd, "@last_update_utc", slice.LastUpdateUtc);
                _Sql.Add(cmd, "@revision_id", slice.RevisionId);
                AttributionColumns.Bind(cmd, _Attribution, slice, slice.MissionId ?? slice.PlanId, null);
            }, token), token).ConfigureAwait(false);
            return slice;
        }

        /// <inheritdoc />
        public async Task<PlanSlice?> ReadAsync(string planId, int sliceNumber, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(planId)) throw new ArgumentNullException(nameof(planId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE plan_id = @plan_id AND slice_number = @slice_number;", cmd =>
            {
                _Sql.Add(cmd, "@plan_id", planId);
                _Sql.Add(cmd, "@slice_number", sliceNumber);
            }, FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<PlanSlice?> ReadByMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE mission_id = @mission_id ORDER BY last_update_utc DESC;",
                cmd => _Sql.Add(cmd, "@mission_id", missionId), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task RecordLaunchAsync(string missionId, string? revisionId, string? loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE " + _Table + " SET revision_id = COALESCE(@revision_id, revision_id), login_id = COALESCE(@login_id, login_id) WHERE mission_id = @mission_id;", cmd =>
                {
                    _Sql.Add(cmd, "@mission_id", missionId);
                    _Sql.Add(cmd, "@revision_id", revisionId);
                    _Sql.Add(cmd, "@login_id", loginId);
                }, token), token);
        }

        /// <inheritdoc />
        public Task<List<PlanSlice>> EnumerateByPlanAsync(string planId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(planId)) throw new ArgumentNullException(nameof(planId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE plan_id = @plan_id ORDER BY slice_number;", cmd => _Sql.Add(cmd, "@plan_id", planId), FromReader, token);
        }

        private PlanSlice FromReader(DbDataReader reader)
        {
            int? files = BlackBoxSqlDialect.ReadNullableInt(reader["estimate_files"]);
            int? steps = BlackBoxSqlDialect.ReadNullableInt(reader["estimate_steps"]);
            int? context = BlackBoxSqlDialect.ReadNullableInt(reader["estimate_context_tokens"]);
            PlanSlice slice = new PlanSlice
            {
                PlanId = reader["plan_id"].ToString()!,
                SliceNumber = BlackBoxSqlDialect.ReadNullableInt(reader["slice_number"]) ?? 1,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Title = BlackBoxSqlDialect.ReadString(reader["title"]),
                Duty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["duty"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                EmployeeName = BlackBoxSqlDialect.ReadString(reader["employee_name"]),
                CaptainTarget = SliceTargetColumns.Read(reader),
                Tier = BlackBoxSqlDialect.ReadNullableEnum<CaptainTierEnum>(reader["tier"]),
                Estimate = files.HasValue || steps.HasValue || context.HasValue ? new SliceEstimate { Files = files, Steps = steps, ContextTokens = context } : null,
                Verifier = BlackBoxSqlDialect.ReadString(reader["verifier"]),
                FitResult = BlackBoxSqlDialect.ReadNullableEnum<SliceFitResultEnum>(reader["fit_result"]),
                ChosenBy = BlackBoxSqlDialect.ReadEnum(reader["chosen_by"], SliceChoiceSourceEnum.Planner),
                ChosenByUserId = BlackBoxSqlDialect.ReadString(reader["chosen_by_user_id"]),
                ChosenByEmployeeId = BlackBoxSqlDialect.ReadString(reader["chosen_by_employee_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
            AttributionColumns.Read(reader, _Read, slice);
            return slice;
        }
    }
}
