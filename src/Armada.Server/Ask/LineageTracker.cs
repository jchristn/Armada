namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Follows everything an employee started (a voyage, a mission, a fleet action run, a job, an import batch, a black box
    /// capture), in a conversation or outside one. Reacts to the hub's entity change notifications
    /// (mission, voyage, captain, check run, merge entry) and sweeps every Ask.TrackerIntervalSeconds so nothing is
    /// missed. For each item it builds the work snapshot, compares its hash with the stored one, and on change pushes
    /// conversation.work to the owner, updates the row, and posts a WorkUpdate message per milestone (worded by the conversation's
    /// captain when idle, otherwise a deterministic sentence). What was last seen and the milestones still to be posted are
    /// stored with the item, so a restart resumes every one of them. The final milestone of a voyage, mission, or fleet action
    /// run that succeeded or failed is never narrated: it carries the deterministic outcome block (see
    /// <see cref="AskWorkOutcomeFormatter"/>) and leaves a completion notice in the employee's inbox, which the conversation's next turn reports.
    /// The sweep also expires pending proposals.
    /// </summary>
    /// <remarks>Thread safety: refreshes of one tracked item are serialized by a per-item lock; milestone messages of one
    /// conversation are posted in order on a per-thread chain.</remarks>
    public class LineageTracker
    {
        #region Public-Members

        /// <summary>
        /// Called after each sweep to expire due proposals, or null.
        /// </summary>
        public Func<CancellationToken, Task<int>>? ExpireProposals { get; set; } = null;

        /// <summary>
        /// Narrates a milestone through the conversation's captain: (conversation, deterministic text, snapshot, token) returning the
        /// captain's wording or null. Null disables narration.
        /// </summary>
        public Func<Conversation, string, TrackedWorkSnapshot, CancellationToken, Task<string?>>? Narrate { get; set; } = null;

        /// <summary>
        /// Called with the conversation in which a completion notice was filed, to start the turn that reports it, or null.
        /// </summary>
        public Func<string, Task>? NoticeFiled { get; set; } = null;

        /// <summary>
        /// Builds the results of finished work.
        /// </summary>
        public AskWorkResultBuilder Results => _Results;

        #endregion

        #region Private-Members

        private readonly string _Header = "[LineageTracker] ";
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly AskWorkResultBuilder _Results;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _ItemLocks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, byte> _Posting = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, Task> _ThreadChains = new ConcurrentDictionary<string, Task>(StringComparer.Ordinal);
        private readonly object _ChainLock = new object();
        private CancellationTokenSource? _Cts;
        private Task? _Loop;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public LineageTracker(DatabaseDriver database, ConversationService conversations, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Results = new AskWorkResultBuilder(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the sweep loop.
        /// </summary>
        /// <param name="token">Server cancellation token.</param>
        public void Start(CancellationToken token)
        {
            if (_Loop != null) return;
            _Cts = CancellationTokenSource.CreateLinkedTokenSource(token);
            _Loop = Task.Run(() => LoopAsync(_Cts.Token));
        }

        /// <summary>
        /// Stop the sweep loop.
        /// </summary>
        public void Stop()
        {
            try { _Cts?.Cancel(); }
            catch { }
        }

        /// <summary>
        /// Refresh every Active tracked item once, then expire due proposals.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of items whose snapshot changed.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int changed = 0;
            List<TrackedWork> active = await _Database.TrackedWork.EnumerateActiveAsync(token).ConfigureAwait(false);
            foreach (TrackedWork work in active)
            {
                token.ThrowIfCancellationRequested();
                if (work.State == TrackedWorkStateEnum.Active && await RefreshAsync(work, token).ConfigureAwait(false)) changed++;
                else if (!String.IsNullOrEmpty(work.MilestonesJson)) QueueMilestones(work);
            }

            Func<CancellationToken, Task<int>>? expire = ExpireProposals;
            if (expire != null)
            {
                try { await expire(token).ConfigureAwait(false); }
                catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "proposal expiry failed: " + ex.Message); }
            }

            return changed;
        }

        /// <summary>
        /// React to an entity change notification by refreshing the Active items that track it (a mission change also
        /// refreshes its voyage's items).
        /// </summary>
        /// <param name="entityType">Entity type (mission, voyage, captain, check-run, merge-entry).</param>
        /// <param name="entityId">Entity identifier.</param>
        public void OnEntityChanged(string entityType, string entityId)
        {
            if (String.IsNullOrEmpty(entityId)) return;
            _ = Task.Run(async () =>
            {
                try
                {
                    await HandleEntityChangedAsync(entityType, entityId, _Cts?.Token ?? CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Debug(_Header + "change handling for " + entityType + " " + entityId + " failed: " + ex.Message);
                }
            });
        }

        /// <summary>
        /// Snapshot a tracked item now (used right after an action links it) and announce it.
        /// </summary>
        /// <param name="work">Tracked work.</param>
        /// <returns>Task.</returns>
        public async Task OnWorkLinkedAsync(TrackedWork work)
        {
            if (work == null) return;
            try
            {
                if (work.State != TrackedWorkStateEnum.Active)
                {
                    // A refresh-only link (cancel_*) of finished work, or work that finished before: just re-announce.
                    TrackedWorkSnapshot snapshot = await _Conversations.Snapshots.BuildAsync(work).ConfigureAwait(false);
                    Announce(work, snapshot);
                    return;
                }

                await RefreshAsync(work, CancellationToken.None, true).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "initial snapshot of " + work.EntityType + " " + work.EntityId + " failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Refresh one tracked item: build its snapshot and, when the hash changed, update the row, announce conversation.work, and
        /// post milestone messages.
        /// </summary>
        /// <param name="work">Tracked work row.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="forceAnnounce">Announce conversation.work even when nothing changed.</param>
        /// <returns>True when the snapshot changed.</returns>
        public async Task<bool> RefreshAsync(TrackedWork work, CancellationToken token = default, bool forceAnnounce = false)
        {
            if (work == null) throw new ArgumentNullException(nameof(work));
            SemaphoreSlim gate = _ItemLocks.GetOrAdd(work.Id, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                TrackedWork current = await _Database.TrackedWork.ReadAsync(work.TenantId!, work.Id, token).ConfigureAwait(false) ?? work;
                TrackedWorkSnapshot snapshot = await _Conversations.Snapshots.BuildAsync(current, token).ConfigureAwait(false);
                string hash = AskWorkSnapshotBuilder.ComputeHash(snapshot);
                bool changed = !String.Equals(hash, current.SnapshotHash, StringComparison.Ordinal);

                if (!changed)
                {
                    if (forceAnnounce) Announce(current, snapshot);
                    return false;
                }

                TrackedWorkSnapshot? previous = StoredWorkSnapshot.Read(current.SnapshotJson);
                if (previous == null && String.IsNullOrEmpty(current.SnapshotHash))
                {
                    // First snapshot ever for this row: compare against "nothing happened yet" so work that started (or
                    // finished missions) before the first refresh still produces its milestones exactly once.
                    previous = new TrackedWorkSnapshot();
                    previous.EntityType = snapshot.EntityType;
                    previous.EntityId = snapshot.EntityId;
                    previous.Title = snapshot.Title;
                    previous.State = TrackedWorkStateEnum.Active;
                    previous.Status = snapshot.EntityType == TrackedEntityTypeEnum.Job ? JobStatusEnum.Queued.ToString()
                        : (snapshot.EntityType == TrackedEntityTypeEnum.FleetActionRun ? FleetActionRunStatusEnum.Pending.ToString() : null);
                }

                TrackedWorkStateEnum previousState = current.State;
                List<AskMilestone> milestones = AskMilestoneDetector.Detect(previous, snapshot, previousState);

                current.Title = Clip(snapshot.Title, 250);
                current.Status = snapshot.Status;
                current.State = snapshot.State;
                current.SnapshotHash = hash;
                current.LastChangeUtc = DateTime.UtcNow;
                if (snapshot.State != TrackedWorkStateEnum.Active && current.CompletedUtc == null) current.CompletedUtc = DateTime.UtcNow;
                current.SnapshotJson = StoredWorkSnapshot.Write(snapshot);
                List<StoredMilestone> waiting = ReadMilestones(current);
                foreach (AskMilestone milestone in milestones) waiting.Add(new StoredMilestone { MessageId = new ConversationMessage().Id, Milestone = milestone });
                // The state and what is to be said about it are one write: a stop after it posts them at the next start.
                WriteMilestones(current, waiting);
                current = await _Database.TrackedWork.UpdateAsync(current, token).ConfigureAwait(false);
                CrashPoints.Hit(CrashPointNames.WorkStateStored);

                Announce(current, snapshot);
                if (waiting.Count > 0) QueueMilestones(current);
                if (previousState != current.State && current.ConversationId.Length > 0) await _Conversations.EmitConversationAsync(current.ConversationId, token).ConfigureAwait(false);
                return true;
            }
            finally
            {
                gate.Release();
            }
        }

        /// <summary>
        /// Follow the work that an employee's run started outside a conversation. A completion notice goes to the inbox of
        /// that employee when it ends.
        /// </summary>
        /// <param name="caller">The run's caller context.</param>
        /// <param name="toolName">Tool it called.</param>
        /// <param name="argumentsJson">Arguments of the call.</param>
        /// <param name="resultJson">Result of the call.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of items followed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<int> FollowAsync(AuthContext caller, string toolName, string? argumentsJson, string? resultJson, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(caller.EmployeeId) || !String.IsNullOrEmpty(caller.ConversationId)) return 0;
            int followed = 0;
            foreach (AskWorkLink link in AskWorkLinker.Resolve(toolName, argumentsJson, resultJson).Where(l => !l.RefreshOnly && l.EntityType != TrackedEntityTypeEnum.BlackBox))
            {
                TrackedWork work = new TrackedWork
                {
                    TenantId = caller.TenantId,
                    UserId = caller.UserId,
                    EmployeeId = caller.EmployeeId,
                    LineageId = caller.LineageId,
                    EntityType = link.EntityType,
                    EntityId = link.EntityId,
                    Title = link.EntityType + " " + link.EntityId,
                    LastChangeUtc = DateTime.UtcNow
                };
                await OnWorkLinkedAsync(await _Database.TrackedWork.CreateOrGetAsync(work, token).ConfigureAwait(false)).ConfigureAwait(false);
                followed++;
            }

            return followed;
        }

        /// <summary>
        /// Wait until the milestone messages queued for a conversation have been posted (tests and shutdown).
        /// </summary>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <returns>Task.</returns>
        public Task WaitForMilestonesAsync(string conversationId)
        {
            return _ThreadChains.TryGetValue(conversationId, out Task? chain) ? chain : Task.CompletedTask;
        }

        #endregion

        #region Private-Methods

        private async Task LoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_Settings.Executives.TrackerIntervalSeconds), token).ConfigureAwait(false);
                    await SweepAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "sweep error: " + ex.Message);
                }
            }
        }

        private async Task HandleEntityChangedAsync(string entityType, string entityId, CancellationToken token)
        {
            List<TrackedWork> targets = new List<TrackedWork>();
            string type = (entityType ?? String.Empty).ToLowerInvariant();
            if (type == "mission")
            {
                targets.AddRange(await _Database.TrackedWork.EnumerateActiveByEntityAsync(TrackedEntityTypeEnum.Mission, entityId, token).ConfigureAwait(false));
                Mission? mission = await _Database.Missions.ReadAsync(entityId, token).ConfigureAwait(false);
                if (mission != null && !String.IsNullOrEmpty(mission.VoyageId))
                    targets.AddRange(await _Database.TrackedWork.EnumerateActiveByEntityAsync(TrackedEntityTypeEnum.Voyage, mission.VoyageId!, token).ConfigureAwait(false));
            }
            else if (type == "voyage")
            {
                targets.AddRange(await _Database.TrackedWork.EnumerateActiveByEntityAsync(TrackedEntityTypeEnum.Voyage, entityId, token).ConfigureAwait(false));
            }
            else
            {
                // Captain, check-run, and merge-entry changes affect mission rows of any card; the periodic sweep is cheap
                // enough to cover them without a reverse index.
                return;
            }

            foreach (TrackedWork work in targets.GroupBy(w => w.Id).Select(g => g.First()))
            {
                await RefreshAsync(work, token).ConfigureAwait(false);
            }
        }

        // What ends without a conversation is announced to nobody; its employee gets the completion notice.
        private void Announce(TrackedWork work, TrackedWorkSnapshot snapshot)
        {
            if (work.ConversationId.Length > 0) _Conversations.AnnounceWork(work, snapshot);
        }

        private void QueueMilestones(TrackedWork work)
        {
            // Each run posts whatever the row holds by then, so one waiting run for each item is enough.
            if (!_Posting.TryAdd(work.Id, 0)) return;
            string key = work.ConversationId.Length > 0 ? work.ConversationId : work.Id;
            lock (_ChainLock)
            {
                Task previous = _ThreadChains.TryGetValue(key, out Task? chain) ? chain : Task.CompletedTask;
                Task next = previous.ContinueWith(_ => PostMilestonesAsync(work), TaskScheduler.Default).Unwrap();
                _ThreadChains[key] = next;
            }
        }

        private async Task PostMilestonesAsync(TrackedWork item)
        {
            _Posting.TryRemove(item.Id, out _);
            try
            {
                while (true)
                {
                    TrackedWork? work = await _Database.TrackedWork.ReadAsync(item.TenantId!, item.Id).ConfigureAwait(false);
                    StoredMilestone? next = work == null ? null : ReadMilestones(work).FirstOrDefault();
                    if (next == null) return;
                    // The stored snapshot is the one the milestone was found in, or a newer one.
                    TrackedWorkSnapshot snapshot = StoredWorkSnapshot.Read(work!.SnapshotJson) ?? await _Conversations.Snapshots.BuildAsync(work).ConfigureAwait(false);
                    Conversation? conversation = work.ConversationId.Length == 0 ? null : await _Conversations.ReadConversationInternalAsync(work.ConversationId).ConfigureAwait(false);
                    string? wakes = await PostMilestoneAsync(work, conversation, snapshot, next).ConfigureAwait(false);
                    await RemoveMilestoneAsync(work, next.MessageId).ConfigureAwait(false);
                    Func<string, Task>? filed = NoticeFiled;
                    if (wakes != null && filed != null) await filed(wakes).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                // It stays stored, and the next sweep tries again.
                _Logging.Warn(_Header + "posting milestones for " + item.Id + " failed: " + ex.Message);
            }
        }

        // Returns the conversation whose executive has a notice to report, or null.
        private async Task<string?> PostMilestoneAsync(TrackedWork work, Conversation? conversation, TrackedWorkSnapshot snapshot, StoredMilestone stored)
        {
            AskMilestone milestone = stored.Milestone;
            bool withOutcome = milestone.Terminal && AskWorkOutcomeFormatter.HasOutcome(snapshot);
            AskWorkResult? result = null;
            if (withOutcome)
            {
                // The final milestone states the outcome in typed, deterministic terms; the captain's voice is its
                // report (a separate turn), so this one is not narrated.
                try { result = await _Results.BuildAsync(work, snapshot, _Cts?.Token ?? CancellationToken.None).ConfigureAwait(false); }
                catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "result of " + work.Id + " could not be built: " + ex.Message); }
            }

            ConversationMessage? message = null;
            if (conversation != null)
            {
                message = await _Database.ConversationMessages.ReadAsync(conversation.TenantId!, stored.MessageId).ConfigureAwait(false);
                if (message == null)
                {
                    message = new ConversationMessage { Id = stored.MessageId, Role = ConversationMessageRoleEnum.System, Kind = ConversationMessageKindEnum.WorkUpdate, TrackedWorkId = work.Id };
                    message.ContentText = withOutcome ? AskWorkOutcomeFormatter.AppendOutcome(milestone.Text, snapshot, result) : milestone.Text;
                    string? narrated = withOutcome ? null : await NarrateAsync(conversation, milestone.Text, snapshot).ConfigureAwait(false);
                    if (narrated != null)
                    {
                        message.ContentText = narrated;
                        message.Role = ConversationMessageRoleEnum.Assistant;
                        message.CaptainId = conversation.CaptainId;
                    }

                    message = await _Conversations.AppendMessageAsync(conversation, message, true).ConfigureAwait(false);
                }

                CrashPoints.Hit(CrashPointNames.WorkMilestonePosted);
            }

            if (!milestone.Terminal) return null;
            string? employeeId = work.EmployeeId ?? conversation?.EmployeeId;
            Employee? employee = String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId).ConfigureAwait(false);
            EmployeeInboxItem notice = new EmployeeInboxItem
            {
                TenantId = work.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = employeeId,
                Kind = InboxItemKindEnum.CompletionNotice,
                ConversationId = conversation?.Id,
                LineageId = work.LineageId,
                TrackedWorkId = work.Id,
                AfterSequence = message?.Sequence,
                DedupeKey = "work-ended:" + stored.MessageId,
                Body = withOutcome ? ExecutiveTurnBuilder.BuildReportNote(snapshot, result, employee) : milestone.Text
            };
            bool reports = withOutcome && conversation != null;
            if (!reports && work.ConversationId.Length > 0)
            {
                // The milestone in the conversation says it all, and the history tells the next turn.
                notice.State = InboxItemStateEnum.Done;
                notice.Outcome = InboxItemOutcomeEnum.Skipped;
                notice.DoneUtc = DateTime.UtcNow;
            }

            await _Database.EmployeeInbox.TryCreateAsync(notice).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.WorkNoticeFiled);
            return reports ? conversation!.Id : null;
        }

        private async Task<string?> NarrateAsync(Conversation conversation, string text, TrackedWorkSnapshot snapshot)
        {
            Func<Conversation, string, TrackedWorkSnapshot, CancellationToken, Task<string?>>? narrate = Narrate;
            if (narrate == null) return null;
            try
            {
                string? narrated = await narrate(conversation, text, snapshot, _Cts?.Token ?? CancellationToken.None).ConfigureAwait(false);
                return String.IsNullOrWhiteSpace(narrated) ? null : narrated;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "narration failed: " + ex.Message);
                return null;
            }
        }

        private async Task RemoveMilestoneAsync(TrackedWork work, string messageId)
        {
            SemaphoreSlim gate = _ItemLocks.GetOrAdd(work.Id, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync().ConfigureAwait(false);
            try
            {
                TrackedWork? current = await _Database.TrackedWork.ReadAsync(work.TenantId!, work.Id).ConfigureAwait(false);
                if (current == null) return;
                WriteMilestones(current, ReadMilestones(current).Where(m => !String.Equals(m.MessageId, messageId, StringComparison.Ordinal)).ToList());
                if (current.State != TrackedWorkStateEnum.Active && current.MilestonesJson == null) current.SnapshotJson = null;
                await _Database.TrackedWork.UpdateAsync(current).ConfigureAwait(false);
            }
            finally
            {
                gate.Release();
            }
        }

        private static List<StoredMilestone> ReadMilestones(TrackedWork work)
        {
            if (String.IsNullOrEmpty(work.MilestonesJson)) return new List<StoredMilestone>();
            try { return JsonSerializer.Deserialize<List<StoredMilestone>>(work.MilestonesJson) ?? new List<StoredMilestone>(); }
            catch (JsonException) { return new List<StoredMilestone>(); }
        }

        private static void WriteMilestones(TrackedWork work, List<StoredMilestone> milestones)
        {
            work.MilestonesJson = milestones.Count == 0 ? null : JsonSerializer.Serialize(milestones);
        }

        private static string Clip(string? text, int max)
        {
            if (String.IsNullOrEmpty(text)) return String.Empty;
            return text.Length <= max ? text : text.Substring(0, max);
        }

        #endregion
    }
}
