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
    /// Release approvals. The same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class ReleaseApprovalMethods : IReleaseApprovalMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal ReleaseApprovalMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ReleaseApproval> CreateAsync(ReleaseApproval approval, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            SqlRow row = RowOf(approval);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, row.Insert(ReleaseApprovalsSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
                for (int i = 0; i < approval.Lines.Count; i++)
                {
                    approval.Lines[i].ApprovalId = approval.Id;
                    approval.Lines[i].Ordinal = i;
                    SqlRow line = RowOf(approval.Lines[i]);
                    await _Sql.ExecuteAsync(conn, tx, line.Insert(ReleaseApprovalsSchema.LinesTable), cmd => line.Bind(_Sql, cmd), token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return approval;
        }

        /// <inheritdoc />
        public async Task<ReleaseApproval?> ReadAsync(string? tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await SelectAsync("WHERE id = @id" + (tenantId == null ? "" : " AND tenant_id = @tenant_id"), cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<ReleaseApproval>> EnumerateByReleaseAsync(string releaseId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(releaseId)) throw new ArgumentNullException(nameof(releaseId));
            return SelectAsync("WHERE release_id = @release_id ORDER BY created_utc DESC, id DESC", cmd => _Sql.Add(cmd, "@release_id", releaseId), token);
        }

        /// <inheritdoc />
        public async Task<bool> TryCloseAsync(ReleaseApproval approval, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            if (approval.State == ReleaseApprovalStateEnum.Open) throw new ArgumentException("Closing an approval needs its new state.", nameof(approval));
            approval.LastUpdateUtc = DateTime.UtcNow;
            SqlRow row = RowOf(approval);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx, row.Update(ReleaseApprovalsSchema.Table, "state = 'Open'", "id"),
                cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<ReleaseApproval>> EnumerateAsync(EnumerationQuery query, string? tenantId, ReleaseApprovalStateEnum? state, string? requestedByUserId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> conditions = new List<string>();
            if (state.HasValue) conditions.Add("state = @state");
            if (requestedByUserId != null) conditions.Add("requested_by_user_id = @requested_by_user_id");
            Dictionary<string, string> excluded = new Dictionary<string, string>();
            string? exclusion = ExcludedIds.Condition("id", query.ExcludeIds, (name, value) => excluded[name] = value);
            if (exclusion != null) conditions.Add(exclusion);
            string where = SqlPaging.Where(query, tenantId, conditions.Count == 0 ? null : conditions);
            Action<DbCommand> bind = cmd =>
            {
                SqlPaging.Bind(_Sql, cmd, query, tenantId);
                foreach (KeyValuePair<string, string> id in excluded) _Sql.Add(cmd, id.Key, id.Value);
                if (state.HasValue) _Sql.Add(cmd, "@state", state.Value.ToString());
                if (requestedByUserId != null) _Sql.Add(cmd, "@requested_by_user_id", requestedByUserId);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + ReleaseApprovalsSchema.Table + " " + where + ";", bind, token).ConfigureAwait(false);
            List<ReleaseApproval> page = total <= query.Offset ? new List<ReleaseApproval>() : await SelectAsync(where + SqlPaging.Order(_Sql, query), bind, token).ConfigureAwait(false);
            return EnumerationResult<ReleaseApproval>.Create(query, page, total);
        }

        private async Task<List<ReleaseApproval>> SelectAsync(string clause, Action<DbCommand> bind, CancellationToken token)
        {
            List<ReleaseApproval> approvals = await _Sql.QueryAsync("SELECT * FROM " + ReleaseApprovalsSchema.Table + " " + clause + ";", bind, ReadReleaseApproval, token).ConfigureAwait(false);
            foreach (ReleaseApproval approval in approvals)
            {
                approval.Lines = await _Sql.QueryAsync("SELECT * FROM " + ReleaseApprovalsSchema.LinesTable + " WHERE approval_id = @id ORDER BY ordinal;",
                    cmd => _Sql.Add(cmd, "@id", approval.Id), ReadReleaseApprovalLine, token).ConfigureAwait(false);
            }

            return approvals;
        }

        private static SqlRow RowOf(ReleaseApproval approval)
        {
            return new SqlRow()
                .Value("id", approval.Id)
                .Value("tenant_id", approval.TenantId)
                .Value("release_id", approval.ReleaseId)
                .Value("vessel_id", approval.VesselId)
                .Value("lineage_id", approval.LineageId)
                .Value("kind", approval.Kind.ToString())
                .Value("state", approval.State.ToString())
                .Value("current_version", approval.CurrentVersion)
                .Value("proposed_version", approval.ProposedVersion)
                .Value("proposed_bump", approval.ProposedBump?.ToString())
                .Value("reason", approval.Reason)
                .Value("commit_hash", approval.CommitHash)
                .Value("change_set_hash", approval.ChangeSetHash)
                .Flag("first_release", approval.FirstRelease)
                .Value("permanence_note", approval.PermanenceNote)
                .Value("requested_by_user_id", approval.RequestedByUserId)
                .Value("requested_by_employee_id", approval.RequestedByEmployeeId)
                .Value("approved_version", approval.ApprovedVersion)
                .Value("answered_by_user_id", approval.AnsweredByUserId)
                .Date("answered_utc", approval.AnsweredUtc)
                .Value("comment", approval.Comment)
                .Date("created_utc", approval.CreatedUtc)
                .Date("last_update_utc", approval.LastUpdateUtc);
        }

        private ReleaseApproval ReadReleaseApproval(DbDataReader reader)
        {
            return new ReleaseApproval
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ReleaseApprovalKindEnum.Version),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ReleaseApprovalStateEnum.Open),
                CurrentVersion = BlackBoxSqlDialect.ReadString(reader["current_version"]),
                ProposedVersion = BlackBoxSqlDialect.ReadString(reader["proposed_version"]),
                ProposedBump = BlackBoxSqlDialect.ReadNullableEnum<VersionBumpEnum>(reader["proposed_bump"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                CommitHash = BlackBoxSqlDialect.ReadString(reader["commit_hash"]),
                ChangeSetHash = BlackBoxSqlDialect.ReadString(reader["change_set_hash"]),
                FirstRelease = BlackBoxSqlDialect.ReadBool(reader["first_release"], false),
                PermanenceNote = BlackBoxSqlDialect.ReadString(reader["permanence_note"]),
                RequestedByUserId = BlackBoxSqlDialect.ReadString(reader["requested_by_user_id"]),
                RequestedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["requested_by_employee_id"]),
                ApprovedVersion = BlackBoxSqlDialect.ReadString(reader["approved_version"]),
                AnsweredByUserId = BlackBoxSqlDialect.ReadString(reader["answered_by_user_id"]),
                AnsweredUtc = _Sql.ReadDate(reader["answered_utc"]),
                Comment = BlackBoxSqlDialect.ReadString(reader["comment"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        private static SqlRow RowOf(ReleaseApprovalLine line)
        {
            return new SqlRow()
                .Value("approval_id", line.ApprovalId)
                .Value("ordinal", line.Ordinal)
                .Value("kind", line.Kind.ToString())
                .Value("label", line.Label)
                .Value("detail", line.Detail)
                .Value("reference", line.Reference);
        }

        private ReleaseApprovalLine ReadReleaseApprovalLine(DbDataReader reader)
        {
            return new ReleaseApprovalLine
            {
                ApprovalId = BlackBoxSqlDialect.ReadString(reader["approval_id"]) ?? "",
                Ordinal = (int)BlackBoxSqlDialect.ReadLong(reader["ordinal"], 0),
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ReleaseApprovalLineKindEnum.Note),
                Label = BlackBoxSqlDialect.ReadString(reader["label"]) ?? "",
                Detail = BlackBoxSqlDialect.ReadString(reader["detail"]),
                Reference = BlackBoxSqlDialect.ReadString(reader["reference"])
            };
        }
    }
}
