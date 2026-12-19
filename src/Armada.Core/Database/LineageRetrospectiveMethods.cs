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
    /// Retrospectives of lineages, the same SQL for both providers.
    /// </summary>
    internal sealed class LineageRetrospectiveMethods : ILineageRetrospectiveMethods
    {
        private static readonly string[] _Counts = new[]
        {
            "lineages", "missions", "missions_failed", "turns", "rework_rounds", "findings", "findings_fixed", "findings_rejected", "findings_deferred", "findings_duplicate", "findings_open", "findings_upheld",
            "findings_recorded", "disputes", "escalations", "guard_trips", "attention_acts", "attention_waited_ms", "tokens"
        };

        private static readonly string _Columns = "id, tenant_id, lineage_id, root_lineage_id, root_employee_id, " + String.Join(", ", _Counts) + ", opened_utc, closed_utc, created_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal LineageRetrospectiveMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<LineageRetrospective> SaveAsync(LineageRetrospective retrospective, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(retrospective);
            string values = String.Join(", ", _Columns.Split(", ").Select(c => "@" + c));
            string updates = String.Join(", ", _Columns.Split(", ").Skip(3).Select(c => c + " = excluded." + c));
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO lineage_retrospectives (" + _Columns + ") VALUES (" + values + ") ON CONFLICT (lineage_id) DO UPDATE SET " + updates + ";", cmd => Bind(cmd, retrospective), token).ConfigureAwait(false);
                retrospective.Id = (await _Sql.QueryAsync(conn, tx, "SELECT id FROM lineage_retrospectives WHERE lineage_id = @lineage_id;", cmd => _Sql.Add(cmd, "@lineage_id", retrospective.LineageId), reader => reader["id"].ToString()!, token).ConfigureAwait(false)).Single();
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM lineage_retrospective_employees WHERE retrospective_id = @id;", cmd => _Sql.Add(cmd, "@id", retrospective.Id), token).ConfigureAwait(false);
                foreach (string employeeId in retrospective.EmployeeIds.Distinct())
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO lineage_retrospective_employees (id, tenant_id, retrospective_id, employee_id) VALUES (@id, @tenant_id, @retrospective_id, @employee_id);", cmd =>
                    {
                        _Sql.Add(cmd, "@id", retrospective.Id + ":" + employeeId);
                        _Sql.Add(cmd, "@tenant_id", retrospective.TenantId);
                        _Sql.Add(cmd, "@retrospective_id", retrospective.Id);
                        _Sql.Add(cmd, "@employee_id", employeeId);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return retrospective;
        }

        /// <inheritdoc />
        public Task<LineageRetrospective?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ReadOneAsync("id", id, token);
        }

        /// <inheritdoc />
        public Task<LineageRetrospective?> ReadByLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return ReadOneAsync("lineage_id", lineageId, token);
        }

        /// <inheritdoc />
        public Task<List<string>> EnumerateMissingAsync(DateTime closedSinceUtc, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT l.id FROM lineages l LEFT JOIN lineage_retrospectives r ON r.lineage_id = l.id WHERE l.state = @closed AND l.closed_utc >= @since AND (r.id IS NULL OR r.closed_utc <> l.closed_utc) ORDER BY l.closed_utc, l.id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@closed", LineageStateEnum.Closed.ToString());
                _Sql.AddDate(cmd, "@since", closedSinceUtc);
            }, reader => reader["id"].ToString()!, token);
        }

        /// <inheritdoc />
        public async Task CountAsync(LineageRetrospective retrospective, bool wholeRoot, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(retrospective);
            string reach = wholeRoot ? "(SELECT id FROM lineages WHERE root_lineage_id = @lineage)" : "(@lineage)";
            Action<DbCommand> bind = cmd => _Sql.Add(cmd, "@lineage", retrospective.LineageId);
            Action<DbCommand> bindFailed = cmd =>
            {
                bind(cmd);
                _Sql.Add(cmd, "@failed", MissionStatusEnum.Failed.ToString());
            };
            retrospective.Lineages = wholeRoot ? await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM lineages WHERE root_lineage_id = @lineage;", bind, token).ConfigureAwait(false) : 1;
            retrospective.Turns = await _Sql.ScalarLongAsync("SELECT CAST(COALESCE(SUM(turn_count), 0) AS BIGINT) FROM lineages WHERE id IN " + reach + ";", bind, token).ConfigureAwait(false);
            retrospective.Missions = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM missions WHERE lineage_id IN " + reach + ";", bind, token).ConfigureAwait(false);
            retrospective.MissionsFailed = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM missions WHERE lineage_id IN " + reach + " AND status = @failed;", bindFailed, token).ConfigureAwait(false);
            retrospective.ReworkRounds = await _Sql.ScalarLongAsync("SELECT CAST(COALESCE(SUM(highest), 0) AS BIGINT) FROM (SELECT MAX(rework_round) AS highest FROM missions WHERE lineage_id IN " + reach + " GROUP BY COALESCE(voyage_id, id)) AS rounds;", bind, token).ConfigureAwait(false);
            retrospective.GuardTrips = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM guard_events WHERE " + (wholeRoot ? "(root_lineage_id = @lineage OR lineage_id IN " + reach + ")" : "lineage_id = @lineage") + ";", bind, token).ConfigureAwait(false);
            retrospective.AttentionActs = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM attention_events WHERE counts_as_attention = 1 AND lineage_id IN " + reach + ";", bind, token).ConfigureAwait(false);
            retrospective.AttentionWaitedMs = await _Sql.ScalarLongAsync("SELECT CAST(COALESCE(SUM(waited_ms), 0) AS BIGINT) FROM attention_events WHERE counts_as_attention = 1 AND lineage_id IN " + reach + ";", bind, token).ConfigureAwait(false);
            retrospective.Tokens = await _Sql.ScalarLongAsync("SELECT CAST(COALESCE(SUM(total_tokens), 0) AS BIGINT) FROM token_usage WHERE lineage_id IN " + reach + ";", bind, token).ConfigureAwait(false);
            retrospective.EmployeeIds = await _Sql.QueryAsync("SELECT DISTINCT employee_id FROM missions WHERE employee_id IS NOT NULL AND lineage_id IN " + reach + " ORDER BY employee_id;", bind, reader => reader["employee_id"].ToString()!, token).ConfigureAwait(false);
        }

        private async Task<LineageRetrospective?> ReadOneAsync(string column, string value, CancellationToken token)
        {
            LineageRetrospective? found = (await _Sql.QueryAsync("SELECT * FROM lineage_retrospectives WHERE " + column + " = @value;", cmd => _Sql.Add(cmd, "@value", value), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
            if (found == null) return null;
            found.EmployeeIds = await _Sql.QueryAsync("SELECT employee_id FROM lineage_retrospective_employees WHERE retrospective_id = @id ORDER BY employee_id;", cmd => _Sql.Add(cmd, "@id", found.Id), reader => reader["employee_id"].ToString()!, token).ConfigureAwait(false);
            return found;
        }

        private void Bind(DbCommand cmd, LineageRetrospective r)
        {
            _Sql.Add(cmd, "@id", r.Id);
            _Sql.Add(cmd, "@tenant_id", r.TenantId);
            _Sql.Add(cmd, "@lineage_id", r.LineageId);
            _Sql.Add(cmd, "@root_lineage_id", r.RootLineageId);
            _Sql.Add(cmd, "@root_employee_id", r.RootEmployeeId);
            long[] counts = new[]
            {
                r.Lineages, r.Missions, r.MissionsFailed, r.Turns, r.ReworkRounds, r.Findings.Total, r.Findings.Fixed, r.Findings.Rejected, r.Findings.Deferred, r.Findings.Duplicate, r.Findings.Open, r.Findings.Upheld,
                r.Findings.Recorded ? 1 : 0, r.Disputes, r.Escalations, r.GuardTrips, r.AttentionActs, r.AttentionWaitedMs, r.Tokens
            };
            for (int i = 0; i < _Counts.Length; i++) _Sql.Add(cmd, "@" + _Counts[i], counts[i]);
            _Sql.AddDate(cmd, "@opened_utc", r.OpenedUtc);
            _Sql.AddDate(cmd, "@closed_utc", r.ClosedUtc);
            _Sql.AddDate(cmd, "@created_utc", r.CreatedUtc);
        }

        private LineageRetrospective FromReader(DbDataReader reader)
        {
            return new LineageRetrospective
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                LineageId = reader["lineage_id"].ToString()!,
                RootLineageId = reader["root_lineage_id"].ToString()!,
                RootEmployeeId = BlackBoxSqlDialect.ReadString(reader["root_employee_id"]),
                Final = true,
                Lineages = Count(reader, "lineages"),
                Missions = Count(reader, "missions"),
                MissionsFailed = Count(reader, "missions_failed"),
                Turns = Count(reader, "turns"),
                ReworkRounds = Count(reader, "rework_rounds"),
                Findings = new RetrospectiveFindings
                {
                    Recorded = Count(reader, "findings_recorded") != 0,
                    Total = Count(reader, "findings"),
                    Fixed = Count(reader, "findings_fixed"),
                    Rejected = Count(reader, "findings_rejected"),
                    Deferred = Count(reader, "findings_deferred"),
                    Duplicate = Count(reader, "findings_duplicate"),
                    Open = Count(reader, "findings_open"),
                    Upheld = Count(reader, "findings_upheld")
                },
                Disputes = Count(reader, "disputes"),
                Escalations = Count(reader, "escalations"),
                GuardTrips = Count(reader, "guard_trips"),
                AttentionActs = Count(reader, "attention_acts"),
                AttentionWaitedMs = Count(reader, "attention_waited_ms"),
                Tokens = Count(reader, "tokens"),
                OpenedUtc = _Sql.ReadDate(reader["opened_utc"]) ?? DateTime.UtcNow,
                ClosedUtc = _Sql.ReadDate(reader["closed_utc"]) ?? DateTime.UtcNow,
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow
            };
        }

        private static long Count(DbDataReader reader, string column)
        {
            return BlackBoxSqlDialect.ReadLong(reader[column], 0);
        }
    }
}
