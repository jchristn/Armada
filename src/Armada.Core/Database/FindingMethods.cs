namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Findings on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class FindingMethods : IFindingMethods
    {
        private const string _Columns = "id, tenant_id, state, subject_kind, severity, scenario, required_fix, evidence, file_path, line_number, subject_mission_id, subject_slice, subject_artifact_id, author_employee_id, author_employee_name, author_mission_id, author_user_id, addressee_employee_id, addressee_employee_name, addressee_user_id, voyage_id, vessel_id, disposition, disposition_reason, commit_hash, deferred_objective_id, duplicate_of_finding_id, disposed_mission_id, disposed_utc, verification, verification_evidence, verified_utc, dispute_upheld, upheld, amendment_mission_id, source_key, revision_id, executive_id, lineage_id, objective_id, duty, trigger_kind, login_id, created_utc, last_update_utc, closed_utc";
        private const string _EventColumns = "id, finding_id, tenant_id, sequence, act, state, disposition, text, actor_employee_id, actor_user_id, mission_id, created_utc";
        private const string _Unsettled = "state <> 'Closed'";
        private static readonly string[] _Fixed = { "id", "tenant_id", "created_utc", "source_key", "revision_id", "executive_id", "lineage_id", "objective_id", "duty", "trigger_kind", "login_id" };
        private static readonly string _Values = String.Join(", ", _Columns.Split(", ").Select(Value));
        private static readonly string _Assignments = String.Join(", ", _Columns.Split(", ").Except(_Fixed).Select(c => c + " = @" + c));
        private readonly BlackBoxSqlDialect _Sql;

        internal FindingMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<bool> CreateAsync(Finding finding, FindingEvent entry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            ArgumentNullException.ThrowIfNull(entry);
            int created = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                created = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO findings (" + _Columns + ") VALUES (" + _Values + ") ON CONFLICT (source_key) DO NOTHING;", cmd => Bind(cmd, finding), token).ConfigureAwait(false);
                if (created == 1) await InsertEventAsync(conn, tx, finding, entry, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return created == 1;
        }

        /// <inheritdoc />
        public async Task<Finding?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await QueryAsync("id = @id", cmd => _Sql.Add(cmd, "@id", id), 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<Finding?> ReadBySourceKeyAsync(string sourceKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(sourceKey)) return null;
            return (await QueryAsync("source_key = @key", cmd => _Sql.Add(cmd, "@key", sourceKey), 1, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Finding>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, FindingCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictToViewer)
            {
                conditions.Add("(author_user_id = @viewer_user_id OR addressee_user_id = @viewer_user_id OR lineage_id IN (SELECT lineage_id FROM lineage_people WHERE user_id = @viewer_user_id))");
                parameters.Add(new QueryParameter("@viewer_user_id", filter.ViewerUserId));
            }

            Equal(conditions, parameters, "state", criteria?.State?.ToString());
            if (criteria != null && criteria.UnsettledOnly) conditions.Add(_Unsettled);
            Equal(conditions, parameters, "subject_kind", criteria?.SubjectKind?.ToString());
            Equal(conditions, parameters, "severity", criteria?.Severity?.ToString());
            Equal(conditions, parameters, "disposition", criteria?.Disposition?.ToString());
            Equal(conditions, parameters, "lineage_id", criteria?.LineageId);
            Equal(conditions, parameters, "voyage_id", criteria?.VoyageId);
            Equal(conditions, parameters, "vessel_id", criteria?.VesselId);
            if (criteria?.EmployeeId != null)
            {
                conditions.Add("(author_employee_id = @either_employee OR addressee_employee_id = @either_employee)");
                parameters.Add(new QueryParameter("@either_employee", criteria.EmployeeId));
            }
            if (criteria?.MissionId != null)
            {
                conditions.Add("(author_mission_id = @any_mission OR subject_mission_id = @any_mission OR disposed_mission_id = @any_mission OR amendment_mission_id = @any_mission)");
                parameters.Add(new QueryParameter("@any_mission", criteria.MissionId));
            }

            ScopedEnumerationFilter tenant = new ScopedEnumerationFilter { RestrictTenant = filter.RestrictTenant, TenantId = filter.TenantId, ExcludeTenantId = filter.ExcludeTenantId };
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, tenant, false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM findings" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Finding> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM findings" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";",
                cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), Map, token).ConfigureAwait(false);
            return EnumerationResult<Finding>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<Finding>> EnumerateByVoyageAsync(string voyageId, bool unsettledOnly, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) return Task.FromResult(new List<Finding>());
            return QueryAsync("voyage_id = @voyage" + (unsettledOnly ? " AND " + _Unsettled : ""), cmd => _Sql.Add(cmd, "@voyage", voyageId), limit, token);
        }

        /// <inheritdoc />
        public Task<List<Finding>> EnumerateUnsettledByLineageAsync(string lineageId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) return Task.FromResult(new List<Finding>());
            return QueryAsync("lineage_id = @lineage AND " + _Unsettled, cmd => _Sql.Add(cmd, "@lineage", lineageId), limit, token);
        }

        /// <inheritdoc />
        public async Task<List<Finding>> EnumerateByLineagesAsync(IReadOnlyList<string> lineageIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineageIds);
            List<Finding> found = new List<Finding>();
            foreach (string[] batch in lineageIds.Chunk(LineageIdSql.MaxIds))
                found.AddRange(await _Sql.QueryAsync("SELECT " + _Columns + " FROM findings WHERE lineage_id IN (" + LineageIdSql.Names(batch) + ") ORDER BY created_utc, id;", cmd => LineageIdSql.Bind(_Sql, cmd, batch), Map, token).ConfigureAwait(false));
            return found;
        }

        /// <inheritdoc />
        public Task<List<Finding>> EnumerateDecidedByVoyageAsync(string voyageId, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) return Task.FromResult(new List<Finding>());
            return QueryAsync("voyage_id = @voyage AND state <> 'Disputed' AND id IN (SELECT d.id FROM disputes d WHERE d.voyage_id = @voyage AND d.state = 'Decided')", cmd => _Sql.Add(cmd, "@voyage", voyageId), limit, token);
        }

        /// <inheritdoc />
        public Task<List<Finding>> EnumerateStrandedDisputesAsync(int limit, CancellationToken token = default)
        {
            return QueryAsync("state = 'Disputed' AND NOT EXISTS (SELECT 1 FROM disputes d WHERE d.id = findings.id AND d.state = 'Open')", null, limit, token);
        }

        /// <inheritdoc />
        public async Task<int> DeleteClosedAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            const string Old = "SELECT id FROM findings WHERE tenant_id = @tenant AND state = 'Closed' AND closed_utc < @before";
            void Bind(DbCommand cmd)
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@before", beforeUtc);
            }

            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM finding_events WHERE finding_id IN (" + Old + ");", Bind, token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM disputes WHERE id IN (" + Old + ");", Bind, token).ConfigureAwait(false);
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM findings WHERE id IN (" + Old + ");", Bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        /// <inheritdoc />
        public Task<List<Finding>> EnumerateByAmendmentAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return Task.FromResult(new List<Finding>());
            return QueryAsync("amendment_mission_id = @mission", cmd => _Sql.Add(cmd, "@mission", missionId), 100, token);
        }

        /// <inheritdoc />
        public Task<long> CountAmendmentsAsync(string plannerMissionId, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(DISTINCT amendment_mission_id) FROM findings WHERE subject_mission_id = @mission AND subject_kind = 'Plan' AND amendment_mission_id IS NOT NULL;", cmd => _Sql.Add(cmd, "@mission", plannerMissionId), token);
        }

        /// <inheritdoc />
        public async Task<FindingTally> TallyAsync(string authorEmployeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(authorEmployeeId)) throw new ArgumentNullException(nameof(authorEmployeeId));
            List<FindingTally> rows = await _Sql.QueryAsync("SELECT COUNT(*) AS raised, SUM(CASE WHEN upheld = 1 THEN 1 ELSE 0 END) AS yes, SUM(CASE WHEN upheld = 0 THEN 1 ELSE 0 END) AS no, SUM(CASE WHEN upheld IS NULL AND state <> 'Closed' THEN 1 ELSE 0 END) AS unsettled FROM findings WHERE author_employee_id = @employee;",
                cmd => _Sql.Add(cmd, "@employee", authorEmployeeId), reader => new FindingTally
                {
                    Raised = ReadCount(reader["raised"]),
                    Upheld = ReadCount(reader["yes"]),
                    NotUpheld = ReadCount(reader["no"]),
                    Unsettled = ReadCount(reader["unsettled"])
                }, token).ConfigureAwait(false);
            return rows.FirstOrDefault() ?? new FindingTally();
        }

        /// <inheritdoc />
        public async Task<bool> TransitionAsync(Finding finding, FindingStateEnum expected, FindingEvent entry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(finding);
            ArgumentNullException.ThrowIfNull(entry);
            finding.LastUpdateUtc = DateTime.UtcNow;
            if (finding.State == FindingStateEnum.Closed) finding.ClosedUtc ??= finding.LastUpdateUtc;
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE findings SET " + _Assignments + " WHERE id = @id AND state = @expected_state;", cmd =>
                {
                    Bind(cmd, finding);
                    _Sql.Add(cmd, "@expected_state", expected.ToString());
                }, token).ConfigureAwait(false);
                if (changed == 1) await InsertEventAsync(conn, tx, finding, entry, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        /// <inheritdoc />
        public Task<List<FindingEvent>> EnumerateEventsAsync(string findingId, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT " + _EventColumns + " FROM finding_events WHERE finding_id = @finding ORDER BY sequence " + _Sql.Page(0, limit) + ";",
                cmd => _Sql.Add(cmd, "@finding", findingId), reader => new FindingEvent
                {
                    Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                    FindingId = BlackBoxSqlDialect.ReadString(reader["finding_id"]) ?? String.Empty,
                    TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                    Sequence = BlackBoxSqlDialect.ReadNullableInt(reader["sequence"]) ?? 0,
                    Act = BlackBoxSqlDialect.ReadEnum(reader["act"], FindingActEnum.Filed),
                    State = BlackBoxSqlDialect.ReadEnum(reader["state"], FindingStateEnum.Open),
                    Disposition = ReadOptional<FindingDispositionEnum>(reader["disposition"]),
                    Text = BlackBoxSqlDialect.ReadString(reader["text"]),
                    ActorEmployeeId = BlackBoxSqlDialect.ReadString(reader["actor_employee_id"]),
                    ActorUserId = BlackBoxSqlDialect.ReadString(reader["actor_user_id"]),
                    MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                    CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
                }, token);
        }

        private async Task InsertEventAsync(DbConnection conn, DbTransaction tx, Finding finding, FindingEvent entry, CancellationToken token)
        {
            entry.FindingId = finding.Id;
            entry.TenantId = finding.TenantId;
            entry.State = finding.State;
            entry.CreatedUtc = finding.LastUpdateUtc;
            entry.Sequence = (int)await _Sql.ScalarLongAsync(conn, tx, "SELECT COALESCE(MAX(sequence), 0) + 1 FROM finding_events WHERE finding_id = @finding;", cmd => _Sql.Add(cmd, "@finding", finding.Id), token).ConfigureAwait(false);
            await _Sql.ExecuteAsync(conn, tx, "INSERT INTO finding_events (" + _EventColumns + ") VALUES (@id, @finding, @tenant, @sequence, @act, @state, @disposition, @text, @employee, @user, @mission, @created);", cmd =>
            {
                _Sql.Add(cmd, "@id", entry.Id);
                _Sql.Add(cmd, "@finding", entry.FindingId);
                _Sql.Add(cmd, "@tenant", entry.TenantId);
                _Sql.Add(cmd, "@sequence", entry.Sequence);
                _Sql.Add(cmd, "@act", entry.Act.ToString());
                _Sql.Add(cmd, "@state", entry.State.ToString());
                _Sql.Add(cmd, "@disposition", entry.Disposition?.ToString());
                _Sql.Add(cmd, "@text", DeliveredSecrets.Redact(entry.Text, RedactionStreamEnum.Message));
                _Sql.Add(cmd, "@employee", entry.ActorEmployeeId);
                _Sql.Add(cmd, "@user", entry.ActorUserId);
                _Sql.Add(cmd, "@mission", entry.MissionId);
                _Sql.AddDate(cmd, "@created", entry.CreatedUtc);
            }, token).ConfigureAwait(false);
        }

        private Task<List<Finding>> QueryAsync(string where, Action<DbCommand>? bind, int limit, CancellationToken token)
        {
            return _Sql.QueryAsync("SELECT " + _Columns + " FROM findings WHERE " + where + " ORDER BY created_utc, id " + _Sql.Page(0, limit) + ";", bind, Map, token);
        }

        // What the author's mission knows and the model does not carry is read while the row is written.
        private static string Value(string column)
        {
            if (column == "executive_id" || column == "objective_id") return "COALESCE(@" + column + ", (SELECT m." + column + " FROM missions m WHERE m.id = @author_mission_id))";
            if (column == "login_id") return "COALESCE(@login_id, (SELECT c.login_id FROM missions m JOIN captains c ON c.id = m.captain_id WHERE m.id = @author_mission_id))";
            return "@" + column;
        }

        private static void Equal(List<string> conditions, List<QueryParameter> parameters, string column, string? value)
        {
            if (value == null) return;
            conditions.Add(column + " = @filter_" + column);
            parameters.Add(new QueryParameter("@filter_" + column, value));
        }

        private static long ReadCount(object? value)
        {
            return value == null || value is DBNull ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        private static bool? ReadFlag(object? value)
        {
            return value == null || value is DBNull ? null : Convert.ToInt64(value, CultureInfo.InvariantCulture) != 0;
        }

        private static T? ReadOptional<T>(object? value) where T : struct, Enum
        {
            string? text = BlackBoxSqlDialect.ReadString(value);
            return text != null && Enum.TryParse(text, out T parsed) ? parsed : null;
        }

        private void Bind(DbCommand cmd, Finding finding)
        {
            _Sql.Add(cmd, "@id", finding.Id);
            _Sql.Add(cmd, "@tenant_id", finding.TenantId);
            _Sql.Add(cmd, "@state", finding.State.ToString());
            _Sql.Add(cmd, "@subject_kind", finding.SubjectKind.ToString());
            _Sql.Add(cmd, "@severity", finding.Severity.ToString());
            _Sql.Add(cmd, "@scenario", DeliveredSecrets.Redact(finding.Scenario, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@required_fix", DeliveredSecrets.Redact(finding.RequiredFix, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@evidence", DeliveredSecrets.Redact(finding.Evidence, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@file_path", finding.File);
            _Sql.Add(cmd, "@line_number", finding.Line);
            _Sql.Add(cmd, "@subject_mission_id", finding.SubjectMissionId);
            _Sql.Add(cmd, "@subject_slice", finding.SubjectSlice);
            _Sql.Add(cmd, "@subject_artifact_id", finding.SubjectArtifactId);
            _Sql.Add(cmd, "@author_employee_id", finding.AuthorEmployeeId);
            _Sql.Add(cmd, "@author_employee_name", finding.AuthorEmployeeName);
            _Sql.Add(cmd, "@author_mission_id", finding.AuthorMissionId);
            _Sql.Add(cmd, "@author_user_id", finding.AuthorUserId);
            _Sql.Add(cmd, "@addressee_employee_id", finding.AddresseeEmployeeId);
            _Sql.Add(cmd, "@addressee_employee_name", finding.AddresseeEmployeeName);
            _Sql.Add(cmd, "@addressee_user_id", finding.AddresseeUserId);
            _Sql.Add(cmd, "@voyage_id", finding.VoyageId);
            _Sql.Add(cmd, "@vessel_id", finding.VesselId);
            _Sql.Add(cmd, "@disposition", finding.Disposition?.ToString());
            _Sql.Add(cmd, "@disposition_reason", DeliveredSecrets.Redact(finding.DispositionReason, RedactionStreamEnum.Message));
            _Sql.Add(cmd, "@commit_hash", finding.CommitHash);
            _Sql.Add(cmd, "@deferred_objective_id", finding.DeferredObjectiveId);
            _Sql.Add(cmd, "@duplicate_of_finding_id", finding.DuplicateOfFindingId);
            _Sql.Add(cmd, "@disposed_mission_id", finding.DisposedMissionId);
            _Sql.AddDate(cmd, "@disposed_utc", finding.DisposedUtc);
            _Sql.Add(cmd, "@verification", finding.Verification?.ToString());
            _Sql.Add(cmd, "@verification_evidence", DeliveredSecrets.Redact(finding.VerificationEvidence, RedactionStreamEnum.Message));
            _Sql.AddDate(cmd, "@verified_utc", finding.VerifiedUtc);
            _Sql.Add(cmd, "@dispute_upheld", finding.DisputeUpheld == null ? null : finding.DisputeUpheld.Value ? 1 : 0);
            _Sql.Add(cmd, "@upheld", finding.Upheld == null ? null : finding.Upheld.Value ? 1 : 0);
            _Sql.Add(cmd, "@amendment_mission_id", finding.AmendmentMissionId);
            _Sql.Add(cmd, "@source_key", finding.SourceKey);
            _Sql.Add(cmd, "@revision_id", finding.RevisionId);
            _Sql.Add(cmd, "@executive_id", finding.ExecutiveId);
            _Sql.Add(cmd, "@lineage_id", finding.LineageId);
            _Sql.Add(cmd, "@objective_id", finding.ObjectiveId);
            _Sql.Add(cmd, "@duty", finding.Duty?.ToString());
            _Sql.Add(cmd, "@trigger_kind", finding.TriggerKind?.ToString());
            _Sql.Add(cmd, "@login_id", finding.LoginId);
            _Sql.AddDate(cmd, "@created_utc", finding.CreatedUtc);
            _Sql.AddDate(cmd, "@last_update_utc", finding.LastUpdateUtc);
            _Sql.AddDate(cmd, "@closed_utc", finding.ClosedUtc);
        }

        private Finding Map(DbDataReader reader)
        {
            return new Finding
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], FindingStateEnum.Open),
                SubjectKind = BlackBoxSqlDialect.ReadEnum(reader["subject_kind"], FindingSubjectKindEnum.Change),
                Severity = BlackBoxSqlDialect.ReadEnum(reader["severity"], HandoffFindingSeverityEnum.Blocking),
                Scenario = BlackBoxSqlDialect.ReadString(reader["scenario"]) ?? String.Empty,
                RequiredFix = BlackBoxSqlDialect.ReadString(reader["required_fix"]),
                Evidence = BlackBoxSqlDialect.ReadString(reader["evidence"]),
                File = BlackBoxSqlDialect.ReadString(reader["file_path"]),
                Line = BlackBoxSqlDialect.ReadNullableInt(reader["line_number"]),
                SubjectMissionId = BlackBoxSqlDialect.ReadString(reader["subject_mission_id"]),
                SubjectSlice = BlackBoxSqlDialect.ReadNullableInt(reader["subject_slice"]),
                SubjectArtifactId = BlackBoxSqlDialect.ReadString(reader["subject_artifact_id"]),
                AuthorEmployeeId = BlackBoxSqlDialect.ReadString(reader["author_employee_id"]),
                AuthorEmployeeName = BlackBoxSqlDialect.ReadString(reader["author_employee_name"]),
                AuthorMissionId = BlackBoxSqlDialect.ReadString(reader["author_mission_id"]),
                AuthorUserId = BlackBoxSqlDialect.ReadString(reader["author_user_id"]),
                AddresseeEmployeeId = BlackBoxSqlDialect.ReadString(reader["addressee_employee_id"]),
                AddresseeEmployeeName = BlackBoxSqlDialect.ReadString(reader["addressee_employee_name"]),
                AddresseeUserId = BlackBoxSqlDialect.ReadString(reader["addressee_user_id"]),
                VoyageId = BlackBoxSqlDialect.ReadString(reader["voyage_id"]),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                Disposition = ReadOptional<FindingDispositionEnum>(reader["disposition"]),
                DispositionReason = BlackBoxSqlDialect.ReadString(reader["disposition_reason"]),
                CommitHash = BlackBoxSqlDialect.ReadString(reader["commit_hash"]),
                DeferredObjectiveId = BlackBoxSqlDialect.ReadString(reader["deferred_objective_id"]),
                DuplicateOfFindingId = BlackBoxSqlDialect.ReadString(reader["duplicate_of_finding_id"]),
                DisposedMissionId = BlackBoxSqlDialect.ReadString(reader["disposed_mission_id"]),
                DisposedUtc = _Sql.ReadDate(reader["disposed_utc"]),
                Verification = ReadOptional<FindingVerificationEnum>(reader["verification"]),
                VerificationEvidence = BlackBoxSqlDialect.ReadString(reader["verification_evidence"]),
                VerifiedUtc = _Sql.ReadDate(reader["verified_utc"]),
                DisputeUpheld = ReadFlag(reader["dispute_upheld"]),
                Upheld = ReadFlag(reader["upheld"]),
                AmendmentMissionId = BlackBoxSqlDialect.ReadString(reader["amendment_mission_id"]),
                SourceKey = BlackBoxSqlDialect.ReadString(reader["source_key"]),
                RevisionId = BlackBoxSqlDialect.ReadString(reader["revision_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                Duty = ReadOptional<DutyEnum>(reader["duty"]),
                TriggerKind = ReadOptional<WorkTriggerKindEnum>(reader["trigger_kind"]),
                LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue,
                ClosedUtc = _Sql.ReadDate(reader["closed_utc"])
            };
        }
    }
}
