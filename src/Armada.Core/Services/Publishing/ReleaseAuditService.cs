namespace Armada.Core.Services.Publishing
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
    using SyslogLogging;

    /// <summary>
    /// Puts the record of a release together (AG-8.21): who approved the version, who built, verified and published it, under which
    /// grant, on which host, with which hashes, to which addresses, and every outward post made for it. It names what it does not
    /// know, so a gap is never taken for a clean record. It holds names and hashes and never a secret value.
    /// </summary>
    public sealed class ReleaseAuditService
    {
        #region Public-Members

        /// <summary>
        /// Most acts in one record.
        /// </summary>
        public const int MaxActs = 1000;

        /// <summary>
        /// Reads the approval of a release (AG-8.11), or null.
        /// </summary>
        public IReleaseApprovalReader? Approvals { get; set; } = null;

        /// <summary>
        /// What other parts of Armada add: publish intents, and deliveries of secrets.
        /// </summary>
        public List<IReleaseAuditSource> Sources { get; } = new List<IReleaseAuditSource>();

        #endregion

        #region Private-Members

        private const string _Header = "[ReleaseAuditService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ReleaseAuditService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The record of a release.
        /// </summary>
        /// <param name="release">The release, which the caller may read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record.</returns>
        /// <exception cref="ArgumentNullException">release is null.</exception>
        public async Task<ReleaseAudit> ReadAsync(Release release, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(release);
            string tenantId = release.TenantId ?? Constants.DefaultTenantId;
            ReleaseAudit audit = new ReleaseAudit
            {
                ReleaseId = release.Id,
                TenantId = tenantId,
                VesselId = release.VesselId,
                VesselName = release.VesselId == null ? null : (await _Database.Vessels.ReadAsync(tenantId, release.VesselId, token).ConfigureAwait(false))?.Name,
                Title = release.Title,
                Version = release.Version,
                TagName = release.TagName,
                Status = release.Status,
                PublishedUtc = release.PublishedUtc,
                Artifacts = release.Artifacts.Take(CollectionLimits.MaxLinkedIds).ToList()
            };
            if (audit.Artifacts.Count < release.Artifacts.Count) audit.Truncated = true;
            await AddApprovalAsync(audit, tenantId, token).ConfigureAwait(false);
            await AddStagesAsync(audit, release, tenantId, token).ConfigureAwait(false);
            await AddWorkflowAsync(audit, tenantId, token).ConfigureAwait(false);
            await AddPostsAsync(audit, tenantId, token).ConfigureAwait(false);
            await AddUpdatesAsync(audit, tenantId, token).ConfigureAwait(false);
            foreach (IReleaseAuditSource source in Sources)
            {
                try
                {
                    await source.AddAsync(audit, release, token).ConfigureAwait(false);
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    // A part that cannot be read is a gap the reader has to know about.
                    _Logging.Warn(_Header + source.GetType().Name + " failed for release " + release.Id + ": " + e.Message);
                    audit.Missing.Add("A part of the record could not be read (" + source.GetType().Name + ").");
                }
            }

            audit.Acts = audit.Acts.OrderBy(a => a.OccurredUtc).ToList();
            await NameAsync(audit, tenantId, token).ConfigureAwait(false);
            Finish(audit);
            return audit;
        }

        #endregion

        #region Private-Methods

        private async Task AddApprovalAsync(ReleaseAudit audit, string tenantId, CancellationToken token)
        {
            ReleaseApprovalFacts? approval = Approvals == null ? null : await Approvals.FindAsync(tenantId, audit.ReleaseId, token).ConfigureAwait(false);
            if (approval == null) return;
            audit.Acts.Add(new ReleaseAuditAct
            {
                Kind = ReleaseAuditActKindEnum.Approval,
                Summary = "Approved version " + approval.Version + (approval.Commit == null ? "" : " at commit " + approval.Commit),
                Outcome = "Approved",
                PersonId = approval.ApprovedByUserId,
                PersonName = approval.ApprovedByName,
                Hash = approval.Commit,
                ReferenceId = approval.Id,
                OccurredUtc = approval.ApprovedUtc
            });
            if (audit.Version != null && approval.Version != audit.Version) audit.Missing.Add("The approval is for version " + approval.Version + " and the release says " + audit.Version + ".");
        }

        private async Task AddStagesAsync(ReleaseAudit audit, Release release, string tenantId, CancellationToken token)
        {
            Dictionary<string, Mission> missions = new Dictionary<string, Mission>(StringComparer.Ordinal);
            foreach (string missionId in release.MissionIds)
            {
                if (missions.Count >= MaxActs) break;
                Mission? mission = await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false);
                if (mission != null) missions[mission.Id] = mission;
                else audit.Missing.Add("Mission " + missionId + " of the release no longer exists.");
            }

            foreach (string voyageId in release.VoyageIds)
            {
                foreach (Mission mission in await _Database.Missions.EnumerateByVoyageAsync(tenantId, voyageId, token).ConfigureAwait(false))
                {
                    if (missions.Count < MaxActs) missions[mission.Id] = mission;
                    else audit.Truncated = true;
                }
            }

            foreach (Mission mission in missions.Values)
            {
                DutyEnum duty = DutyResolver.OfOrBuild(mission);
                audit.Acts.Add(new ReleaseAuditAct
                {
                    Kind = KindOf(duty),
                    Summary = duty + ": " + mission.Title,
                    Outcome = mission.Status.ToString(),
                    EmployeeId = mission.EmployeeId,
                    RevisionId = mission.RevisionId,
                    MissionId = mission.Id,
                    HostId = mission.AssignedHarborId ?? ToolchainService.AdmiralHostId,
                    Hash = mission.CommitHash,
                    Url = mission.PrUrl,
                    ReferenceId = mission.Id,
                    OccurredUtc = mission.CompletedUtc ?? mission.LastUpdateUtc
                });
            }
        }

        private async Task AddWorkflowAsync(ReleaseAudit audit, string tenantId, CancellationToken token)
        {
            ReleaseWorkflow? workflow = await _Database.ReleaseWorkflows.ReadAsync(tenantId, audit.ReleaseId, token).ConfigureAwait(false);
            if (workflow == null) return;
            audit.Acts.Add(new ReleaseAuditAct
            {
                Kind = ReleaseAuditActKindEnum.Publish,
                Summary = "Workflow " + workflow.Workflow + " published version " + workflow.Version + (workflow.Publisher == ReleasePublisherEnum.WorkflowOnTag ? " on tag " + workflow.TagName : ""),
                Outcome = workflow.State.ToString(),
                EmployeeId = workflow.EmployeeId,
                Hash = workflow.Commit,
                Url = workflow.RunUrl,
                ReferenceId = workflow.ApprovalId,
                OccurredUtc = workflow.CompletedUtc ?? workflow.CreatedUtc
            });
        }

        private async Task AddPostsAsync(ReleaseAudit audit, string tenantId, CancellationToken token)
        {
            List<OutwardPost> posts = await _Database.OutwardPosts.ListByReleaseAsync(tenantId, audit.ReleaseId, MaxActs, token).ConfigureAwait(false);
            if (posts.Count >= MaxActs) audit.Truncated = true;
            foreach (OutwardPost post in posts)
            {
                audit.Acts.Add(new ReleaseAuditAct
                {
                    Kind = ReleaseAuditActKindEnum.OutwardPost,
                    Summary = post.Kind + " on " + post.Channel + " " + post.Target,
                    Outcome = post.State.ToString(),
                    PersonId = post.EmployeeId == null ? post.UserId : null,
                    EmployeeId = post.EmployeeId,
                    EmployeeName = post.EmployeeName,
                    RevisionId = post.RevisionId,
                    MissionId = post.MissionId,
                    Hash = post.TextHash,
                    Url = post.Url,
                    ReferenceId = post.Id,
                    OccurredUtc = post.CreatedUtc
                });
            }
        }

        private async Task AddUpdatesAsync(ReleaseAudit audit, string tenantId, CancellationToken token)
        {
            Propagation? propagation = await _Database.Propagations.ReadByReleaseAsync(tenantId, audit.ReleaseId, token).ConfigureAwait(false);
            if (propagation == null) return;
            audit.Acts.Add(new ReleaseAuditAct
            {
                Kind = ReleaseAuditActKindEnum.DependentUpdates,
                Summary = "Updates in " + propagation.TargetCount + (propagation.TargetCount == 1 ? " repository, " : " repositories, ") + propagation.LeftForPersonCount + " left for a person",
                Outcome = propagation.State.ToString(),
                EmployeeId = propagation.EmployeeId,
                RevisionId = propagation.RevisionId,
                ReferenceId = propagation.Id,
                OccurredUtc = propagation.CreatedUtc
            });
        }

        private async Task NameAsync(ReleaseAudit audit, string tenantId, CancellationToken token)
        {
            Dictionary<string, string?> employees = new Dictionary<string, string?>(StringComparer.Ordinal);
            Dictionary<string, string?> people = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (ReleaseAuditAct act in audit.Acts)
            {
                if (act.EmployeeId != null && act.EmployeeName == null)
                {
                    if (!employees.TryGetValue(act.EmployeeId, out string? name)) employees[act.EmployeeId] = name = (await _Database.Employees.ReadAsync(tenantId, act.EmployeeId, token).ConfigureAwait(false))?.Name;
                    act.EmployeeName = name;
                }

                if (act.PersonId != null && act.PersonName == null)
                {
                    if (!people.TryGetValue(act.PersonId, out string? name)) people[act.PersonId] = name = PersonName.Of(await _Database.Users.ReadByIdAsync(act.PersonId, token).ConfigureAwait(false), act.PersonId);
                    act.PersonName = name;
                }
            }
        }

        private static void Finish(ReleaseAudit audit)
        {
            if (!Has(audit, ReleaseAuditActKindEnum.Approval)) audit.Missing.Add("No approval of the version is recorded.");
            if (!Has(audit, ReleaseAuditActKindEnum.Build)) audit.Missing.Add("No stage that built it is recorded.");
            if (!Has(audit, ReleaseAuditActKindEnum.Verify)) audit.Missing.Add("No stage that verified it is recorded.");
            if (!Has(audit, ReleaseAuditActKindEnum.Publish) && !Has(audit, ReleaseAuditActKindEnum.RegistryPush)) audit.Missing.Add("No publishing act is recorded.");
            if (audit.Acts.Count > MaxActs)
            {
                audit.Acts = audit.Acts.Take(MaxActs).ToList();
                audit.Truncated = true;
            }

            if (audit.Truncated) audit.Missing.Add("The release has more acts than one record holds.");
            if (audit.Missing.Count > CollectionLimits.MaxLinkedIds) audit.Missing = audit.Missing.Take(CollectionLimits.MaxLinkedIds).ToList();
        }

        private static bool Has(ReleaseAudit audit, ReleaseAuditActKindEnum kind)
        {
            return audit.Acts.Any(a => a.Kind == kind);
        }

        private static ReleaseAuditActKindEnum KindOf(DutyEnum duty)
        {
            if (PropagationService.IsRelease(duty)) return ReleaseAuditActKindEnum.Publish;
            switch (duty)
            {
                case DutyEnum.Build: return ReleaseAuditActKindEnum.Build;
                case DutyEnum.Test:
                case DutyEnum.Lint:
                case DutyEnum.ReviewUsability:
                case DutyEnum.Judge: return ReleaseAuditActKindEnum.Verify;
                default: return ReleaseAuditActKindEnum.OtherStage;
            }
        }

        #endregion
    }
}
