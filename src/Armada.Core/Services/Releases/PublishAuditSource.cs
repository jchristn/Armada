namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Adds the stages, the pushes and the withdrawal of a release to its record (AG-8.21).
    /// </summary>
    public sealed class PublishAuditSource : IReleaseAuditSource
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        public PublishAuditSource(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task AddAsync(ReleaseAudit audit, Release release, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(audit);
            ArgumentNullException.ThrowIfNull(release);
            ReleaseRun? run = await _Database.ReleaseRuns.ReadAsync(release.Id, token).ConfigureAwait(false);
            if (run == null || run.TenantId != audit.TenantId) return;
            foreach (PublishIntent intent in await _Database.PublishIntents.EnumerateByReleaseAsync(release.Id, token).ConfigureAwait(false))
            {
                PackageRegistry? registry = await _Database.Registries.ReadAsync(run.TenantId, intent.RegistryId, token).ConfigureAwait(false);
                audit.Acts.Add(new ReleaseAuditAct
                {
                    Kind = ReleaseAuditActKindEnum.RegistryPush, Summary = intent.Package + " " + intent.Version + " to " + (registry?.Name ?? intent.RegistryId) + (intent.AlreadyPublished ? ", which held it already" : ""),
                    Outcome = intent.State.ToString(), EmployeeId = intent.EmployeeId, MissionId = intent.MissionId, Hash = intent.RegistryDigest ?? intent.ExpectedDigest, Url = registry?.Url, ReferenceId = intent.Id,
                    OccurredUtc = intent.PushedUtc ?? intent.PushStartedUtc ?? intent.CreatedUtc
                });
            }

            foreach (ReleaseApproval approval in (await _Database.ReleaseApprovals.EnumerateByReleaseAsync(release.Id, token).ConfigureAwait(false)).Where(a => a.Kind == ReleaseApprovalKindEnum.Withdrawal))
            {
                audit.Acts.Add(new ReleaseAuditAct
                {
                    Kind = ReleaseAuditActKindEnum.Approval, Summary = "Withdrawal of " + approval.CurrentVersion + ": " + approval.Reason, Outcome = approval.State.ToString(), PersonId = approval.AnsweredByUserId,
                    ReferenceId = approval.Id, OccurredUtc = approval.AnsweredUtc ?? approval.CreatedUtc
                });
            }

            List<string> listed = audit.Acts.Where(a => a.MissionId != null).Select(a => a.MissionId!).ToList();
            foreach (string id in new[] { run.PrepareMissionId, run.VerifyMissionId }.Where(i => i != null && !listed.Contains(i)).Select(i => i!))
            {
                Mission? mission = await _Database.Missions.ReadAsync(run.TenantId, id, token).ConfigureAwait(false);
                if (mission == null) continue;
                audit.Acts.Add(new ReleaseAuditAct
                {
                    Kind = id == run.VerifyMissionId ? ReleaseAuditActKindEnum.Verify : ReleaseAuditActKindEnum.OtherStage, Summary = mission.Title, Outcome = mission.Status.ToString(), EmployeeId = mission.EmployeeId,
                    RevisionId = mission.RevisionId, MissionId = mission.Id, Hash = id == run.VerifyMissionId ? run.VerifiedCommit : null, ReferenceId = mission.Id, OccurredUtc = mission.CompletedUtc ?? mission.LastUpdateUtc
                });
            }
        }
    }
}
