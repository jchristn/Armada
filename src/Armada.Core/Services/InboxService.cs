namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Builds the operator's inbox: a single consolidated list of items across the fleet that require a
    /// human's attention or action, read one page at a time (see <see cref="EnumerateAsync"/>). Two kinds of item qualify:
    ///
    /// - Awaiting your decision (human-in-the-loop): a mission in Review, a deployment pending approval, or an
    ///   proposal that you may approve.
    /// - Failed and needs intervention (autonomous work that could not finish on its own): a failed
    ///   mission, a mission whose work could not land, a failed merge, a failed or verification-failed
    ///   deployment, or a stalled captain.
    ///
    /// Purely informational state changes (completions, normal progress) are deliberately excluded --
    /// the inbox answers "is there anything waiting on me / that needs my attention?", not "what happened?".
    /// </summary>
    public class InboxService
    {
        #region Private-Members

        private readonly string _Header = "[InboxService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        // Pending CLI permission requests come from a query capped at 1000 (PagedQuery.MaxResults). They expire
        // within minutes, so that many waiting at once means something else is wrong; every other category is complete.
        private const int _MaxPendingCliPermissions = 1000;
        private readonly ArmadaSettings? _Settings = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver. Required.</param>
        /// <param name="logging">Logging module. Required.</param>
        public InboxService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Instantiate with the Admiral settings, which say who may decide about commands and how long an ignored model alert
        /// stays away.
        /// </summary>
        /// <param name="database">Database driver. Required.</param>
        /// <param name="logging">Logging module. Required.</param>
        /// <param name="settings">Admiral settings; null uses the defaults.</param>
        public InboxService(DatabaseDriver database, LoggingModule logging, ArmadaSettings? settings)
            : this(database, logging)
        {
            _Settings = settings;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Kinds in the order the inbox lists them: decisions and critical failures first, then the other items. Within a
        /// kind, items are newest first.
        /// </summary>
        public static readonly IReadOnlyList<string> KindOrder = InboxKindCatalog.All.Select(k => k.Name).ToList();

        /// <summary>
        /// Read one page of the inbox. Each kind is read from its own source one page at a time (missions, merge entries,
        /// and deployments are paged and counted in the database under the caller's scope), and the kinds follow
        /// <see cref="KindOrder"/>, newest first within a kind. TotalRecords is the exact count across kinds.
        /// </summary>
        /// <param name="auth">Caller authentication context, used to scope inbox items to the caller.</param>
        /// <param name="query">Paging query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of inbox items.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<InboxItem>> EnumerateAsync(AuthContext auth, EnumerationQuery query, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (query == null) throw new ArgumentNullException(nameof(query));
            return await SectionedPaging.PageAsync(query, await BuildSectionsAsync(auth, null, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Count the caller's inbox items of the given kinds without reading them (each source is counted with a
        /// one-row page).
        /// </summary>
        /// <param name="auth">Caller authentication context.</param>
        /// <param name="kinds">Kinds to count (InboxItemKinds values).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<long> CountAsync(AuthContext auth, IEnumerable<string> kinds, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (kinds == null) throw new ArgumentNullException(nameof(kinds));
            PagedQuery probe = new PagedQuery { MaxResults = CollectionLimits.MinPageSize };
            EnumerationResult<InboxItem> page = await SectionedPaging.PageAsync(probe, await BuildSectionsAsync(auth, new HashSet<string>(kinds, StringComparer.Ordinal), token).ConfigureAwait(false), token).ConfigureAwait(false);
            return page.TotalRecords;
        }

        #endregion

        #region Private-Methods

        private async Task<List<PagedSection<InboxItem>>> BuildSectionsAsync(AuthContext auth, HashSet<string>? kinds, CancellationToken token)
        {
            List<PagedSection<InboxItem>> sections = new List<PagedSection<InboxItem>>();
            foreach (string kind in KindOrder)
            {
                if (kinds != null && !kinds.Contains(kind)) continue;
                HashSet<string> snoozed = String.IsNullOrEmpty(auth.UserId) ? new HashSet<string>() : await _Database.InboxSnoozes.ReadActiveIdsAsync(auth.UserId, kind, DateTime.UtcNow, token).ConfigureAwait(false);
                switch (kind)
                {
                    case InboxItemKinds.Review:
                        sections.Add(MissionSection(auth, snoozed, kind, MissionStatusEnum.Review, ReviewItemAsync));
                        break;
                    case InboxItemKinds.LandingFailed:
                        sections.Add(MissionSection(auth, snoozed, kind, MissionStatusEnum.LandingFailed, (m, t) => Task.FromResult(LandingFailedItem(m))));
                        break;
                    case InboxItemKinds.Failed:
                        // An operator's own stop needs no attention (older stops were recorded as Failed); left out in
                        // the data source so the section's count stays exact.
                        sections.Add(MissionSection(auth, snoozed, kind, MissionStatusEnum.Failed, (m, t) => Task.FromResult(FailedItem(m)), MissionFailureKindEnum.OperatorAction));
                        break;
                    case InboxItemKinds.MergeFailed:
                        sections.Add(MergeFailedSection(auth, snoozed));
                        break;
                    case InboxItemKinds.DeploymentFailed:
                        sections.Add(DeploymentSection(auth, snoozed, kind, DeploymentStatusEnum.Failed));
                        sections.Add(DeploymentSection(auth, snoozed, kind, DeploymentStatusEnum.VerificationFailed));
                        break;
                    case InboxItemKinds.DeploymentApproval:
                        sections.Add(DeploymentSection(auth, snoozed, kind, DeploymentStatusEnum.PendingApproval));
                        break;
                    case InboxItemKinds.Proposal:
                        sections.Add(ProposalSection(auth, snoozed));
                        break;
                    case InboxItemKinds.CliPermission:
                        sections.Add(MemorySection(snoozed, kind, async t => (await PendingCliPermissionsAsync(auth, t).ConfigureAwait(false)).Select(r => CliPermissionItem(auth, r)).ToList()));
                        break;
                    case InboxItemKinds.ReleaseApproval:
                        sections.Add(ReleaseApprovalSection(auth, snoozed));
                        break;
                    case InboxItemKinds.KeyExpiry:
                        sections.Add(MemorySection(snoozed, kind, t => KeyExpiryItemsAsync(auth, t)));
                        break;
                    case InboxItemKinds.PropagationLeft:
                        sections.Add(PropagationLeftSection(auth, snoozed));
                        break;
                    case InboxItemKinds.WakeAttention:
                        sections.Add(MemorySection(snoozed, kind, t => WakeAttentionItemsAsync(auth, t)));
                        break;
                    case InboxItemKinds.BackgroundJobFailed:
                        sections.Add(BackgroundJobSection(auth, snoozed));
                        break;
                    case InboxItemKinds.ModelAlert:
                        sections.Add(ModelAlertSection(auth, snoozed));
                        break;
                    case InboxItemKinds.SelectionBlocked:
                        sections.Add(SelectionBlockedSection(auth, snoozed));
                        break;
                    case InboxItemKinds.CardChanged:
                        // Remote employees are a registered set too.
                        sections.Add(MemorySection(snoozed, kind, t => ChangedCardItemsAsync(auth, t)));
                        break;
                    case InboxItemKinds.StalledCaptain:
                        // Captains are a registered set (not operational rows that accumulate), so the stalled ones are read
                        // together and paged here.
                        sections.Add(MemorySection(snoozed, kind, async t => (await CaptainsByStateAsync(auth, CaptainStateEnum.Stalled, t).ConfigureAwait(false))
                            .OrderByDescending(c => c.LastUpdateUtc).ThenBy(c => c.Id, StringComparer.Ordinal).Select(StalledCaptainItem).ToList()));
                        break;
                }
            }

            return sections;
        }

        private PagedSection<InboxItem> MissionSection(AuthContext auth, HashSet<string> snoozed, string kind, MissionStatusEnum status, Func<Mission, CancellationToken, Task<InboxItem>> map, MissionFailureKindEnum? excludeFailureKind = null)
        {
            return Guarded(kind, async (window, token) =>
            {
                EnumerationQuery query = new EnumerationQuery { Status = status.ToString(), ExcludeFailureKind = excludeFailureKind, ExcludeIds = snoozed };
                query.CopyPagingFrom(window);
                EnumerationResult<Mission> page = await EnumerationScope.EnumerateScopedAsync(auth, query,
                    q => _Database.Missions.EnumerateAsync(q, token),
                    (t, q) => _Database.Missions.EnumerateAsync(t, q, token),
                    (t, u, q) => _Database.Missions.EnumerateAsync(t, u, q, token)).ConfigureAwait(false);
                List<InboxItem> items = new List<InboxItem>();
                foreach (Mission mission in page.Objects) items.Add(await map(mission, token).ConfigureAwait(false));
                return EnumerationResult<InboxItem>.Create(query, items, page.TotalRecords);
            });
        }

        private PagedSection<InboxItem> MergeFailedSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.MergeFailed, async (window, token) =>
            {
                EnumerationQuery query = new EnumerationQuery { Status = MergeStatusEnum.Failed.ToString(), ExcludeIds = snoozed };
                query.CopyPagingFrom(window);
                EnumerationResult<MergeEntry> page = await EnumerationScope.EnumerateScopedAsync(auth, query,
                    q => _Database.MergeEntries.EnumerateAsync(q, token),
                    (t, q) => _Database.MergeEntries.EnumerateAsync(t, q, token),
                    (t, u, q) => _Database.MergeEntries.EnumerateAsync(t, u, q, token)).ConfigureAwait(false);
                List<InboxItem> items = new List<InboxItem>();
                foreach (MergeEntry entry in page.Objects)
                {
                    string? missionTitle = await MergeEntryMissionTitleAsync(entry, token).ConfigureAwait(false);
                    items.Add(new InboxItem
                    {
                        Kind = InboxItemKinds.MergeFailed,
                        Severity = InboxSeverityEnum.Critical,
                        EntityName = entry.TargetBranch,
                        EntityType = "merge_entry",
                        EntityId = entry.Id,
                        Href = "/merge-queue/" + entry.Id
                    }.Say(new ServerMessage(ServerMessages.InboxMergeFailed, "subject", missionTitle ?? entry.BranchName, "target", entry.TargetBranch),
                        MergeFailedDetail(entry, missionTitle)));
                }

                return EnumerationResult<InboxItem>.Create(query, items, page.TotalRecords);
            });
        }

        private PagedSection<InboxItem> DeploymentSection(AuthContext auth, HashSet<string> snoozed, string kind, DeploymentStatusEnum status)
        {
            return Guarded(kind + ":" + status, async (window, token) =>
            {
                DeploymentQuery query = new DeploymentQuery { Status = status, ExcludeIds = snoozed };
                query.CopyPagingFrom(window);
                if (!auth.IsAdmin)
                {
                    query.TenantId = auth.TenantId;
                    if (!auth.IsTenantAdmin) query.UserId = auth.UserId;
                }

                EnumerationResult<Deployment> page = await _Database.Deployments.EnumerateAsync(query, token).ConfigureAwait(false);
                List<InboxItem> items = page.Objects.Select(d => status == DeploymentStatusEnum.PendingApproval ? DeploymentApprovalItem(d) : DeploymentFailedItem(d)).ToList();
                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        private PagedSection<InboxItem> BackgroundJobSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.BackgroundJobFailed, async (window, token) =>
            {
                JobQuery query = new JobQuery { NeedsAttentionOnly = true, ExcludeIds = snoozed };
                query.CopyPagingFrom(window);
                if (!auth.IsAdmin)
                {
                    query.TenantId = auth.TenantId;
                    if (!auth.IsTenantAdmin) query.UserId = auth.UserId;
                    if (String.IsNullOrEmpty(query.TenantId) || (!auth.IsTenantAdmin && String.IsNullOrEmpty(query.UserId)))
                        return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                }
                EnumerationResult<Job> page = await _Database.Jobs.EnumeratePageAsync(query, token).ConfigureAwait(false);
                List<InboxItem> items = page.Objects.Select(job => new InboxItem
                {
                    Kind = InboxItemKinds.BackgroundJobFailed, Severity = InboxSeverityEnum.Warning,
                    EntityName = job.Name, EntityType = "job", EntityId = job.Id,
                    Href = JobActivity.Href(job)
                }.Say(JobActivity.FailedTitle(job), String.IsNullOrWhiteSpace(job.ErrorReason)
                    ? new ServerMessage(ServerMessages.InboxJobFailedDetail)
                    : new ServerMessage(ServerMessages.InboxJobFailedReasonDetail, "reason", job.ErrorReason))).ToList();
                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        /// <summary>Minutes an operator-actionable selection wait lasts before it becomes a Needs You item.</summary>
        public const int SelectionBlockedMinutes = 15;

        private PagedSection<InboxItem> SelectionBlockedSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.SelectionBlocked, async (window, token) =>
            {
                string? tenant = auth.IsAdmin ? null : auth.TenantId;
                string? user = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId;
                if (!auth.IsAdmin && (String.IsNullOrEmpty(tenant) || (!auth.IsTenantAdmin && String.IsNullOrEmpty(user))))
                    return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                EnumerationResult<CaptainSelectionWaitingItem> page = await _Database.CaptainSelections.EnumerateActionableWaitsAsync(tenant, user,
                    UsageSelectionReasonCodes.OperatorActionable, DateTime.UtcNow.AddMinutes(-SelectionBlockedMinutes), window, token, snoozed).ConfigureAwait(false);
                List<InboxItem> items = page.Objects.Select(SelectionBlockedItem).ToList();
                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        private static InboxItem SelectionBlockedItem(CaptainSelectionWaitingItem wait)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.SelectionBlocked,
                Severity = InboxSeverityEnum.Warning,
                EntityName = wait.MissionTitle,
                EntityType = "mission",
                EntityId = wait.MissionId,
                Href = "/missions/" + Uri.EscapeDataString(wait.MissionId)
            }.Say(new ServerMessage(ServerMessages.InboxSelectionBlocked, "mission", wait.MissionTitle), new ServerMessage(UsageSelectionText.ReasonKey(wait.ReasonCode)));
        }

        private PagedSection<InboxItem> ModelAlertSection(AuthContext auth, HashSet<string> snoozed)
        {
            // Model alerts are advisory and only an admin can apply their suggested actions, so only admins see them.
            return Guarded(InboxItemKinds.ModelAlert, async (window, token) =>
            {
                if (!auth.IsAdmin && !(auth.IsTenantAdmin && !String.IsNullOrEmpty(auth.TenantId)))
                    return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                DateTime now = DateTime.UtcNow;
                ModelAlertQuery query = new ModelAlertQuery
                {
                    TenantId = auth.IsAdmin ? null : auth.TenantId,
                    Status = ModelAlertStatusEnum.Open,
                    NotIgnoredAtUtc = now,
                    ExcludeIds = snoozed
                };
                query.CopyPagingFrom(window);
                EnumerationResult<ModelAlert> page = await _Database.ModelAlerts.EnumerateAsync(query, token).ConfigureAwait(false);
                ModelAlertActionPlanner planner = new ModelAlertActionPlanner(_Database);
                int ignoreDays = _Settings?.ModelAlerts.DefaultIgnoreDays ?? 7;
                List<InboxItem> items = new List<InboxItem>();
                foreach (ModelAlert alert in page.Objects)
                {
                    alert.SuggestedActions = (await planner.PlanAsync(alert, auth, ignoreDays, token).ConfigureAwait(false)).Actions;
                    items.Add(ModelAlertItem(alert));
                }
                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        private PagedSection<InboxItem> ReleaseApprovalSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.ReleaseApproval, async (window, token) =>
            {
                EnumerationQuery query = new EnumerationQuery { ExcludeIds = snoozed };
                query.CopyPagingFrom(window);
                string? user = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId ?? "";
                EnumerationResult<ReleaseApproval> page = await _Database.ReleaseApprovals.EnumerateAsync(query, auth.IsAdmin ? null : auth.TenantId ?? "", ReleaseApprovalStateEnum.Open, user, token).ConfigureAwait(false);
                List<InboxItem> items = new List<InboxItem>();
                foreach (ReleaseApproval approval in page.Objects)
                {
                    Vessel? vessel = approval.VesselId == null ? null : await _Database.Vessels.ReadAsync(approval.VesselId, token).ConfigureAwait(false);
                    string name = vessel?.Name ?? approval.ReleaseId;
                    bool withdrawal = approval.Kind == ReleaseApprovalKindEnum.Withdrawal;
                    string version = (withdrawal ? approval.CurrentVersion : approval.ProposedVersion) ?? "";
                    items.Add(new InboxItem
                    {
                        Kind = InboxItemKinds.ReleaseApproval, Severity = InboxSeverityEnum.Warning, EntityName = name, EntityType = "release_approval", EntityId = approval.Id,
                        ExecutiveId = approval.RequestedByEmployeeId, Href = "/releases/" + approval.ReleaseId + "?approval=" + approval.Id
                    }.Say(new ServerMessage(withdrawal ? ServerMessages.InboxReleaseWithdrawal : ServerMessages.InboxReleaseApproval, "vessel", name, "version", version),
                        new ServerMessage(withdrawal ? ServerMessages.InboxReleaseWithdrawalDetail : ServerMessages.InboxReleaseApprovalDetail)));
                }

                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        private PagedSection<InboxItem> PropagationLeftSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.PropagationLeft, async (window, token) =>
            {
                EnumerationQuery query = new EnumerationQuery { ExcludeIds = snoozed };
                query.CopyPagingFrom(window);
                string? user = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId ?? "";
                EnumerationResult<Propagation> page = await _Database.Propagations.EnumerateLeftAsync(query, auth.IsAdmin ? null : auth.TenantId ?? "", user, token).ConfigureAwait(false);
                return EnumerationResult<InboxItem>.Create(window, page.Objects.Select(p => new InboxItem
                {
                    Kind = InboxItemKinds.PropagationLeft, Severity = InboxSeverityEnum.Warning, EntityName = p.SourceVesselName, EntityType = "propagation", EntityId = p.Id, Href = "/releases/" + p.ReleaseId + "?propagation=" + p.Id
                }.Say(new ServerMessage(ServerMessages.InboxPropagationLeft, "vessel", p.SourceVesselName, "version", p.Version ?? ""),
                    new ServerMessage(ServerMessages.InboxPropagationLeftDetail, "count", p.LeftForPersonCount.ToString(System.Globalization.CultureInfo.InvariantCulture), "vessels", String.Join(", ", p.Targets.Where(t => t.State == PropagationTargetStateEnum.LeftForPerson).Select(t => t.VesselName))))).ToList(), page.TotalRecords);
            });
        }

        // Only an administrator can replace a key, so only administrators are told.
        private async Task<List<InboxItem>> KeyExpiryItemsAsync(AuthContext auth, CancellationToken token)
        {
            if (!auth.IsAdmin && !auth.IsTenantAdmin || String.IsNullOrEmpty(auth.TenantId)) return new List<InboxItem>();
            return (await new RegistryKeyReader(_Database).KeysNeedingAttentionAsync(auth.TenantId, token).ConfigureAwait(false)).Select(key => new InboxItem
            {
                Kind = InboxItemKinds.KeyExpiry, Severity = RegistryKeyMessages.NeedsPush(key) ? InboxSeverityEnum.Warning : InboxSeverityEnum.Info, EntityName = key.SecretName, EntityType = "secret",
                EntityId = key.SecretId, Href = "/server?tab=vault&secret=" + key.SecretId, RegistryKey = key, ExpiresUtc = key.ExpiresUtc
            }.Say(RegistryKeyMessages.Title(key), RegistryKeyMessages.Detail(key))).ToList();
        }

        private static InboxItem ModelAlertItem(ModelAlert alert)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.ModelAlert,
                Severity = InboxSeverityEnum.Info,
                EntityName = String.IsNullOrWhiteSpace(alert.Model) ? alert.ProfileId : alert.Model,
                EntityType = "model_alert",
                EntityId = alert.Id,
                Href = "/inbox?modelAlert=" + alert.Id,
                ModelAlert = alert
            }.Say(ModelAlertMessages.Title(alert), ModelAlertMessages.Detail(alert));
        }

        private PagedSection<InboxItem> MemorySection(HashSet<string> snoozed, string kind, Func<CancellationToken, Task<List<InboxItem>>> load)
        {
            List<InboxItem>? loaded = null;
            return Guarded(kind, async (window, token) =>
            {
                loaded ??= (await load(token).ConfigureAwait(false)).Where(i => i.EntityId == null || !snoozed.Contains(i.EntityId)).ToList();
                return EnumerationResult<InboxItem>.Page(window, loaded);
            });
        }

        private PagedSection<InboxItem> Guarded(string name, PageFetchDelegate<InboxItem> fetch)
        {
            // One failing source leaves its kind out of the inbox (with a warning) instead of failing the whole read.
            return new PagedSection<InboxItem>(name, async (window, token) =>
            {
                try
                {
                    EnumerationResult<InboxItem> page = await fetch(window, token).ConfigureAwait(false);
                    foreach (InboxItem item in page.Objects) Declare(item);
                    return page;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "error reading inbox source " + name + ": " + ex.ToString());
                    return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                }
            });
        }

        private static void Declare(InboxItem item)
        {
            InboxKind? kind = InboxKindCatalog.Find(item.Kind);
            item.Id = item.EntityId ?? "";
            item.Tier = item.Kind == InboxItemKinds.KeyExpiry && RegistryKeyMessages.NeedsPush(item.RegistryKey) ? InboxTierEnum.Decision : kind?.Tier ?? InboxTierEnum.Problem;
            if (item.Options.Count == 0) item.Options = kind?.Options.Select(o => o.Name).ToList() ?? new List<string>();
        }

        private async Task<InboxItem> ReviewItemAsync(Mission mission, CancellationToken token)
        {
            Voyage? approvalVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            RunApprovalOptions? approvalOptions = approvalVoyage?.ApprovalOptions;
            bool overdue = mission.ReviewDeadlineUtc.HasValue && mission.ReviewDeadlineUtc.Value < DateTime.UtcNow;
            return new InboxItem
            {
                Kind = InboxItemKinds.Review,
                ExpiresUtc = approvalOptions == null ? null : mission.ReviewDeadlineUtc,
                TimeoutDecision = approvalOptions?.TimeoutDecision,
                Severity = overdue ? InboxSeverityEnum.Critical : InboxSeverityEnum.Warning,
                EntityName = mission.Title,
                EntityType = "mission",
                EntityId = mission.Id,
                Href = "/missions/" + mission.Id
            }.Say(new ServerMessage(ServerMessages.InboxReview, "mission", mission.Title),
                new ServerMessage(overdue ? ServerMessages.InboxReviewOverdueDetail : ServerMessages.InboxReviewDetail));
        }

        private static InboxItem LandingFailedItem(Mission mission)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.LandingFailed,
                Severity = InboxSeverityEnum.Critical,
                EntityName = mission.Title,
                EntityType = "mission",
                EntityId = mission.Id,
                Href = "/missions/" + mission.Id
            }.SayOrQuote(new ServerMessage(ServerMessages.InboxLandingFailed, "mission", mission.Title), mission.FailureReason, new ServerMessage(ServerMessages.InboxLandingFailedDetail));
        }

        private static InboxItem FailedItem(Mission mission)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.Failed,
                Severity = InboxSeverityEnum.Warning,
                EntityName = mission.Title,
                EntityType = "mission",
                EntityId = mission.Id,
                Href = "/missions/" + mission.Id
            }.SayOrQuote(new ServerMessage(ServerMessages.InboxFailed, "mission", mission.Title), mission.FailureReason, new ServerMessage(ServerMessages.InboxFailedDetail));
        }

        private static InboxItem StalledCaptainItem(Captain captain)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.StalledCaptain,
                Severity = InboxSeverityEnum.Warning,
                EntityName = captain.Name,
                EntityType = "captain",
                EntityId = captain.Id,
                Href = "/captains/" + captain.Id
            }.Say(new ServerMessage(ServerMessages.InboxStalledCaptain, "captain", captain.Name), new ServerMessage(ServerMessages.InboxStalledCaptainDetail));
        }

        private async Task<List<InboxItem>> ChangedCardItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            if (!auth.IsAdmin && String.IsNullOrEmpty(auth.TenantId)) return items;
            foreach (RemoteAgent agent in await _Database.RemoteAgents.EnumerateChangedCardsAsync(auth.IsAdmin ? null : auth.TenantId, token).ConfigureAwait(false))
            {
                Employee? employee = await _Database.Employees.ReadAsync(agent.EmployeeId, token).ConfigureAwait(false);
                if (employee == null || employee.Status == EmployeeStatusEnum.Retired) continue;
                if (!auth.IsAdmin && !auth.IsTenantAdmin && !String.Equals(employee.UserId, auth.UserId, StringComparison.Ordinal)) continue;
                items.Add(new InboxItem
                {
                    Kind = InboxItemKinds.CardChanged,
                    Severity = InboxSeverityEnum.Warning,
                    EntityName = employee.Name,
                    EntityType = "employee",
                    EntityId = employee.Id,
                    Href = "/employees/" + employee.Id + "?tab=agent-card"
                }.Say(new ServerMessage(ServerMessages.InboxCardChanged, "employee", employee.Name), new ServerMessage(ServerMessages.InboxCardChangedDetail)));
            }

            return items;
        }

        private static InboxItem DeploymentApprovalItem(Deployment deployment)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.DeploymentApproval,
                Severity = InboxSeverityEnum.Warning,
                EntityName = String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? deployment.Id : deployment.EnvironmentName!,
                EnvironmentName = String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? null : deployment.EnvironmentName,
                DeploymentTitle = String.IsNullOrWhiteSpace(deployment.Title) ? null : deployment.Title,
                EntityType = "deployment",
                EntityId = deployment.Id,
                Href = "/deployments/" + deployment.Id
            }.Say(DeploymentApprovalTitle(deployment), new ServerMessage(ServerMessages.InboxDeploymentApprovalDetail));
        }

        private static InboxItem DeploymentFailedItem(Deployment deployment)
        {
            return new InboxItem
            {
                Kind = InboxItemKinds.DeploymentFailed,
                Severity = InboxSeverityEnum.Critical,
                EntityName = String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? deployment.Id : deployment.EnvironmentName!,
                EnvironmentName = String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? null : deployment.EnvironmentName,
                DeploymentTitle = String.IsNullOrWhiteSpace(deployment.Title) ? null : deployment.Title,
                EntityType = "deployment",
                EntityId = deployment.Id,
                Href = "/deployments/" + deployment.Id
            }.Say(new ServerMessage(ServerMessages.InboxDeploymentFailed, "environment", String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? deployment.Id : deployment.EnvironmentName),
                new ServerMessage(deployment.Status == DeploymentStatusEnum.VerificationFailed ? ServerMessages.InboxVerificationFailedDetail : ServerMessages.InboxDeploymentFailedDetail));
        }

        private static InboxItem AskProposalItem(Proposal proposal)
        {
            string summary = String.IsNullOrWhiteSpace(proposal.SummaryText) ? proposal.ToolName : proposal.SummaryText;
            return new InboxItem
            {
                Kind = InboxItemKinds.Proposal,
                Severity = InboxSeverityEnum.Warning,
                EntityName = summary,
                EntityType = "proposal",
                EntityId = proposal.Id,
                ExecutiveId = proposal.ExecutiveId ?? proposal.EmployeeId,
                Href = ProposalRules.HrefOf(proposal),
                MissingKind = proposal.MissingKind,
                Options = InboxKindCatalog.ForProposal(proposal.ToolName).Select(o => o.Name).ToList(),
                ExpiresUtc = proposal.ExpiresUtc
            }.Say(new ServerMessage(ServerMessages.InboxAskProposal, "summary", summary), new ServerMessage(ServerMessages.InboxAskProposalDetail));
        }

        private static InboxItem CliPermissionItem(AuthContext auth, CliPermissionRequest request)
        {
            bool ownThread = !String.IsNullOrEmpty(request.ConversationId) && String.Equals(request.UserId, auth.UserId, StringComparison.Ordinal);
            return new InboxItem
            {
                Kind = InboxItemKinds.CliPermission,
                Severity = InboxSeverityEnum.Warning,
                EntityName = request.ToolName,
                EntityType = "cli_permission_request",
                EntityId = request.Id,
                Href = ownThread ? "/ask/" + request.ConversationId : "/server?tab=cli-permissions&request=" + request.Id,
                CliPermission = request,
                ExecutiveId = request.ExecutiveId,
                ExpiresUtc = request.ExpiresUtc
            }.Say(new ServerMessage(ServerMessages.InboxPermission, "tool", request.ToolName, "summary", Clip(request.SummaryText, 120)), CliPermissionDetail(request));
        }

        // One item for each order a wake holds, for those who may answer it. Held orders are configuration a tenant has few of,
        // so they are read together.
        private async Task<List<InboxItem>> WakeAttentionItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            if (!auth.IsAdmin && String.IsNullOrEmpty(auth.TenantId)) return items;
            EnumerationQuery query = new EnumerationQuery { MaxResults = 1000 };
            EnumerationResult<StandingOrder> held = await _Database.StandingOrders.EnumeratePageAsync(query, ScopedEnumerationFilter.ForEmployees(auth), new StandingOrderCriteria { HeldOnly = true }, token).ConfigureAwait(false);
            foreach (StandingOrder order in held.Objects)
            {
                Employee? employee = await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(order.HeldItemId) || !StandingOrderService.MayAnswer(auth, order, employee)) continue;
                items.Add(new InboxItem
                {
                    Kind = InboxItemKinds.WakeAttention,
                    Severity = InboxSeverityEnum.Warning,
                    EntityName = order.Definition.Title,
                    EntityType = "wake",
                    EntityId = order.HeldItemId,
                    ExecutiveId = order.EmployeeId,
                    Href = WakeDesk.HrefOf(order)
                }.SayOrQuote(new ServerMessage(ServerMessages.InboxWakeAttention, "employee", employee?.Name ?? order.EmployeeId, "order", order.Definition.Title), order.HeldCondition,
                    new ServerMessage(ServerMessages.InboxWakeAttentionDetail)));
            }

            return items;
        }

        private async Task<List<Captain>> CaptainsByStateAsync(AuthContext auth, CaptainStateEnum state, CancellationToken token)
        {
            if (auth.IsAdmin) return await _Database.Captains.EnumerateByStateAsync(state, token).ConfigureAwait(false);
            List<Captain> list = await _Database.Captains.EnumerateByStateAsync(auth.TenantId!, state, token).ConfigureAwait(false);
            return auth.IsTenantAdmin ? list : list.Where(c => String.Equals(c.UserId, auth.UserId, StringComparison.Ordinal)).ToList();
        }

        // The proposals the caller may approve: those of its own conversations and requests, of the executives it owns or approves
        // for, and for an administrator every one in the tenant.
        private PagedSection<InboxItem> ProposalSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.Proposal, async (window, token) =>
            {
                ProposalQuery? query = ProposalRules.ForApprover(auth);
                if (query == null) return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                query.ExcludeIds = snoozed;
                query.CopyPagingFrom(window);
                EnumerationResult<Proposal> page = await _Database.Proposals.EnumerateAsync(query, token).ConfigureAwait(false);
                return EnumerationResult<InboxItem>.Create(window, page.Objects.Select(AskProposalItem).ToList(), page.TotalRecords);
            });
        }

        /// <summary>
        /// Pending CLI permission requests that run or are parked and that the caller may see (admins of the tenant, the owner and the approvers), with
        /// names and the caller's CanDecide flag.
        /// </summary>
        private async Task<List<CliPermissionRequest>> PendingCliPermissionsAsync(AuthContext auth, CancellationToken token)
        {
            if (CliPermissionAccess.IsCaptainSession(auth)) return new List<CliPermissionRequest>();
            CliPermissionRequestQuery query = new CliPermissionRequestQuery { Status = CliPermissionRequestStatusEnum.Pending, MaxResults = _MaxPendingCliPermissions };
            if (!auth.IsAdmin)
            {
                query.TenantId = auth.TenantId;
                if (!auth.IsTenantAdmin) query.UserId = auth.UserId;
            }

            DateTime now = DateTime.UtcNow;
            List<CliPermissionRequest> pending = await _Database.CliPermissionRequests.EnumerateAsync(query, token).ConfigureAwait(false);
            List<CliPermissionRequest> visible = pending.Where(r => (r.ParkedUtc.HasValue || r.ExpiresUtc > now) && CliPermissionAccess.CanView(auth, r)).OrderBy(r => r.CreatedUtc).ToList();
            CliPermissionSettings permissions = _Settings?.Permissions ?? new CliPermissionSettings();
            foreach (CliPermissionRequest request in visible)
            {
                if (!String.IsNullOrEmpty(request.CaptainId)) request.CaptainName = (await _Database.Captains.ReadAsync(request.CaptainId!, token).ConfigureAwait(false))?.Name;
                if (!String.IsNullOrEmpty(request.VesselId)) request.VesselName = (await _Database.Vessels.ReadAsync(request.VesselId!, token).ConfigureAwait(false))?.Name;
                if (!String.IsNullOrEmpty(request.MissionId)) request.MissionTitle = (await _Database.Missions.ReadAsync(request.MissionId!, token).ConfigureAwait(false))?.Title;
                request.CanDecide = CliPermissionAccess.CanDecide(auth, request, permissions);
                request.CanRemember = request.CanDecide && CliPermissionAccess.CanRemember(auth, request);
            }

            return visible;
        }

        private async Task<string?> MergeEntryMissionTitleAsync(MergeEntry entry, CancellationToken token)
        {
            if (String.IsNullOrEmpty(entry.MissionId)) return null;
            try
            {
                Mission? mission = !String.IsNullOrEmpty(entry.TenantId)
                    ? await _Database.Missions.ReadAsync(entry.TenantId, entry.MissionId, token).ConfigureAwait(false)
                    : await _Database.Missions.ReadAsync(entry.MissionId, token).ConfigureAwait(false);
                return mission == null || String.IsNullOrWhiteSpace(mission.Title) ? null : mission.Title;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not read mission " + entry.MissionId + " for merge entry " + entry.Id + ": " + ex.Message);
                return null;
            }
        }

        private static ServerMessage DeploymentApprovalTitle(Deployment deployment)
        {
            ServerMessage? title = null;
            DeploymentApprovalLabel.Format(deployment.EnvironmentName, deployment.Title, deployment.Id, (template, args) =>
            {
                title = new ServerMessage(template, args.SelectMany(a => new string?[] { a.Key, a.Value?.ToString() }).ToArray());
                return title.Text;
            });
            return title!;
        }

        private static ServerMessage CliPermissionDetail(CliPermissionRequest request)
        {
            string captain = !String.IsNullOrEmpty(request.CaptainName) ? request.CaptainName! : (request.CaptainId ?? request.Id);
            if (!String.IsNullOrEmpty(request.MissionTitle))
                return new ServerMessage(request.CanDecide ? ServerMessages.InboxPermissionMissionDetail : ServerMessages.InboxPermissionMissionAdminDetail,
                    "captain", captain, "tool", request.ToolName, "mission", request.MissionTitle);
            string key = !String.IsNullOrEmpty(request.ConversationId)
                ? (request.CanDecide ? ServerMessages.InboxPermissionAskDetail : ServerMessages.InboxPermissionAskAdminDetail)
                : (request.CanDecide ? ServerMessages.InboxPermissionDetail : ServerMessages.InboxPermissionAdminDetail);
            return new ServerMessage(key, "captain", captain, "tool", request.ToolName);
        }

        private static ServerMessage MergeFailedDetail(MergeEntry entry, string? missionTitle)
        {
            string? output = String.IsNullOrWhiteSpace(entry.TestOutput) ? null : Clip(entry.TestOutput!.Trim(), 500);
            if (missionTitle != null)
            {
                return output == null
                    ? new ServerMessage(ServerMessages.InboxMergeMissionDetail, "mission", missionTitle, "branch", entry.BranchName, "target", entry.TargetBranch)
                    : new ServerMessage(ServerMessages.InboxMergeMissionOutputDetail, "mission", missionTitle, "branch", entry.BranchName, "target", entry.TargetBranch, "output", output);
            }

            return output == null
                ? new ServerMessage(ServerMessages.InboxMergeBranchDetail, "branch", entry.BranchName, "target", entry.TargetBranch)
                : new ServerMessage(ServerMessages.InboxMergeBranchOutputDetail, "branch", entry.BranchName, "target", entry.TargetBranch, "output", output);
        }

        private static string Clip(string? text, int max)
        {
            if (String.IsNullOrEmpty(text)) return String.Empty;
            return text!.Length <= max ? text : text.Substring(0, max) + "...";
        }

        #endregion
    }
}
