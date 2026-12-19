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
    using Armada.Core.Services;

    /// <summary>
    /// What reviews of seeded changes found, the same SQL for both providers.
    /// </summary>
    internal sealed class ReviewDetectionMethods : IReviewDetectionMethods
    {
        private const string _Columns = "id, tenant_id, employee_id, duty, captain_id, model_identity, revision_id, run_id, pack_id, task_id, mission_id, reviewed, seeded_count, detected_count, false_finding_count, clean_flagged, created_utc";

        private readonly BlackBoxSqlDialect _Sql;

        internal ReviewDetectionMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ReviewDetection> CreateAsync(ReviewDetection detection, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(detection);
            string insert = "INSERT INTO " + ReviewDetectionsSchema.Table + " (" + _Columns + ") VALUES (@" + _Columns.Replace(", ", ", @", StringComparison.Ordinal) + ");";
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
                await _Sql.ExecuteAsync(conn, tx, insert, cmd => Bind(cmd, detection), token).ConfigureAwait(false), token).ConfigureAwait(false);
            return detection;
        }

        /// <inheritdoc />
        public Task<List<ReviewerDetection>> SummarizeAsync(string tenantId, string employeeId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync("SELECT employee_id, duty, captain_id, model_identity, COALESCE(revision_id, '') AS revision, "
                + "SUM(CASE WHEN reviewed = 1 AND seeded_count > 0 THEN 1 ELSE 0 END) AS defective, SUM(CASE WHEN reviewed = 1 AND seeded_count = 0 THEN 1 ELSE 0 END) AS clean, "
                + "SUM(CASE WHEN reviewed = 0 THEN 1 ELSE 0 END) AS unreviewed, SUM(CASE WHEN reviewed = 1 THEN seeded_count ELSE 0 END) AS seeded, "
                + "SUM(CASE WHEN reviewed = 1 THEN detected_count ELSE 0 END) AS detected, SUM(CASE WHEN reviewed = 1 THEN false_finding_count ELSE 0 END) AS false_findings, "
                + "SUM(CASE WHEN reviewed = 1 THEN clean_flagged ELSE 0 END) AS flagged, MIN(created_utc) AS first_utc, MAX(created_utc) AS last_utc "
                + "FROM " + ReviewDetectionsSchema.Table + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id "
                + "GROUP BY employee_id, duty, captain_id, model_identity, COALESCE(revision_id, '') "
                + "ORDER BY last_utc DESC, duty, captain_id, model_identity, revision LIMIT " + Math.Clamp(limit, 1, CollectionLimits.MaxConfigItems).ToString(CultureInfo.InvariantCulture) + ";", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@employee_id", employeeId);
                }, ReadSummary, token);
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, TrackRecordRate>> ReadRatesAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            Dictionary<string, TrackRecordRate> rates = new Dictionary<string, TrackRecordRate>(StringComparer.Ordinal);
            List<KeyValuePair<string, TrackRecordRate>> rows = await _Sql.QueryAsync("SELECT captain_id, model_identity, SUM(seeded_count) AS seeded, SUM(detected_count) AS detected FROM "
                + ReviewDetectionsSchema.Table + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id AND reviewed = 1 AND seeded_count > 0 GROUP BY captain_id, model_identity;", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@employee_id", employeeId);
                }, reader => new KeyValuePair<string, TrackRecordRate>(
                    ReviewerDetectionService.RateKey(reader["captain_id"].ToString()!, reader["model_identity"].ToString()!),
                    TrackRecordRate.From(Number(reader, "detected"), Number(reader, "seeded"))), token).ConfigureAwait(false);
            foreach (KeyValuePair<string, TrackRecordRate> row in rows) rates[row.Key] = row.Value;
            return rates;
        }

        /// <inheritdoc />
        public async Task<ReviewerTokenUse> ReadTokenUseAsync(string tenantId, string captainId, string modelIdentity, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (String.IsNullOrEmpty(modelIdentity)) throw new ArgumentNullException(nameof(modelIdentity));
            List<ReviewerTokenUse> rows = await _Sql.QueryAsync("SELECT COUNT(DISTINCT source_id) AS reviews, COALESCE(SUM(total_tokens), 0) AS tokens FROM token_usage "
                + "WHERE tenant_id = @tenant_id AND source = 'mission' AND source_id IN (SELECT mission_id FROM " + ReviewDetectionsSchema.Table
                + " WHERE tenant_id = @tenant_id AND captain_id = @captain_id AND model_identity = @model_identity AND mission_id IS NOT NULL);", cmd =>
                {
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@captain_id", captainId);
                    _Sql.Add(cmd, "@model_identity", modelIdentity);
                }, reader => new ReviewerTokenUse { Reviews = Number(reader, "reviews"), Tokens = Number(reader, "tokens") }, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : new ReviewerTokenUse();
        }

        private void Bind(DbCommand cmd, ReviewDetection detection)
        {
            _Sql.Add(cmd, "@id", detection.Id);
            _Sql.Add(cmd, "@tenant_id", detection.TenantId);
            _Sql.Add(cmd, "@employee_id", detection.EmployeeId);
            _Sql.Add(cmd, "@duty", detection.Duty.ToString());
            _Sql.Add(cmd, "@captain_id", detection.CaptainId);
            _Sql.Add(cmd, "@model_identity", detection.ModelIdentity);
            _Sql.Add(cmd, "@revision_id", detection.RevisionId);
            _Sql.Add(cmd, "@run_id", detection.RunId);
            _Sql.Add(cmd, "@pack_id", detection.PackId);
            _Sql.Add(cmd, "@task_id", detection.TaskId);
            _Sql.Add(cmd, "@mission_id", detection.MissionId);
            _Sql.Add(cmd, "@reviewed", detection.Reviewed ? 1 : 0);
            _Sql.Add(cmd, "@seeded_count", detection.SeededCount);
            _Sql.Add(cmd, "@detected_count", detection.DetectedCount);
            _Sql.Add(cmd, "@false_finding_count", detection.FalseFindingCount);
            _Sql.Add(cmd, "@clean_flagged", detection.CleanFlagged ? 1 : 0);
            _Sql.AddDate(cmd, "@created_utc", detection.CreatedUtc);
        }

        private ReviewerDetection ReadSummary(DbDataReader reader)
        {
            string? revision = reader["revision"].ToString();
            return new ReviewerDetection
            {
                EmployeeId = reader["employee_id"].ToString()!,
                Duty = BlackBoxSqlDialect.ReadEnum(reader["duty"], DutyEnum.Judge),
                CaptainId = reader["captain_id"].ToString()!,
                ModelIdentity = reader["model_identity"].ToString()!,
                RevisionId = String.IsNullOrEmpty(revision) ? null : revision,
                DefectiveChanges = Number(reader, "defective"),
                CleanChanges = Number(reader, "clean"),
                Unreviewed = Number(reader, "unreviewed"),
                FalseFindings = Number(reader, "false_findings"),
                DetectionRate = TrackRecordRate.From(Number(reader, "detected"), Number(reader, "seeded")),
                FalsePositiveRate = TrackRecordRate.From(Number(reader, "flagged"), Number(reader, "clean")),
                FirstReviewUtc = _Sql.ReadDate(reader["first_utc"]) ?? DateTime.UtcNow,
                LastReviewUtc = _Sql.ReadDate(reader["last_utc"]) ?? DateTime.UtcNow
            };
        }

        private static long Number(DbDataReader reader, string column)
        {
            return Convert.ToInt64(reader[column], CultureInfo.InvariantCulture);
        }
    }
}
