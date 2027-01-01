namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Builds the operator's inbox: a single consolidated list of items across the fleet that require a
    /// human's attention or action, read one page at a time (see <see cref="EnumerateAsync(AuthContext, EnumerationQuery, CancellationToken)"/>). Two kinds of item qualify:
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
        /// Whether a merge entry stands for the merges of a repository whose remote cannot be reached.
        /// </summary>
        /// <param name="entryId">Merge entry id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        public async Task<bool> WaitsForRemoteAsync(string entryId, CancellationToken token = default)
        {
            return (await new RemoteOutages(_Database, _Logging).ReadLongAsync(1, DateTime.UtcNow, token).ConfigureAwait(false)).Any(w => w.Entry.Id == entryId);
        }

        /// <summary>
        /// Read one page of the inbox. Each kind is read from its own source one page at a time (missions, merge entries,
        /// and deployments are paged and counted in the database under the caller's scope), and the kinds follow
        /// <see cref="KindOrder"/>, newest first within a kind. TotalRecords is the exact count across kinds. With the Status
        /// <see cref="InboxStatusEnum.Snoozed"/> the page holds what the caller put aside instead.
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
            bool aside = String.Equals(query.Status, nameof(InboxStatusEnum.Snoozed), StringComparison.OrdinalIgnoreCase);
            return await SectionedPaging.PageAsync(query, await (aside ? BuildAsideAsync(auth, token) : BuildSectionsAsync(auth, null, token)).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one page of the items of the given kinds.
        /// </summary>
        /// <param name="auth">Caller authentication context.</param>
        /// <param name="query">Paging query.</param>
        /// <param name="kinds">Kinds to read (InboxItemKinds values).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of inbox items.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<InboxItem>> EnumerateAsync(AuthContext auth, EnumerationQuery query, IEnumerable<string> kinds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(auth);
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(kinds);
            return await SectionedPaging.PageAsync(query, await BuildSectionsAsync(auth, new HashSet<string>(kinds, StringComparer.Ordinal), token).ConfigureAwait(false), token).ConfigureAwait(false);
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

        /// <summary>
        /// How many items wait for a person, and since when the first of them does.
        /// </summary>
        /// <param name="auth">Caller authentication context.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The backlog. OldestUtc is null when nothing waits, or when more items wait than are read to find it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<InboxBacklog> ReadBacklogAsync(AuthContext auth, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(auth);
            InboxBacklog backlog = new InboxBacklog();
            List<PagedSection<InboxItem>> sections = await BuildSectionsAsync(auth, null, token).ConfigureAwait(false);
            EnumerationQuery query = new EnumerationQuery(500);
            for (int read = 1; read <= _BacklogPages; read++)
            {
                EnumerationResult<InboxItem> items = await SectionedPaging.PageAsync(query, sections, token).ConfigureAwait(false);
                backlog.Items = items.TotalRecords;
                foreach (InboxItem item in items.Objects.Where(i => i.WaitingSinceUtc.HasValue && (backlog.OldestUtc == null || i.WaitingSinceUtc < backlog.OldestUtc)))
                {
                    backlog.OldestUtc = item.WaitingSinceUtc;
                    backlog.OldestKind = item.Kind;
                }

                if (!query.MoveNext(items)) return backlog;
            }

            backlog.OldestUtc = null;
            backlog.OldestKind = null;
            return backlog;
        }

        #endregion

        #region Private-Methods

        private const int _BacklogPages = 4;

        // What a person put aside is a handful, so it is read from the same sources and picked out by its ids.
        private async Task<List<PagedSection<InboxItem>>> BuildAsideAsync(AuthContext auth, CancellationToken token)
        {
            List<PagedSection<InboxItem>> sections = new List<PagedSection<InboxItem>>();
            if (String.IsNullOrEmpty(auth.UserId)) return sections;
            HashSet<string> away = await _Database.InboxSnoozes.ReadActiveKindsAsync(auth.UserId, DateTime.UtcNow, token).ConfigureAwait(false);
            foreach (string kind in KindOrder.Where(away.Contains))
            {
                // What was dismissed for good is not put aside.
                HashSet<string> ids = await _Database.InboxSnoozes.ReadAsideIdsAsync(auth.UserId, kind, DateTime.UtcNow, token).ConfigureAwait(false);
                if (ids.Count == 0) continue;
                List<PagedSection<InboxItem>> sources = await BuildSectionsAsync(auth, new HashSet<string>(StringComparer.Ordinal) { kind }, token, true).ConfigureAwait(false);
                sections.Add(MemorySection(new HashSet<string>(), kind, async inner =>
                {
                    List<InboxItem> found = new List<InboxItem>();
                    EnumerationQuery query = new EnumerationQuery(500);
                    EnumerationResult<InboxItem> page;
                    do
                    {
                        page = await SectionedPaging.PageAsync(query, sources, inner).ConfigureAwait(false);
                        found.AddRange(page.Objects.Where(item => item.EntityId != null && ids.Contains(item.EntityId)));
                    }
                    while (found.Count < ids.Count && query.MoveNext(page));
                    return found;
                }));
            }

            return sections;
        }

        private async Task<List<PagedSection<InboxItem>>> BuildSectionsAsync(AuthContext auth, HashSet<string>? kinds, CancellationToken token, bool withSnoozed = false)
        {
            List<PagedSection<InboxItem>> sections = new List<PagedSection<InboxItem>>();
            HashSet<string> away = withSnoozed || String.IsNullOrEmpty(auth.UserId) ? new HashSet<string>() : await _Database.InboxSnoozes.ReadActiveKindsAsync(auth.UserId, DateTime.UtcNow, token).ConfigureAwait(false);
            foreach (string kind in KindOrder)
            {
                if (kinds != null && !kinds.Contains(kind)) continue;
                HashSet<string> snoozed = !away.Contains(kind) ? new HashSet<string>() : await _Database.InboxSnoozes.ReadActiveIdsAsync(auth.UserId!, kind, DateTime.UtcNow, token).ConfigureAwait(false);
                // A dismissed merge entry or deployment that failed again comes back.
                if (kind == InboxItemKinds.MergeFailed || kind == InboxItemKinds.DeploymentFailed)
                    snoozed = await new InboxDismissals(_Database).LeaveOutAsync(auth.UserId!, kind, snoozed, token).ConfigureAwait(false);
                switch (kind)
                {
                    case InboxItemKinds.Review:
                        sections.Add(MissionSection(auth, snoozed, kind, MissionStatusEnum.Review, ReviewItemAsync));
                        break;
                    case InboxItemKinds.LandingFailed:
                        sections.Add(MissionSection(auth, snoozed, kind, MissionStatusEnum.LandingFailed, LandingFailedItemAsync));
                        break;
                    case InboxItemKinds.Failed:
                        // An operator's own stop needs no attention (older stops were recorded as Failed); left out in
                        // the data source so the section's count stays exact.
                        // A review that stopped over an open dispute did not fail: its work goes on when the dispute is decided.
                        sections.Add(MissionSection(auth, snoozed.Concat((await StoppedReviewsAsync(auth, token).ConfigureAwait(false)).Values).ToHashSet(StringComparer.Ordinal), kind, MissionStatusEnum.Failed, (m, t) => Task.FromResult(FailedItem(m)), MissionFailureKindEnum.OperatorAction));
                        break;
                    case InboxItemKinds.MergeFailed:
                        sections.Add(MergeFailedSection(auth, snoozed));
                        sections.Add(MemorySection(snoozed, kind, t => RemoteOutageItemsAsync(auth, t)));
                        sections.Add(MemorySection(snoozed, kind, t => HeldTagItemsAsync(auth, t)));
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
                    case InboxItemKinds.Question:
                        sections.Add(MemorySection(snoozed, kind, t => QuestionItemsAsync(auth, t)));
                        break;
                    case InboxItemKinds.Escalation:
                        sections.Add(EscalationSection(auth, snoozed));
                        break;
                    case InboxItemKinds.Dispute:
                        sections.Add(DisputeSection(auth, snoozed));
                        sections.Add(MemorySection(snoozed, kind, t => HeldDisputeItemsAsync(auth, t)));
                        break;
                    case InboxItemKinds.GuardFreeze:
                    case InboxItemKinds.LineageRenewal:
                        // Few freezes hold at a time, so they are read together and paged here.
                        sections.Add(MemorySection(snoozed, kind, t => GuardFreezesAsync(auth, kind, t)));
                        break;
                    case InboxItemKinds.BackgroundJobFailed:
                        sections.Add(BackgroundJobSection(auth, snoozed));
                        break;
                    case InboxItemKinds.ModelAlert:
                        sections.Add(ModelAlertSection(auth, snoozed));
                        break;
                    case InboxItemKinds.BudgetWarning:
                        sections.Add(MemorySection(snoozed, kind, t => BudgetWarningsAsync(auth, t)));
                        break;
                    case InboxItemKinds.OrgAlert:
                        // One row for each condition that holds, so there are few.
                        sections.Add(MemorySection(snoozed, kind, t => OrgAlertItemsAsync(auth, t)));
                        break;
                    case InboxItemKinds.SelectionBlocked:
                        sections.Add(SelectionBlockedSection(auth, snoozed));
                        break;
                    case InboxItemKinds.TurnWaiting:
                        // Few messages wait at a time, and only an administrator sees them.
                        sections.Add(MemorySection(snoozed, kind, t => WaitingTurnInbox.ReadAsync(_Database, auth, _Settings, t)));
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
                foreach (Mission mission in page.Objects)
                {
                    InboxItem item = await map(mission, token).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(mission.VesselId)) item.VesselId = mission.VesselId;
                    items.Add(item);
                }

                // A card of a mission says whose work it is and in which repository, without opening it. The names of the
                // page are read in one query each, not one for each card.
                List<string> vesselIds = items.Where(i => i.VesselId != null).Select(i => i.VesselId!).ToList();
                List<string> employeeIds = items.Where(i => !String.IsNullOrEmpty(i.EmployeeId)).Select(i => i.EmployeeId!).ToList();
                Dictionary<string, string> vesselNames = vesselIds.Count == 0 ? new Dictionary<string, string>() : await _Database.Vessels.ReadNamesAsync(vesselIds, token).ConfigureAwait(false);
                Dictionary<string, string> employeeNames = employeeIds.Count == 0 ? new Dictionary<string, string>() : await _Database.Employees.ReadNamesAsync(employeeIds, token).ConfigureAwait(false);
                foreach (InboxItem item in items)
                {
                    if (item.VesselId != null) item.VesselName = vesselNames.GetValueOrDefault(item.VesselId);
                    if (!String.IsNullOrEmpty(item.EmployeeId)) item.EmployeeName = employeeNames.GetValueOrDefault(item.EmployeeId);
                }

                return EnumerationResult<InboxItem>.Create(query, items, page.TotalRecords);
            });
        }

        // One item for each repository, however many of its merges wait.
        private async Task<List<InboxItem>> RemoteOutageItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            int minutes = (_Settings?.Waiting ?? new WaitingSettings()).ManagerNoticeMinutes;
            foreach (RemoteOutageWait wait in await new RemoteOutages(_Database, _Logging).ReadLongAsync(minutes, DateTime.UtcNow, token).ConfigureAwait(false))
            {
                if (!auth.IsAdmin && (wait.Entry.TenantId != auth.TenantId || (!auth.IsTenantAdmin && wait.Entry.UserId != auth.UserId))) continue;
                Vessel? vessel = await _Database.Vessels.ReadAsync(wait.Entry.VesselId!, token).ConfigureAwait(false);
                string name = vessel?.Name ?? wait.Entry.VesselId!;
                items.Add(new InboxItem
                {
                    WaitingSinceUtc = wait.Outage.SinceUtc,
                    Kind = InboxItemKinds.MergeFailed,
                    Severity = InboxSeverityEnum.Warning,
                    EntityName = name,
                    EntityType = "merge_entry",
                    EntityId = wait.Entry.Id,
                    Href = "/merge-queue/" + wait.Entry.Id
                }.Say(new ServerMessage(ServerMessages.InboxRemoteUnreachable, "vessel", name),
                    new ServerMessage(ServerMessages.InboxRemoteUnreachableDetail, "target", wait.Entry.TargetBranch, "error", wait.Outage.Error)));
            }

            return items;
        }

        private async Task<CommitSecretHold?> EntryHoldAsync(MergeEntry entry, CancellationToken token)
        {
            if (String.IsNullOrEmpty(entry.TenantId)) return null;
            CommitSecretWork work = new CommitSecretWork { TenantId = entry.TenantId, VesselId = entry.VesselId, EntityType = "merge_entry", EntityId = entry.Id };
            return await CommitSecretCheck.FindHoldAsync(_Database, work, entry.TestOutput, token).ConfigureAwait(false);
        }

        // A release whose tag was not pushed, because a commit of it holds the value of a secret.
        private async Task<List<InboxItem>> HeldTagItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            foreach (ReleaseRun run in await _Database.ReleaseRuns.EnumerateWaitingAsync(auth.IsAdmin ? null : auth.TenantId ?? "", 500, token).ConfigureAwait(false))
            {
                if (!auth.IsAdmin && !auth.IsTenantAdmin && run.UserId != auth.UserId) continue;
                CommitSecretWork work = new CommitSecretWork { TenantId = run.TenantId, VesselId = run.VesselId, EntityType = "release", EntityId = run.ReleaseId };
                CommitSecretHold? hold = await CommitSecretCheck.FindHoldAsync(_Database, work, run.Message, token).ConfigureAwait(false);
                if (hold == null) continue;
                string name = (await _Database.Vessels.ReadAsync(run.VesselId, token).ConfigureAwait(false))?.Name ?? run.VesselId;
                items.Add(new InboxItem
                {
                    WaitingSinceUtc = run.LastUpdateUtc, Kind = InboxItemKinds.MergeFailed, Severity = InboxSeverityEnum.Critical, EntityName = name, EntityType = "release", EntityId = run.ReleaseId,
                    EmployeeId = run.EmployeeId, LineageId = run.LineageId, Href = "/releases/" + run.ReleaseId
                }.Say(new ServerMessage(ServerMessages.InboxReleaseHeld, "vessel", name, "version", run.ApprovedVersion ?? ""), hold.ToMessage()));
            }

            return items;
        }

        private PagedSection<InboxItem> MergeFailedSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.MergeFailed, async (window, token) =>
            {
                // A failed entry whose mission is Complete asks nothing of anybody; it stays in the merge queue history. Left out
                // in the data source, so that the count stays exact.
                EnumerationQuery query = new EnumerationQuery { Status = MergeStatusEnum.Failed.ToString(), ExcludeIds = snoozed, ExcludeCompleteMissions = true };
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
                        WaitingSinceUtc = entry.LastUpdateUtc,
                        Kind = InboxItemKinds.MergeFailed,
                        Severity = InboxSeverityEnum.Critical,
                        EntityName = entry.TargetBranch,
                        EntityType = "merge_entry",
                        EntityId = entry.Id,
                        Href = "/merge-queue/" + entry.Id
                    }.Say(new ServerMessage(ServerMessages.InboxMergeFailed, "subject", missionTitle ?? entry.BranchName, "target", entry.TargetBranch),
                        (await EntryHoldAsync(entry, token).ConfigureAwait(false))?.ToMessage() ?? MergeFailedDetail(entry, missionTitle)));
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
            List<string>? settled = null;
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
                if (settled?.Count > 0) query.ExcludeIds = snoozed.Concat(settled).ToList();
                EnumerationResult<Job> page = await _Database.Jobs.EnumeratePageAsync(query, token).ConfigureAwait(false);
                if (settled == null && page.TotalRecords > 0)
                {
                    // Left out in the data source, so that the count stays exact. An inbox without failures pays nothing for it.
                    settled = await new SettledUsageFailures(_Database).ReadIdsAsync(query, token).ConfigureAwait(false);
                    if (settled.Count > 0)
                    {
                        query.ExcludeIds = snoozed.Concat(settled).ToList();
                        page = await _Database.Jobs.EnumeratePageAsync(query, token).ConfigureAwait(false);
                    }
                }

                List<InboxItem> items = page.Objects.Select(job => new InboxItem
                {
                    WaitingSinceUtc = job.LastUpdateUtc,
                    Kind = InboxItemKinds.BackgroundJobFailed, Severity = InboxSeverityEnum.Warning,
                    EntityName = job.Name, EntityType = "job", EntityId = job.Id,
                    Href = JobActivity.Href(job)
                }.Say(JobActivity.FailedTitle(job), String.IsNullOrWhiteSpace(job.ErrorReason)
                    ? new ServerMessage(ServerMessages.InboxJobFailedDetail)
                    : new ServerMessage(ServerMessages.InboxJobFailedReasonDetail, "reason", job.ErrorReason))).ToList();
                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        // A budget gives one notice in its period. It goes when the period ends, when the budget is changed or cleared, or when it
        // is snoozed. A window of a login starts again when the vendor says so, so its notice stays for the window's length.
        private async Task<List<InboxItem>> BudgetWarningsAsync(AuthContext auth, CancellationToken token)
        {
            DateTime now = DateTime.UtcNow;
            List<Budget> warned = (await _Database.Budgets.EnumerateAsync(auth.IsAdmin ? null : auth.TenantId ?? Constants.DefaultTenantId, token).ConfigureAwait(false)).Where(b => b.Action == BudgetActionEnum.Warn && b.WarnedUtc != null
                && b.WarnedUtc >= (b.Measure == BudgetMeasureEnum.Allowance ? now - (b.Period == BudgetPeriodEnum.FiveHours ? TimeSpan.FromHours(5) : TimeSpan.FromDays(7)) : BudgetMeter.CalendarStart(b.Period, now) ?? DateTime.MinValue)).ToList();
            List<InboxItem> items = new List<InboxItem>();
            if (warned.Count == 0) return items;
            LineageContext lineages = new LineageContext(_Database, _Settings ?? new ArmadaSettings(), _Logging);
            BudgetService budgets = new BudgetService(_Database, _Logging, lineages.Guard.Meter, new FreezeService(_Database, _Logging, lineages));
            foreach (Budget budget in warned.OrderByDescending(b => b.WarnedUtc).ThenBy(b => b.Id, StringComparer.Ordinal))
            {
                if (!await budgets.IsVisibleAsync(auth, budget, token).ConfigureAwait(false)) continue;
                bool employee = budget.Scope == BudgetScopeEnum.Employee || budget.Scope == BudgetScopeEnum.Subtree;
                string name = employee ? (await _Database.Employees.ReadAsync(budget.ScopeId!, token).ConfigureAwait(false))?.Name ?? budget.ScopeId!
                    : budget.ScopeId ?? (await _Database.Tenants.ReadAsync(budget.TenantId, token).ConfigureAwait(false))?.Name ?? budget.TenantId;
                string detail = budget.Measure == BudgetMeasureEnum.Tokens ? ServerMessages.InboxBudgetTokensDetail : budget.Measure == BudgetMeasureEnum.Cost ? ServerMessages.InboxBudgetCostDetail : ServerMessages.InboxBudgetAllowanceDetail;
                items.Add(new InboxItem
                {
                    WaitingSinceUtc = budget.WarnedUtc,
                    Kind = InboxItemKinds.BudgetWarning, Severity = InboxSeverityEnum.Info, EntityName = name, EntityType = "budget", EntityId = budget.Id,
                    Href = employee ? "/employees/" + Uri.EscapeDataString(budget.ScopeId!) : budget.Scope == BudgetScopeEnum.Lineage ? "/lineages/" + Uri.EscapeDataString(budget.ScopeId!) : "/server?tab=guards&view=budgets"
                }.Say(new ServerMessage(ServerMessages.InboxBudgetWarning, "scope", name), new ServerMessage(detail, "limit", budget.Limit.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))));
            }

            return items;
        }

        // For the people of the organization: its owner, the members of its office and the administrators.
        private async Task<List<InboxItem>> OrgAlertItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            if (CallerKinds.IsRun(auth)) return items;
            List<OrgAlert> open = await _Database.OrgAlerts.EnumerateOpenAsync(auth.IsAdmin ? null : auth.TenantId ?? Constants.DefaultTenantId, token).ConfigureAwait(false);
            if (open.Count == 0) return items;
            ManagerLine line = new ManagerLine(_Database);
            foreach (OrgAlert alert in open)
            {
                if (!await line.CoversAsync(auth, alert.TenantId, null, null, alert.ExecutiveId, false, token).ConfigureAwait(false)) continue;
                string name = (alert.EmployeeId == null ? null : await _Database.Employees.ReadAsync(alert.EmployeeId, token).ConfigureAwait(false))?.Name ?? alert.EmployeeId ?? "";
                items.Add(new InboxItem
                {
                    Kind = InboxItemKinds.OrgAlert, Severity = InboxSeverityEnum.Info, EntityName = name, EntityType = "org_alert", EntityId = alert.Id, ExecutiveId = alert.ExecutiveId,
                    Href = alert.EscalationId != null ? "/inbox?item=" + Uri.EscapeDataString(alert.EscalationId) : "/employees/" + Uri.EscapeDataString(alert.EmployeeId ?? "")
                }.Say(OrgAlertMessages.Title(alert, name), OrgAlertMessages.Detail(alert)));
            }

            return items;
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
                WaitingSinceUtc = wait.WaitingSinceUtc,
                Kind = InboxItemKinds.SelectionBlocked,
                Severity = InboxSeverityEnum.Warning,
                EntityName = wait.MissionTitle,
                EntityType = "mission",
                EntityId = wait.MissionId,
                WaitsKey = ServerMessages.InboxWaitsMission,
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
                    bool asksVersion = approval.Kind == ReleaseApprovalKindEnum.Version;
                    string version = (asksVersion ? approval.ProposedVersion : approval.CurrentVersion) ?? "";
                    items.Add(new InboxItem
                    {
                        WaitingSinceUtc = approval.CreatedUtc,
                        Kind = InboxItemKinds.ReleaseApproval, Severity = InboxSeverityEnum.Warning, EntityName = name, EntityType = "release_approval", EntityId = approval.Id,
                        ExecutiveId = approval.RequestedByEmployeeId, Href = "/releases/" + approval.ReleaseId + "?approval=" + approval.Id
                    }.Say(new ServerMessage(asksVersion ? ServerMessages.InboxReleaseApproval : approval.Kind == ReleaseApprovalKindEnum.LostPush ? ServerMessages.InboxReleaseLostPush : ServerMessages.InboxReleaseWithdrawal, "vessel", name, "version", version),
                        new ServerMessage(asksVersion ? ServerMessages.InboxReleaseApprovalDetail : approval.Kind == ReleaseApprovalKindEnum.LostPush ? ServerMessages.InboxReleaseLostPushDetail : ServerMessages.InboxReleaseWithdrawalDetail)));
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
                    WaitingSinceUtc = p.LastUpdateUtc,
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
                EntityId = key.SecretId, Href = key.ChatConnectionId != null ? "/chat/connections/" + key.ChatConnectionId : "/server?tab=vault&secret=" + key.SecretId, RegistryKey = key, ExpiresUtc = key.ExpiresUtc
            }.Say(RegistryKeyMessages.Title(key), RegistryKeyMessages.Detail(key))).ToList();
        }

        private static InboxItem ModelAlertItem(ModelAlert alert)
        {
            return new InboxItem
            {
                WaitingSinceUtc = alert.CreatedUtc,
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
                    await NameAskersAsync(page.Objects, token).ConfigureAwait(false);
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
            item.GroupKey = item.LineageId == null ? null : item.Kind + ":" + item.LineageId;
            item.GroupAnswer = kind?.GroupAnswer ?? false;
            if (item.WaitsKey.Length == 0) item.WaitsKey = ServerMessages.InboxWaitsNothing;
            item.Waits = item.WaitsKey;
            if (item.Options.Count == 0) item.Options = kind?.Options.Select(o => o.Name).ToList() ?? new List<string>();
        }

        // Reads the names of the page in one query.
        private async Task NameAskersAsync(List<InboxItem> items, CancellationToken token)
        {
            List<InboxItem> unnamed = items.Where(i => i.AskedBy == null && i.EmployeeId != null).ToList();
            if (unnamed.Count == 0) return;
            Dictionary<string, string> names = await _Database.Employees.ReadNamesAsync(unnamed.Select(i => i.EmployeeId!).ToList(), token).ConfigureAwait(false);
            foreach (InboxItem item in unnamed) item.AskedBy = names.GetValueOrDefault(item.EmployeeId!);
        }

        private async Task<string> EmployeeNameAsync(string? employeeId, CancellationToken token)
        {
            return (String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false))?.Name ?? employeeId ?? "?";
        }

        private PagedSection<InboxItem> EscalationSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.Escalation, async (window, token) =>
            {
                if (CallerKinds.IsRun(auth)) return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                EnumerationQuery query = new EnumerationQuery();
                query.CopyPagingFrom(window);
                EscalationCriteria criteria = new EscalationCriteria { State = EscalationStateEnum.Open, Level = EscalationLevelEnum.Person, AnswerableOnly = true, ExcludeIds = snoozed };
                EnumerationResult<Escalation> page = await _Database.Escalations.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(auth), criteria, token).ConfigureAwait(false);
                List<InboxItem> items = new List<InboxItem>();
                foreach (Escalation escalation in page.Objects)
                {
                    string employee = await EmployeeNameAsync(escalation.EmployeeId, token).ConfigureAwait(false);
                    items.Add(new InboxItem
                    {
                        WaitingSinceUtc = escalation.HeldSinceUtc,
                        Kind = InboxItemKinds.Escalation,
                        Severity = escalation.Severity == EscalationSeverityEnum.Critical ? InboxSeverityEnum.Critical : escalation.Blocking || escalation.Severity == EscalationSeverityEnum.High ? InboxSeverityEnum.Warning : InboxSeverityEnum.Info,
                        EntityName = escalation.Question,
                        EntityType = "escalation",
                        EntityId = escalation.Id,
                        EmployeeId = escalation.EmployeeId,
                        AskedBy = employee,
                        ExecutiveId = escalation.ExecutiveId,
                        LineageId = escalation.LineageId,
                        Recommendation = escalation.Recommendation is int number && number >= 1 && number <= escalation.Options.Count ? escalation.Options[number - 1].Label : null,
                        Options = InboxKindCatalog.ForEscalation(escalation.Options.Count).Select(o => o.Name).ToList(),
                        WaitsKey = escalation.Blocking && escalation.MissionId != null ? ServerMessages.InboxWaitsMission : ServerMessages.InboxWaitsNothing,
                        Escalation = escalation,
                        Href = "/inbox?item=" + escalation.Id
                    }.Say(new ServerMessage(ServerMessages.InboxEscalation, "employee", employee, "question", Clip(escalation.Question, 200)), new ServerMessage(ServerMessages.InboxEscalationDetail, "employee", employee)));
                }

                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        private PagedSection<InboxItem> DisputeSection(AuthContext auth, HashSet<string> snoozed)
        {
            return Guarded(InboxItemKinds.Dispute, async (window, token) =>
            {
                if (CallerKinds.IsRun(auth)) return EnumerationResult<InboxItem>.Create(window, new List<InboxItem>(), 0);
                EnumerationQuery query = new EnumerationQuery();
                query.CopyPagingFrom(window);
                DisputeCriteria criteria = new DisputeCriteria { State = DisputeStateEnum.Open, Level = EscalationLevelEnum.Person, AnswerableOnly = true, ExcludeIds = snoozed };
                EnumerationResult<Dispute> page = await _Database.Disputes.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(auth), criteria, token).ConfigureAwait(false);
                List<InboxItem> items = new List<InboxItem>();
                foreach (Dispute dispute in page.Objects)
                {
                    items.Add(await DisputeItemAsync(dispute, token).ConfigureAwait(false));
                }

                return EnumerationResult<InboxItem>.Create(window, items, page.TotalRecords);
            });
        }

        private async Task<InboxItem> DisputeItemAsync(Dispute dispute, CancellationToken token)
        {
            string author = await EmployeeNameAsync(dispute.Author.EmployeeId, token).ConfigureAwait(false);
            string addressee = await EmployeeNameAsync(dispute.Addressee.EmployeeId, token).ConfigureAwait(false);
            return new InboxItem
            {
                WaitingSinceUtc = dispute.HeldSinceUtc,
                Kind = InboxItemKinds.Dispute,
                Severity = InboxSeverityEnum.Warning,
                EntityName = dispute.Subject,
                EntityType = "dispute",
                EntityId = dispute.Id,
                EmployeeId = dispute.Author.EmployeeId,
                AskedBy = author,
                ExecutiveId = dispute.ExecutiveId,
                LineageId = dispute.LineageId,
                WaitsKey = dispute.Blocking && dispute.MissionId != null ? ServerMessages.InboxWaitsMission : ServerMessages.InboxWaitsNothing,
                Dispute = dispute,
                Href = "/inbox?item=" + dispute.Id
            }.Say(new ServerMessage(ServerMessages.InboxDispute, "author", author, "addressee", addressee, "subject", Clip(dispute.Subject, 200)), new ServerMessage(ServerMessages.InboxDisputeDetail));
        }

        // Open disputes that stopped a review, with the review each stopped, by dispute id.
        private async Task<Dictionary<string, string>> StoppedReviewsAsync(AuthContext auth, CancellationToken token)
        {
            return CallerKinds.IsRun(auth) ? new Dictionary<string, string>() : await new StoppedReviewReader(_Database).ReadAsync(ScopedEnumerationFilter.ForScopedEntity(auth), null, token).ConfigureAwait(false);
        }

        // A dispute that a manager holds is its work, so it is listed only where a person would otherwise see a failure.
        private async Task<List<InboxItem>> HeldDisputeItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            foreach (string id in (await StoppedReviewsAsync(auth, token).ConfigureAwait(false)).Keys.Order(StringComparer.Ordinal))
            {
                Dispute? dispute = await _Database.Disputes.ReadAsync(id, token).ConfigureAwait(false);
                if (dispute == null || dispute.State != DisputeStateEnum.Open || dispute.Level == EscalationLevelEnum.Person) continue;
                string holder = await EmployeeNameAsync(dispute.HolderEmployeeId, token).ConfigureAwait(false);
                InboxItem item = await DisputeItemAsync(dispute, token).ConfigureAwait(false);
                item.Severity = InboxSeverityEnum.Info;
                items.Add(item.Say(new ServerMessage(ServerMessages.InboxDisputeHeld, "holder", holder, "subject", Clip(dispute.Subject, 200)),
                    new ServerMessage(ServerMessages.InboxDisputeHeldDetail, "author", item.AskedBy ?? "", "addressee", await EmployeeNameAsync(dispute.Addressee.EmployeeId, token).ConfigureAwait(false), "holder", holder)));
            }

            return items;
        }

        // The freezes of guards that the caller may settle: FreezeService decides it again when they do.
        private async Task<List<InboxItem>> GuardFreezesAsync(AuthContext auth, string kind, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            if (CallerKinds.IsRun(auth)) return items;
            FreezeApprovers approvers = new FreezeApprovers(_Database);
            List<Freeze> active = await _Database.Freezes.EnumerateActiveAsync(auth.IsAdmin ? null : auth.TenantId, token).ConfigureAwait(false);
            foreach (Freeze freeze in active.Where(f => f.PlacedBy == FreezePlacerEnum.Guard && InboxKindCatalog.ForGuard(f.Guard) == kind).OrderByDescending(f => f.CreatedUtc).ThenBy(f => f.Id, StringComparer.Ordinal))
            {
                if (await approvers.WhyNotAsync(auth, freeze, token).ConfigureAwait(false) != null) continue;
                items.Add(await GuardFreezeItemAsync(freeze, kind, token).ConfigureAwait(false));
            }

            return items;
        }

        private async Task<InboxItem> GuardFreezeItemAsync(Freeze freeze, string kind, CancellationToken token)
        {
            string? lineageId = freeze.Scope == FreezeScopeEnum.Lineage ? freeze.ScopeId : null;
            string? employeeId = freeze.Scope == FreezeScopeEnum.Employee || freeze.Scope == FreezeScopeEnum.Subtree ? freeze.ScopeId : null;
            if (lineageId != null) employeeId = (await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false))?.RootEmployeeId;
            Employee? employee = String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            string subject = employee?.Name ?? freeze.ScopeId ?? "";
            InboxItem item = new InboxItem
            {
                WaitingSinceUtc = freeze.CreatedUtc,
                Kind = kind,
                Severity = InboxSeverityEnum.Critical,
                EntityName = subject,
                EntityType = "freeze",
                EntityId = freeze.Id,
                EmployeeId = employeeId,
                ExecutiveId = await new ManagerLine(_Database).ExecutiveAsync(freeze.TenantId, employeeId, null, token).ConfigureAwait(false),
                LineageId = lineageId,
                WaitsKey = ServerMessages.InboxWaitsFreeze,
                Href = lineageId == null ? "/inbox?item=" + freeze.Id : "/lineages/" + Uri.EscapeDataString(lineageId),
                Options = InboxKindCatalog.ForGuardFreeze(freeze).Select(o => o.Name).ToList()
            };
            ServerMessage title = kind == InboxItemKinds.LineageRenewal ? new ServerMessage(ServerMessages.InboxLineageRenewal)
                : new ServerMessage(lineageId != null ? ServerMessages.InboxGuardFroze : ServerMessages.InboxGuardFrozeOrganization, "subject", subject);
            EnumerationResult<GuardEvent> trips = await _Database.GuardEvents.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1 }, ScopedEnumerationFilter.ForTenant(freeze.TenantId), new GuardEventCriteria { FreezeId = freeze.Id }, token).ConfigureAwait(false);
            GuardEvent? trip = trips.Objects.FirstOrDefault();
            if (trip == null) return item.SayOrQuote(title, freeze.Reason, new ServerMessage(ServerMessages.InboxFreezeDetail));
            return item.Say(title, new ServerMessage(lineageId != null ? ServerMessages.InboxGuardFrozeDetail : ServerMessages.InboxGuardFrozeOrganizationDetail,
                "guard", trip.Guard.ToString(), "used", trip.Used.ToString(CultureInfo.InvariantCulture), "limit", trip.Limit.ToString(CultureInfo.InvariantCulture)));
        }

        private async Task<InboxItem> ReviewItemAsync(Mission mission, CancellationToken token)
        {
            Voyage? approvalVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            RunApprovalOptions? approvalOptions = approvalVoyage?.ApprovalOptions;
            bool overdue = mission.ReviewDeadlineUtc.HasValue && mission.ReviewDeadlineUtc.Value < DateTime.UtcNow;
            return new InboxItem
            {
                WaitingSinceUtc = mission.ReviewRequestedUtc ?? mission.LastUpdateUtc,
                Kind = InboxItemKinds.Review,
                ExpiresUtc = approvalOptions == null ? null : mission.ReviewDeadlineUtc,
                TimeoutDecision = approvalOptions?.TimeoutDecision,
                Severity = overdue ? InboxSeverityEnum.Critical : InboxSeverityEnum.Warning,
                EntityName = mission.Title,
                EntityType = "mission",
                EntityId = mission.Id,
                EmployeeId = mission.EmployeeId,
                LineageId = mission.LineageId,
                WaitsKey = mission.Status == MissionStatusEnum.Review ? ServerMessages.InboxWaitsMission : mission.VoyageId == null ? ServerMessages.InboxWaitsNothing : ServerMessages.InboxWaitsVoyage,
                Href = "/missions/" + mission.Id
            }.Say(new ServerMessage(ServerMessages.InboxReview, "mission", mission.Title),
                new ServerMessage(overdue ? ServerMessages.InboxReviewOverdueDetail : ServerMessages.InboxReviewDetail));
        }

        private async Task<InboxItem> LandingFailedItemAsync(Mission mission, CancellationToken token)
        {
            InboxItem item = new InboxItem
            {
                WaitingSinceUtc = mission.CompletedUtc ?? mission.LastUpdateUtc,
                Kind = InboxItemKinds.LandingFailed,
                Severity = InboxSeverityEnum.Critical,
                EntityName = mission.Title,
                EntityType = "mission",
                EntityId = mission.Id,
                EmployeeId = mission.EmployeeId,
                LineageId = mission.LineageId,
                WaitsKey = mission.Status == MissionStatusEnum.Review ? ServerMessages.InboxWaitsMission : mission.VoyageId == null ? ServerMessages.InboxWaitsNothing : ServerMessages.InboxWaitsVoyage,
                Href = "/missions/" + mission.Id
            };
            ServerMessage title = new ServerMessage(ServerMessages.InboxLandingFailed, "mission", mission.Title);
            // Only UnlandedWorkHold records a person's own stop here.
            if (mission.FailureKind == MissionFailureKindEnum.OperatorAction)
                return item.Say(title, !String.IsNullOrEmpty(mission.PrUrl)
                    ? new ServerMessage(ServerMessages.InboxPullRequestClosedDetail, "url", mission.PrUrl)
                    : new ServerMessage(ServerMessages.InboxMergeCancelledDetail, "branch", mission.BranchName ?? ""));
            if (mission.FailureKind == MissionFailureKindEnum.Boundary && await CommitSecretCheck.FindHoldAsync(_Database, CommitSecretWork.Of(mission), mission.FailureReason, token).ConfigureAwait(false) is CommitSecretHold hold)
                return item.Say(title, hold.ToMessage());
            return item.SayOrQuote(title, mission.FailureReason, new ServerMessage(ServerMessages.InboxLandingFailedDetail));
        }

        private static InboxItem FailedItem(Mission mission)
        {
            return new InboxItem
            {
                WaitingSinceUtc = mission.CompletedUtc ?? mission.LastUpdateUtc,
                Kind = InboxItemKinds.Failed,
                Severity = InboxSeverityEnum.Warning,
                EntityName = mission.Title,
                EntityType = "mission",
                EntityId = mission.Id,
                EmployeeId = mission.EmployeeId,
                LineageId = mission.LineageId,
                WaitsKey = mission.Status == MissionStatusEnum.Review ? ServerMessages.InboxWaitsMission : mission.VoyageId == null ? ServerMessages.InboxWaitsNothing : ServerMessages.InboxWaitsVoyage,
                Href = "/missions/" + mission.Id
            }.SayOrQuote(new ServerMessage(ServerMessages.InboxFailed, "mission", mission.Title), mission.FailureReason, new ServerMessage(ServerMessages.InboxFailedDetail));
        }

        private static InboxItem StalledCaptainItem(Captain captain)
        {
            return new InboxItem
            {
                WaitingSinceUtc = captain.LastUpdateUtc,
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
                WaitingSinceUtc = deployment.CreatedUtc,
                Kind = InboxItemKinds.DeploymentApproval,
                Severity = InboxSeverityEnum.Warning,
                EntityName = String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? deployment.Id : deployment.EnvironmentName!,
                EnvironmentName = String.IsNullOrWhiteSpace(deployment.EnvironmentName) ? null : deployment.EnvironmentName,
                DeploymentTitle = String.IsNullOrWhiteSpace(deployment.Title) ? null : deployment.Title,
                EntityType = "deployment",
                EntityId = deployment.Id,
                WaitsKey = ServerMessages.InboxWaitsDeployment,
                Href = "/deployments/" + deployment.Id
            }.Say(DeploymentApprovalTitle(deployment), new ServerMessage(ServerMessages.InboxDeploymentApprovalDetail));
        }

        private static InboxItem DeploymentFailedItem(Deployment deployment)
        {
            return new InboxItem
            {
                WaitingSinceUtc = deployment.LastUpdateUtc,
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

        private static string WaitsOn(string? missionId, string? conversationId)
        {
            if (!String.IsNullOrEmpty(missionId)) return ServerMessages.InboxWaitsMission;
            return String.IsNullOrEmpty(conversationId) ? ServerMessages.InboxWaitsNothing : ServerMessages.InboxWaitsConversation;
        }

        private static InboxItem AskProposalItem(Proposal proposal)
        {
            string summary = String.IsNullOrWhiteSpace(proposal.SummaryText) ? proposal.ToolName : proposal.SummaryText;
            return new InboxItem
            {
                WaitingSinceUtc = proposal.CreatedUtc,
                Kind = InboxItemKinds.Proposal,
                Severity = InboxSeverityEnum.Warning,
                EntityName = summary,
                EntityType = "proposal",
                EntityId = proposal.Id,
                EmployeeId = proposal.EmployeeId,
                LineageId = proposal.LineageId,
                Recommendation = String.IsNullOrWhiteSpace(proposal.ReasonText) ? null : proposal.ReasonText,
                WaitsKey = WaitsOn(proposal.MissionId, proposal.ConversationId),
                ExecutiveId = proposal.ExecutiveId ?? proposal.EmployeeId,
                Href = ProposalRules.HrefOf(proposal),
                MissingKind = proposal.MissingKind,
                Options = InboxKindCatalog.ForProposal(proposal.ToolName, proposal.EmployeeId != null).Select(o => o.Name).ToList(),
                ExpiresUtc = proposal.ExpiresUtc,
                ArgumentsBasis = proposal.ArgumentsBasis
            }.Say(new ServerMessage(ServerMessages.InboxAskProposal, "summary", summary), new ServerMessage(ServerMessages.InboxAskProposalDetail));
        }

        private static InboxItem CliPermissionItem(AuthContext auth, CliPermissionRequest request)
        {
            bool ownThread = !String.IsNullOrEmpty(request.ConversationId) && String.Equals(request.UserId, auth.UserId, StringComparison.Ordinal);
            return new InboxItem
            {
                WaitingSinceUtc = request.ParkedUtc ?? request.CreatedUtc,
                Kind = InboxItemKinds.CliPermission,
                Severity = InboxSeverityEnum.Warning,
                EntityName = request.ToolName,
                EntityType = "cli_permission_request",
                EntityId = request.Id,
                EmployeeId = request.EmployeeId,
                WaitsKey = WaitsOn(request.MissionId, request.ConversationId),
                Href = ownThread ? "/conversations/" + request.ConversationId : "/server?tab=cli-permissions&request=" + request.Id,
                CliPermission = request,
                ExecutiveId = request.ExecutiveId,
                ExpiresUtc = request.ExpiresUtc
            }.Say(new ServerMessage(ServerMessages.InboxPermission, "tool", request.ToolName, "summary", Clip(request.SummaryText, 120)), CliPermissionDetail(request));
        }

        // A conversation has one open set at most, so there are few.
        private async Task<List<InboxItem>> QuestionItemsAsync(AuthContext auth, CancellationToken token)
        {
            List<InboxItem> items = new List<InboxItem>();
            if (CallerKinds.IsRun(auth)) return items;
            foreach (ConversationQuestions asked in await ConversationQuestionService.WaitingForAsync(_Database, auth, 1000, token).ConfigureAwait(false))
            {
                ConversationQuestionSet set = asked.Set;
                string employee = await EmployeeNameAsync(set.EmployeeId, token).ConfigureAwait(false);
                items.Add(new InboxItem
                {
                    WaitingSinceUtc = set.CreatedUtc,
                    Kind = InboxItemKinds.Question,
                    Severity = InboxSeverityEnum.Warning,
                    EntityName = asked.Conversation.Title,
                    EntityType = "conversation_question_set",
                    EntityId = set.Id,
                    EmployeeId = set.EmployeeId,
                    AskedBy = employee,
                    ExecutiveId = set.EmployeeId,
                    WaitsKey = ServerMessages.InboxWaitsConversation,
                    QuestionSet = set,
                    Href = "/conversations/" + set.ConversationId
                }.Say(new ServerMessage(ServerMessages.InboxEscalation, "employee", employee, "question", Clip(set.Questions[0].Question, 200)), new ServerMessage(ServerMessages.InboxQuestionDetail, "employee", employee)));
            }

            return items;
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
                    WaitingSinceUtc = order.LastWakeUtc ?? order.LastUpdateUtc,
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
