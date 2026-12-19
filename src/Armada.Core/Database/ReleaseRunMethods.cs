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
    /// Release pipelines. The same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class ReleaseRunMethods : IReleaseRunMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal ReleaseRunMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<ReleaseRun> CreateAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            SqlRow row = RowOf(run);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, row.Insert(ReleaseRunsSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
                await WritePackagesAsync(conn, tx, run, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return run;
        }

        /// <inheritdoc />
        public async Task<ReleaseRun> UpdateAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            run.LastUpdateUtc = DateTime.UtcNow;
            SqlRow row = RowOf(run);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, row.Update(ReleaseRunsSchema.Table, null, "release_id"), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + ReleasePackagesSchema.Table + " WHERE release_id = @id;", cmd => _Sql.Add(cmd, "@id", run.ReleaseId), token).ConfigureAwait(false);
                await WritePackagesAsync(conn, tx, run, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return run;
        }

        /// <inheritdoc />
        public async Task<ReleaseRun?> ReadAsync(string releaseId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(releaseId)) throw new ArgumentNullException(nameof(releaseId));
            return (await SelectAsync("WHERE release_id = @release_id", cmd => _Sql.Add(cmd, "@release_id", releaseId), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<ReleaseRun?> ReadByMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            return (await SelectAsync("WHERE prepare_mission_id = @id OR verify_mission_id = @id OR publish_mission_id = @id", cmd => _Sql.Add(cmd, "@id", missionId), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<ReleaseRun>> EnumerateDueAsync(DateTime now, int limit, CancellationToken token = default)
        {
            return SelectAsync("WHERE state = 'Running' AND (next_check_utc IS NULL OR next_check_utc <= @now) ORDER BY last_update_utc, release_id" + _Sql.Page(0, limit), cmd => _Sql.AddDate(cmd, "@now", now), token);
        }

        /// <inheritdoc />
        public Task<List<ReleaseRun>> EnumerateWaitingAsync(string? tenantId, int limit, CancellationToken token = default)
        {
            return SelectAsync("WHERE state IN ('WaitingForPerson', 'Failed')" + (tenantId == null ? "" : " AND tenant_id = @tenant_id") + " ORDER BY last_update_utc DESC, release_id" + _Sql.Page(0, limit), cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<ReleaseRun>> EnumerateOpenForVesselAsync(string vesselId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return SelectAsync("WHERE vessel_id = @vessel_id AND state IN ('Running', 'WaitingForPerson', 'Failed') ORDER BY created_utc, release_id", cmd => _Sql.Add(cmd, "@vessel_id", vesselId), token);
        }

        private async Task<List<ReleaseRun>> SelectAsync(string clause, Action<DbCommand> bind, CancellationToken token)
        {
            List<ReleaseRun> runs = await _Sql.QueryAsync("SELECT * FROM " + ReleaseRunsSchema.Table + " " + clause + ";", bind, ReadReleaseRun, token).ConfigureAwait(false);
            foreach (ReleaseRun run in runs)
            {
                run.Packages = await _Sql.QueryAsync("SELECT * FROM " + ReleasePackagesSchema.Table + " WHERE release_id = @id ORDER BY ordinal;",
                    cmd => _Sql.Add(cmd, "@id", run.ReleaseId), ReadReleasePackage, token).ConfigureAwait(false);
            }

            return runs;
        }

        private async Task WritePackagesAsync(DbConnection conn, DbTransaction tx, ReleaseRun run, CancellationToken token)
        {
            for (int i = 0; i < run.Packages.Count; i++)
            {
                run.Packages[i].ReleaseId = run.ReleaseId;
                run.Packages[i].Ordinal = i;
                SqlRow row = RowOf(run.Packages[i]);
                await _Sql.ExecuteAsync(conn, tx, row.Insert(ReleasePackagesSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
            }
        }

        private static SqlRow RowOf(ReleaseRun run)
        {
            return new SqlRow()
                .Value("release_id", run.ReleaseId)
                .Value("tenant_id", run.TenantId)
                .Value("user_id", run.UserId)
                .Value("vessel_id", run.VesselId)
                .Value("lineage_id", run.LineageId)
                .Value("harbor_id", run.HarborId)
                .Value("employee_id", run.EmployeeId)
                .Value("verifier_employee_id", run.VerifierEmployeeId)
                .Value("stage", run.Stage.ToString())
                .Value("state", run.State.ToString())
                .Flag("dry_run", run.DryRun)
                .Value("branch_name", run.BranchName)
                .Value("base_commit", run.BaseCommit)
                .Value("release_commit", run.ReleaseCommit)
                .Value("verified_commit", run.VerifiedCommit)
                .Value("change_set_hash", run.ChangeSetHash)
                .Value("previous_tag", run.PreviousTag)
                .Value("previous_version", run.PreviousVersion)
                .Value("proposed_version", run.ProposedVersion)
                .Value("proposal_reason", run.ProposalReason)
                .Value("approved_version", run.ApprovedVersion)
                .Value("approved_by_user_id", run.ApprovedByUserId)
                .Value("approval_id", run.ApprovalId)
                .Value("prepare_mission_id", run.PrepareMissionId)
                .Value("verify_mission_id", run.VerifyMissionId)
                .Value("publish_mission_id", run.PublishMissionId)
                .Value("publish_registry_id", run.PublishRegistryId)
                .Date("stage_entered_utc", run.StageEnteredUtc)
                .Value("publish_attempts", run.PublishAttempts)
                .Flag("publish_consent", run.PublishConsent)
                .Value("confirm_attempts", run.ConfirmAttempts)
                .Date("next_check_utc", run.NextCheckUtc)
                .Value("blocked_condition", run.BlockedCondition?.ToString())
                .Value("message", run.Message)
                .Date("tag_pushed_utc", run.TagPushedUtc)
                .Date("created_utc", run.CreatedUtc)
                .Date("last_update_utc", run.LastUpdateUtc)
                .Date("completed_utc", run.CompletedUtc);
        }

        private ReleaseRun ReadReleaseRun(DbDataReader reader)
        {
            return new ReleaseRun
            {
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]) ?? "",
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                HarborId = BlackBoxSqlDialect.ReadString(reader["harbor_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                VerifierEmployeeId = BlackBoxSqlDialect.ReadString(reader["verifier_employee_id"]),
                Stage = BlackBoxSqlDialect.ReadEnum(reader["stage"], ReleaseStageEnum.Prepare),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], ReleaseRunStateEnum.Running),
                DryRun = BlackBoxSqlDialect.ReadBool(reader["dry_run"], false),
                BranchName = BlackBoxSqlDialect.ReadString(reader["branch_name"]),
                BaseCommit = BlackBoxSqlDialect.ReadString(reader["base_commit"]),
                ReleaseCommit = BlackBoxSqlDialect.ReadString(reader["release_commit"]),
                VerifiedCommit = BlackBoxSqlDialect.ReadString(reader["verified_commit"]),
                ChangeSetHash = BlackBoxSqlDialect.ReadString(reader["change_set_hash"]),
                PreviousTag = BlackBoxSqlDialect.ReadString(reader["previous_tag"]),
                PreviousVersion = BlackBoxSqlDialect.ReadString(reader["previous_version"]),
                ProposedVersion = BlackBoxSqlDialect.ReadString(reader["proposed_version"]),
                ProposalReason = BlackBoxSqlDialect.ReadString(reader["proposal_reason"]),
                ApprovedVersion = BlackBoxSqlDialect.ReadString(reader["approved_version"]),
                ApprovedByUserId = BlackBoxSqlDialect.ReadString(reader["approved_by_user_id"]),
                ApprovalId = BlackBoxSqlDialect.ReadString(reader["approval_id"]),
                PrepareMissionId = BlackBoxSqlDialect.ReadString(reader["prepare_mission_id"]),
                VerifyMissionId = BlackBoxSqlDialect.ReadString(reader["verify_mission_id"]),
                PublishMissionId = BlackBoxSqlDialect.ReadString(reader["publish_mission_id"]),
                PublishRegistryId = BlackBoxSqlDialect.ReadString(reader["publish_registry_id"]),
                StageEnteredUtc = _Sql.ReadDate(reader["stage_entered_utc"]),
                PublishAttempts = (int)BlackBoxSqlDialect.ReadLong(reader["publish_attempts"], 0),
                PublishConsent = BlackBoxSqlDialect.ReadBool(reader["publish_consent"], false),
                ConfirmAttempts = (int)BlackBoxSqlDialect.ReadLong(reader["confirm_attempts"], 0),
                NextCheckUtc = _Sql.ReadDate(reader["next_check_utc"]),
                BlockedCondition = BlackBoxSqlDialect.ReadNullableEnum<ReleaseConditionEnum>(reader["blocked_condition"]),
                Message = BlackBoxSqlDialect.ReadString(reader["message"]),
                TagPushedUtc = _Sql.ReadDate(reader["tag_pushed_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }

        private static SqlRow RowOf(ReleasePackage package)
        {
            return new SqlRow()
                .Value("release_id", package.ReleaseId)
                .Value("ordinal", package.Ordinal)
                .Value("registry_id", package.RegistryId)
                .Value("package", package.Package)
                .Value("file_name", package.FileName)
                .Value("artifact_id", package.ArtifactId)
                .Value("sha256", package.Sha256)
                .Value("digest", package.Digest)
                .Value("size_bytes", package.SizeBytes)
                .Value("publish_intent_id", package.PublishIntentId)
                .Flag("verified", package.Verified);
        }

        private ReleasePackage ReadReleasePackage(DbDataReader reader)
        {
            return new ReleasePackage
            {
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]) ?? "",
                Ordinal = (int)BlackBoxSqlDialect.ReadLong(reader["ordinal"], 0),
                RegistryId = BlackBoxSqlDialect.ReadString(reader["registry_id"]) ?? "",
                Package = BlackBoxSqlDialect.ReadString(reader["package"]) ?? "",
                FileName = BlackBoxSqlDialect.ReadString(reader["file_name"]) ?? "",
                ArtifactId = BlackBoxSqlDialect.ReadString(reader["artifact_id"]),
                Sha256 = BlackBoxSqlDialect.ReadString(reader["sha256"]),
                Digest = BlackBoxSqlDialect.ReadString(reader["digest"]),
                SizeBytes = (int)BlackBoxSqlDialect.ReadLong(reader["size_bytes"], 0),
                PublishIntentId = BlackBoxSqlDialect.ReadString(reader["publish_intent_id"]),
                Verified = BlackBoxSqlDialect.ReadBool(reader["verified"], false)
            };
        }
    }
}
