namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Employee track records on SQLite and PostgreSQL; the dialect is the only difference. Thread safe.
    /// </summary>
    public class EmployeeTrackRecordMethods : IEmployeeTrackRecordMethods
    {
        private static readonly string[] _Columns = new[]
        {
            "employee_id",
            "duty",
            "captain_id",
            "profile_key",
            "revision_id",
            "tenant_id",
            "model",
            "sample_count",
            "success_count",
            "no_op_count",
            "tool_valid_count",
            "repair_count",
            "judged_count",
            "judge_pass_count",
            "sample_weight",
            "success_weight",
            "no_op_weight",
            "tool_valid_weight",
            "repair_weight",
            "judged_weight",
            "judge_pass_weight",
            "half_life_days",
            "weighted_at_utc",
            "first_outcome_utc",
            "last_outcome_utc",
            "last_update_utc"
        };

        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">The dialect is null.</exception>
        public EmployeeTrackRecordMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, IReadOnlyCollection<EmployeeTrackRecord> records, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (records == null) throw new ArgumentNullException(nameof(records));
            string insert = "INSERT INTO " + EmployeeOutcomeStatsSchema.Table + " (" + String.Join(", ", _Columns) + ") VALUES (@" + String.Join(", @", _Columns) + ");";
            DateTime now = DateTime.UtcNow;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + EmployeeOutcomeStatsSchema.Table + " WHERE tenant_id = @tenant_id;", cmd => _Sql.Add(cmd, "@tenant_id", tenantId), token).ConfigureAwait(false);
                foreach (EmployeeTrackRecord record in records)
                    await _Sql.ExecuteAsync(conn, tx, insert, cmd => Bind(cmd, tenantId, record, now), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<List<EmployeeTrackRecord>> EnumerateAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync("SELECT * FROM " + EmployeeOutcomeStatsSchema.Table + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id "
                + "ORDER BY sample_count DESC, duty, captain_id, profile_key, revision_id;", cmd =>
                {
            _Sql.Add(cmd, "@tenant_id", tenantId);
            _Sql.Add(cmd, "@employee_id", employeeId);
                }, Read, token);
        }

        private void Bind(DbCommand cmd, string tenantId, EmployeeTrackRecord record, DateTime now)
        {
            _Sql.Add(cmd, "@employee_id", record.EmployeeId);
            _Sql.Add(cmd, "@duty", record.Duty.ToString());
            _Sql.Add(cmd, "@captain_id", record.CaptainId ?? "");
            _Sql.Add(cmd, "@profile_key", record.ProfileKey);
            _Sql.Add(cmd, "@revision_id", record.RevisionId ?? "");
            _Sql.Add(cmd, "@tenant_id", tenantId);
            _Sql.Add(cmd, "@model", record.Model);
            _Sql.Add(cmd, "@sample_count", record.SampleCount);
            _Sql.Add(cmd, "@sample_weight", (decimal)record.SampleWeight);
            _Sql.Add(cmd, "@success_count", record.SuccessCount);
            _Sql.Add(cmd, "@success_weight", (decimal)record.SuccessWeight);
            _Sql.Add(cmd, "@no_op_count", record.NoOpCount);
            _Sql.Add(cmd, "@no_op_weight", (decimal)record.NoOpWeight);
            _Sql.Add(cmd, "@tool_valid_count", record.ToolValidCount);
            _Sql.Add(cmd, "@tool_valid_weight", (decimal)record.ToolValidWeight);
            _Sql.Add(cmd, "@repair_count", record.RepairCount);
            _Sql.Add(cmd, "@repair_weight", (decimal)record.RepairWeight);
            _Sql.Add(cmd, "@judged_count", record.JudgedCount);
            _Sql.Add(cmd, "@judged_weight", (decimal)record.JudgedWeight);
            _Sql.Add(cmd, "@judge_pass_count", record.JudgePassCount);
            _Sql.Add(cmd, "@judge_pass_weight", (decimal)record.JudgePassWeight);
            _Sql.Add(cmd, "@half_life_days", record.HalfLifeDays);
            _Sql.AddDate(cmd, "@weighted_at_utc", record.WeightedAtUtc);
            _Sql.AddDate(cmd, "@first_outcome_utc", record.FirstOutcomeUtc);
            _Sql.AddDate(cmd, "@last_outcome_utc", record.LastOutcomeUtc);
            _Sql.AddDate(cmd, "@last_update_utc", now);
        }

        private EmployeeTrackRecord Read(DbDataReader reader)
        {
            DateTime updated = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow;
            return new EmployeeTrackRecord
            {
                EmployeeId = reader["employee_id"].ToString() ?? "",
                Duty = BlackBoxSqlDialect.ReadEnum(reader["duty"], DutyEnum.General),
                CaptainId = KnownOrNull(reader["captain_id"]),
                ProfileKey = reader["profile_key"].ToString() ?? "",
                RevisionId = KnownOrNull(reader["revision_id"]),
                TenantId = reader["tenant_id"].ToString() ?? "",
                Model = BlackBoxSqlDialect.ReadString(reader["model"]),
                SampleCount = BlackBoxSqlDialect.ReadLong(reader["sample_count"], 0),
                SampleWeight = Convert.ToDouble(reader["sample_weight"], CultureInfo.InvariantCulture),
                SuccessCount = BlackBoxSqlDialect.ReadLong(reader["success_count"], 0),
                SuccessWeight = Convert.ToDouble(reader["success_weight"], CultureInfo.InvariantCulture),
                NoOpCount = BlackBoxSqlDialect.ReadLong(reader["no_op_count"], 0),
                NoOpWeight = Convert.ToDouble(reader["no_op_weight"], CultureInfo.InvariantCulture),
                ToolValidCount = BlackBoxSqlDialect.ReadLong(reader["tool_valid_count"], 0),
                ToolValidWeight = Convert.ToDouble(reader["tool_valid_weight"], CultureInfo.InvariantCulture),
                RepairCount = BlackBoxSqlDialect.ReadLong(reader["repair_count"], 0),
                RepairWeight = Convert.ToDouble(reader["repair_weight"], CultureInfo.InvariantCulture),
                JudgedCount = BlackBoxSqlDialect.ReadLong(reader["judged_count"], 0),
                JudgedWeight = Convert.ToDouble(reader["judged_weight"], CultureInfo.InvariantCulture),
                JudgePassCount = BlackBoxSqlDialect.ReadLong(reader["judge_pass_count"], 0),
                JudgePassWeight = Convert.ToDouble(reader["judge_pass_weight"], CultureInfo.InvariantCulture),
                HalfLifeDays = BlackBoxSqlDialect.ReadNullableInt(reader["half_life_days"]) ?? 1,
                WeightedAtUtc = _Sql.ReadDate(reader["weighted_at_utc"]) ?? updated,
                FirstOutcomeUtc = _Sql.ReadDate(reader["first_outcome_utc"]) ?? updated,
                LastOutcomeUtc = _Sql.ReadDate(reader["last_outcome_utc"]) ?? updated
            };
        }

        private static string? KnownOrNull(object value)
        {
            string? text = value.ToString();
            return String.IsNullOrEmpty(text) ? null : text;
        }
    }
}
