namespace Armada.Tui.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// State of the open conversation and the rules that change it, ported from the dashboard's
    /// <c>conversationReducer</c> (<c>lib/askConversation.ts</c>): page loads, older pages, reconciliation refetches,
    /// socket events, optimistic sends, proposals (a decided proposal never regresses to a stale Pending or Approved
    /// copy), live work snapshots, and turn lifecycle. Events for other threads are ignored. <see cref="Version"/>
    /// increases on every change so views can cache their layout. Not thread-safe; use on the UI loop.
    /// </summary>
    public class AskConversation
    {
        #region Public-Members

        /// <summary>
        /// Prefix of generated optimistic message ids (for readability only; whether a message is local is
        /// <see cref="ConversationMessage.IsLocal"/>, never this prefix).
        /// </summary>
        public const string LocalPrefix = "local-";

        /// <summary>
        /// Open thread id, or null for a new (not yet created) conversation.
        /// </summary>
        public string? ConversationId { get; private set; } = null;

        /// <summary>
        /// Open thread, or null until loaded.
        /// </summary>
        public Conversation? Thread { get; private set; } = null;

        /// <summary>
        /// Messages in sequence order (optimistic ones last among equal sequences). Never null.
        /// </summary>
        public List<ConversationMessage> Messages { get; private set; } = new List<ConversationMessage>();

        /// <summary>
        /// Older messages exist on the server.
        /// </summary>
        public bool HasMore { get; private set; } = false;

        /// <summary>
        /// Tracked work in the conversation. Never null.
        /// </summary>
        public List<TrackedWork> TrackedWork { get; private set; } = new List<TrackedWork>();

        /// <summary>
        /// Latest snapshot per tracked work id. Never null.
        /// </summary>
        public Dictionary<string, TrackedWorkSnapshot> Snapshots { get; } = new Dictionary<string, TrackedWorkSnapshot>(StringComparer.Ordinal);

        /// <summary>
        /// Tool calls by message id, read from the paged tool call enumeration for messages whose ToolCallCount is not
        /// zero (every page of each message).
        /// </summary>
        public Dictionary<string, List<ConversationToolCall>> ToolCalls { get; } = new Dictionary<string, List<ConversationToolCall>>(StringComparer.Ordinal);

        /// <summary>
        /// Mission or target rows by tracked work id, read from the paged row enumeration.
        /// </summary>
        public Dictionary<string, AskWorkRows> WorkRows { get; } = new Dictionary<string, AskWorkRows>(StringComparer.Ordinal);

        /// <summary>
        /// Latest known state of every proposal by id. Never null.
        /// </summary>
        public Dictionary<string, Proposal> Proposals { get; } = new Dictionary<string, Proposal>(StringComparer.Ordinal);

        /// <summary>
        /// Latest known copy of every CLI permission request of this conversation, by id (from cards, the thread detail,
        /// cli_permission events, and decisions). A decided copy never goes back to Pending.
        /// </summary>
        public Dictionary<string, CliPermissionRequest> CliPermissions { get; } = new Dictionary<string, CliPermissionRequest>(StringComparer.Ordinal);

        /// <summary>
        /// Latest known copy of every question set of this conversation, by id (from messages, question events, answers and
        /// dismissals). A closed copy never opens again. Never null.
        /// </summary>
        public Dictionary<string, ConversationQuestionSet> QuestionSets { get; } = new Dictionary<string, ConversationQuestionSet>(StringComparer.Ordinal);

        /// <summary>
        /// The reply being streamed, or null.
        /// </summary>
        public AskStreamingTurn? Streaming { get; private set; } = null;

        /// <summary>
        /// A captain turn is running.
        /// </summary>
        public bool TurnActive { get; private set; } = false;

        /// <summary>
        /// Messages that wait for the next answer, oldest first.
        /// </summary>
        public List<string> QueuedMessageIds { get; private set; } = new List<string>();

        /// <summary>
        /// Why the turn under way cannot start yet, or null.
        /// </summary>
        public string? WaitDetail { get; private set; } = null;

        /// <summary>
        /// Last turn failure reason, shown until the next turn, or null.
        /// </summary>
        public string? TurnError { get; private set; } = null;

        /// <summary>
        /// Locally measured metrics of finished turns, by persisted message id. Never null.
        /// </summary>
        public Dictionary<string, AskTurnMetrics> Metrics { get; } = new Dictionary<string, AskTurnMetrics>(StringComparer.Ordinal);

        /// <summary>
        /// Increases on every change.
        /// </summary>
        public long Version { get; private set; } = 0;

        /// <summary>
        /// Most messages kept in memory (W8.5 memory cap). When live messages push the transcript past it, the oldest
        /// are dropped and <see cref="HasMore"/> is set so "Load earlier messages" can fetch them again. Older pages the
        /// user loads explicitly are kept. Default 10,000; clamped to 100..1,000,000.
        /// </summary>
        public int MaxMessages
        {
            get { return _MaxMessages; }
            set { _MaxMessages = Math.Clamp(value, 100, 1000000); }
        }

        #endregion

        #region Private-Members

        private int _MaxMessages = 10000;
        private readonly HashSet<string> _ClosedTurns = new HashSet<string>(StringComparer.Ordinal);

        private static readonly HashSet<ProposalStatusEnum> _DecidedStatuses = new HashSet<ProposalStatusEnum>
        {
            ProposalStatusEnum.Executed, ProposalStatusEnum.Failed, ProposalStatusEnum.Rejected, ProposalStatusEnum.Expired
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate for a thread (or a new conversation).
        /// </summary>
        /// <param name="conversationId">Thread id, or null.</param>
        public AskConversation(string? conversationId = null)
        {
            ConversationId = conversationId;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// True for an optimistic (not yet persisted) message (<see cref="ConversationMessage.IsLocal"/>).
        /// </summary>
        /// <param name="message">Message.</param>
        /// <returns>True when local.</returns>
        public static bool IsLocal(ConversationMessage message)
        {
            return message != null && message.IsLocal;
        }

        /// <summary>
        /// True for a decided proposal status (Executed, Failed, Rejected, Expired).
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>True when decided.</returns>
        public static bool IsDecided(ProposalStatusEnum status)
        {
            return _DecidedStatuses.Contains(status);
        }

        /// <summary>
        /// Merge two copies of a proposal: a decided copy never goes back to Pending or Approved from a stale copy.
        /// </summary>
        /// <param name="previous">Known copy, or null.</param>
        /// <param name="next">Incoming copy.</param>
        /// <returns>The copy to keep.</returns>
        public static Proposal MergeProposal(Proposal? previous, Proposal next)
        {
            if (previous == null) return next;
            if (IsDecided(previous.Status) && !IsDecided(next.Status)) return previous;
            return next;
        }

        /// <summary>
        /// Merge messages by id (incoming wins), drop optimistic copies the server has now persisted (same text at or
        /// after their position), and sort by sequence.
        /// </summary>
        /// <param name="existing">Known messages.</param>
        /// <param name="incoming">Incoming messages.</param>
        /// <returns>Merged list.</returns>
        public static List<ConversationMessage> MergeMessages(IEnumerable<ConversationMessage> existing, IEnumerable<ConversationMessage> incoming)
        {
            Dictionary<string, ConversationMessage> byId = new Dictionary<string, ConversationMessage>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            foreach (ConversationMessage m in existing)
            {
                if (!byId.ContainsKey(m.Id)) order.Add(m.Id);
                byId[m.Id] = m;
            }

            List<ConversationMessage> incomingList = incoming.Where(m => m != null && !String.IsNullOrEmpty(m.Id)).ToList();
            foreach (ConversationMessage m in incomingList)
            {
                if (!byId.ContainsKey(m.Id)) order.Add(m.Id);
                byId[m.Id] = m;
            }

            List<ConversationMessage> persistedUsers = incomingList.Where(m => !IsLocal(m) && m.Role == ConversationMessageRoleEnum.User).ToList();
            List<ConversationMessage> merged = order.Select(id => byId[id])
                .Where(m => !(IsLocal(m) && persistedUsers.Any(p => p.ContentText.Trim() == m.ContentText.Trim() && p.Sequence >= m.Sequence)))
                .ToList();
            return merged
                .Select((m, i) => new KeyValuePair<int, ConversationMessage>(i, m))
                .OrderBy(p => p.Value.Sequence)
                .ThenBy(p => IsLocal(p.Value) ? 1 : 0)
                .ThenBy(p => p.Key)
                .Select(p => p.Value)
                .ToList();
        }

        /// <summary>
        /// Who wrote a message of a person when other people write in the conversation too.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <returns>The name of another person, or null for the person who started the conversation.</returns>
        public string? WriterOf(ConversationMessage message)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));
            return String.Equals(message.UserId, Thread?.UserId, StringComparison.Ordinal) ? null : message.UserName;
        }

        /// <summary>
        /// The proposal to render for a message: the latest event-driven copy wins over the embedded one (subject to
        /// <see cref="MergeProposal"/>).
        /// </summary>
        /// <param name="message">Message.</param>
        /// <returns>Proposal or null.</returns>
        public Proposal? ProposalFor(ConversationMessage message)
        {
            string? id = message.ProposalId ?? message.Proposal?.Id;
            if (id != null && Proposals.TryGetValue(id, out Proposal? known))
                return message.Proposal != null ? MergeProposal(message.Proposal, known) : known;
            return message.Proposal;
        }

        /// <summary>
        /// Which message hosts each tracked item's full live card: the first message that references it and is neither a
        /// milestone nor the captain's report of the finished work, else the first message that references it.
        /// </summary>
        /// <returns>Work id to message id.</returns>
        public Dictionary<string, string> WorkCardHosts()
        {
            Dictionary<string, string> hosts = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ConversationMessage m in Messages)
            {
                string? workId = m.TrackedWorkId ?? m.TrackedWork?.Id;
                if (workId == null || hosts.ContainsKey(workId) || m.Kind == ConversationMessageKindEnum.WorkUpdate || m.Kind == ConversationMessageKindEnum.WorkReport) continue;
                hosts[workId] = m.Id;
            }

            foreach (ConversationMessage m in Messages)
            {
                string? workId = m.TrackedWorkId ?? m.TrackedWork?.Id;
                if (workId != null && !hosts.ContainsKey(workId)) hosts[workId] = m.Id;
            }

            return hosts;
        }

        /// <summary>
        /// The tracked work row for an id, or null.
        /// </summary>
        /// <param name="workId">Work id.</param>
        /// <returns>Row or null.</returns>
        public TrackedWork? Work(string workId)
        {
            return TrackedWork.FirstOrDefault(w => w.Id == workId);
        }

        /// <summary>
        /// The snapshot for a tracked item (the latest event or fetch, else the embedded one), or null.
        /// </summary>
        /// <param name="workId">Work id.</param>
        /// <returns>Snapshot or null.</returns>
        public TrackedWorkSnapshot? SnapshotFor(string workId)
        {
            if (Snapshots.TryGetValue(workId, out TrackedWorkSnapshot? s)) return s;
            return Work(workId)?.Snapshot;
        }

        /// <summary>
        /// The loaded tool calls of a message, in the order they were made; empty until they are read.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <returns>Tool calls. Never null.</returns>
        public List<ConversationToolCall> ToolCallsFor(ConversationMessage? message)
        {
            if (message == null || String.IsNullOrEmpty(message.Id)) return new List<ConversationToolCall>();
            return ToolCalls.TryGetValue(message.Id, out List<ConversationToolCall>? calls) ? calls : new List<ConversationToolCall>();
        }

        /// <summary>
        /// Persisted messages whose tool calls have not been read yet (or have changed count since).
        /// </summary>
        /// <returns>Message ids.</returns>
        public List<string> MessagesNeedingToolCalls()
        {
            return Messages
                .Where(m => !IsLocal(m) && m.ToolCallCount > 0 && (!ToolCalls.TryGetValue(m.Id, out List<ConversationToolCall>? have) || have.Count != m.ToolCallCount))
                .Select(m => m.Id)
                .ToList();
        }

        /// <summary>
        /// Store the tool calls read for a message.
        /// </summary>
        /// <param name="conversationId">Thread the calls were read for.</param>
        /// <param name="messageId">Message id.</param>
        /// <param name="calls">Every tool call of the message, in the order they were made.</param>
        /// <returns>False when for another thread.</returns>
        public bool ApplyToolCalls(string conversationId, string messageId, List<ConversationToolCall> calls)
        {
            if (conversationId != ConversationId || String.IsNullOrEmpty(messageId)) return false;
            ToolCalls[messageId] = calls ?? new List<ConversationToolCall>();
            Changed();
            return true;
        }

        /// <summary>
        /// Pending proposals in the conversation, oldest first.
        /// </summary>
        /// <returns>Proposals.</returns>
        public List<Proposal> PendingProposals()
        {
            return Proposals.Values.Where(p => p.Status == ProposalStatusEnum.Pending).OrderBy(p => p.CreatedUtc).ToList();
        }

        /// <summary>
        /// Pending CLI permission requests of the conversation, oldest first.
        /// </summary>
        /// <returns>Requests.</returns>
        public List<CliPermissionRequest> PendingCliPermissions()
        {
            return CliPermissions.Values.Where(r => r.Status == CliPermissionRequestStatusEnum.Pending).OrderBy(r => r.CreatedUtc).ToList();
        }

        /// <summary>
        /// The CLI permission request a CliPermission card renders: the latest copy merged over the embedded one, or the
        /// request that points at the card message when the card was not hydrated (the dashboard's
        /// <c>cliRequestForMessage</c>).
        /// </summary>
        /// <param name="message">Card message.</param>
        /// <returns>Request, or null.</returns>
        public CliPermissionRequest? CliPermissionFor(ConversationMessage message)
        {
            if (message == null || message.Kind != ConversationMessageKindEnum.CliPermission) return null;
            CliPermissionRequest? embedded = message.CliPermissionRequest;
            if (embedded != null && !String.IsNullOrEmpty(embedded.Id) && CliPermissions.TryGetValue(embedded.Id, out CliPermissionRequest? known))
                return MergeCliPermission(embedded, known);
            if (embedded != null) return embedded;
            return CliPermissions.Values.FirstOrDefault(r => String.Equals(r.MessageId, message.Id, StringComparison.Ordinal));
        }

        /// <summary>
        /// Merge two copies of a request: a decided copy never goes back to Pending, otherwise the newer copy wins; names
        /// and caller flags missing from the newer copy (socket events carry none) are kept.
        /// </summary>
        /// <param name="previous">Previous copy, or null.</param>
        /// <param name="next">Incoming copy.</param>
        /// <returns>Merged copy.</returns>
        public static CliPermissionRequest MergeCliPermission(CliPermissionRequest? previous, CliPermissionRequest next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            if (previous == null) return next;
            bool prevPending = previous.Status == CliPermissionRequestStatusEnum.Pending;
            bool nextPending = next.Status == CliPermissionRequestStatusEnum.Pending;
            CliPermissionRequest winner = !prevPending && nextPending ? previous : (prevPending && !nextPending ? next : (next.LastUpdateUtc >= previous.LastUpdateUtc ? next : previous));
            CliPermissionRequest other = ReferenceEquals(winner, next) ? previous : next;
            if (String.IsNullOrEmpty(winner.CaptainName)) winner.CaptainName = other.CaptainName;
            if (String.IsNullOrEmpty(winner.VesselName)) winner.VesselName = other.VesselName;
            if (String.IsNullOrEmpty(winner.MissionTitle)) winner.MissionTitle = other.MissionTitle;
            if (String.IsNullOrEmpty(winner.ConversationTitle)) winner.ConversationTitle = other.ConversationTitle;
            if (String.IsNullOrEmpty(winner.MessageId)) winner.MessageId = other.MessageId;
            // Message events and older payloads carry no caller flags; while both copies are still pending, the flags
            // from the copy that had them (thread detail, the request routes, or a cli_permission event) are kept.
            if (winner.Status == CliPermissionRequestStatusEnum.Pending && other.Status == CliPermissionRequestStatusEnum.Pending)
            {
                winner.CanDecide = winner.CanDecide || other.CanDecide;
                winner.CanRemember = winner.CanRemember || other.CanRemember;
            }

            return winner;
        }

        /// <summary>
        /// Record a CLI permission request copy (a cli_permission event or a decision) for this conversation.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <returns>True when it belongs to this conversation.</returns>
        public bool ApplyCliPermission(CliPermissionRequest request)
        {
            if (request == null || String.IsNullOrEmpty(request.Id)) return false;
            if (ConversationId == null || !String.Equals(request.ConversationId, ConversationId, StringComparison.Ordinal)) return false;
            CliPermissions.TryGetValue(request.Id, out CliPermissionRequest? previous);
            CliPermissions[request.Id] = MergeCliPermission(previous, request);
            Changed();
            return true;
        }

        /// <summary>
        /// Merge two copies of a question set: a closed set never opens again, so a copy read before it closed does not win
        /// (the dashboard's <c>mergeQuestionSet</c>).
        /// </summary>
        /// <param name="previous">Known copy, or null.</param>
        /// <param name="next">Incoming copy.</param>
        /// <returns>The copy to keep.</returns>
        public static ConversationQuestionSet MergeQuestionSet(ConversationQuestionSet? previous, ConversationQuestionSet next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            if (previous == null) return next;
            return previous.State != ConversationQuestionStateEnum.Open && next.State == ConversationQuestionStateEnum.Open ? previous : next;
        }

        /// <summary>
        /// Record a question set copy (a question event, an answer or a dismissal) for this conversation, and show it on its
        /// message when that is loaded. A message that loads later takes the recorded copy.
        /// </summary>
        /// <param name="set">Question set.</param>
        /// <returns>True when it belongs to this conversation.</returns>
        public bool ApplyQuestionSet(ConversationQuestionSet set)
        {
            if (set == null || String.IsNullOrEmpty(set.Id)) return false;
            if (ConversationId == null || !String.Equals(set.ConversationId, ConversationId, StringComparison.Ordinal)) return false;
            QuestionSets.TryGetValue(set.Id, out ConversationQuestionSet? previous);
            ConversationQuestionSet kept = MergeQuestionSet(previous, set);
            QuestionSets[set.Id] = kept;
            foreach (ConversationMessage m in Messages)
            {
                if (m.QuestionSet?.Id == set.Id || m.Id == set.MessageId) m.QuestionSet = kept;
            }

            Changed();
            return true;
        }

        /// <summary>
        /// True when a question set is known to be answered, dismissed or superseded.
        /// </summary>
        /// <param name="setId">Question set id.</param>
        /// <returns>True when closed.</returns>
        public bool IsQuestionSetClosed(string setId)
        {
            return QuestionSets.TryGetValue(setId, out ConversationQuestionSet? set) && set.State != ConversationQuestionStateEnum.Open;
        }

        /// <summary>
        /// Start over for another thread (or a new conversation).
        /// </summary>
        /// <param name="conversationId">Thread id, or null.</param>
        public void Reset(string? conversationId)
        {
            ConversationId = conversationId;
            Thread = null;
            Messages = new List<ConversationMessage>();
            HasMore = false;
            TrackedWork = new List<TrackedWork>();
            Snapshots.Clear();
            Proposals.Clear();
            CliPermissions.Clear();
            QuestionSets.Clear();
            Streaming = null;
            TurnActive = false;
            QueuedMessageIds = new List<string>();
            WaitDetail = null;
            TurnError = null;
            Metrics.Clear();
            ToolCalls.Clear();
            WorkRows.Clear();
            _ClosedTurns.Clear();
            Changed();
        }

        /// <summary>
        /// Apply a full load (thread detail and the newest page). Keeps optimistic messages the server has not
        /// persisted yet. The thread's active turn is authoritative for whether a turn is running.
        /// </summary>
        /// <param name="conversationId">Thread id the load was for.</param>
        /// <param name="state">Detail with its paged collections.</param>
        /// <param name="messages">Newest page.</param>
        /// <param name="hasMore">Older pages exist.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>False when the load was for another thread.</returns>
        public bool Loaded(string conversationId, AskThreadState? state, IEnumerable<ConversationMessage> messages, bool hasMore, DateTime nowUtc)
        {
            if (conversationId != ConversationId) return false;
            ConversationDetail? detail = state?.Detail;
            List<ConversationMessage> incoming = messages.ToList();
            Messages = MergeMessages(Messages.Where(IsLocal).ToList(), incoming);
            TrackedWork = new List<TrackedWork>();
            foreach (TrackedWork w in state?.TrackedWork ?? new List<TrackedWork>()) UpsertWork(w);
            IndexWork(Messages);
            if (detail?.Conversation != null)
            {
                Thread = detail.Conversation;
                // A snapshot taken before the socket reported the turn finished must not revive it.
                string? activeTurn = String.IsNullOrEmpty(detail.Conversation.ActiveTurnId) || _ClosedTurns.Contains(detail.Conversation.ActiveTurnId!) ? null : detail.Conversation.ActiveTurnId;
                AskStreamingTurn? streaming = Streaming != null && !Streaming.Finished ? Streaming : null;
                TurnActive = activeTurn != null;
                Streaming = activeTurn != null ? (streaming != null && streaming.TurnId == activeTurn ? streaming : new AskStreamingTurn(activeTurn, nowUtc)) : null;
            }

            if (detail != null) SetQueue(detail);
            HasMore = hasMore;
            IndexProposals(Messages, state?.PendingProposals);
            IndexCliPermissions(Messages, state?.PendingCliPermissions);
            IndexQuestionSets(Messages);
            Changed();
            return true;
        }

        /// <summary>
        /// Apply an older page (prepended).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <param name="messages">Messages.</param>
        /// <param name="hasMore">Even older pages exist.</param>
        /// <returns>False when for another thread.</returns>
        public bool Older(string conversationId, IEnumerable<ConversationMessage> messages, bool hasMore)
        {
            if (conversationId != ConversationId) return false;
            List<ConversationMessage> incoming = messages.ToList();
            Messages = MergeMessages(Messages, incoming);
            IndexWork(incoming);
            IndexProposals(incoming, null);
            IndexCliPermissions(incoming, null);
            IndexQuestionSets(incoming);
            HasMore = hasMore;
            Changed();
            return true;
        }

        /// <summary>
        /// Apply a reconciliation refetch of the newest page; drops a finished stream (its message is now persisted).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <param name="messages">Messages.</param>
        /// <returns>False when for another thread.</returns>
        public bool Latest(string conversationId, IEnumerable<ConversationMessage> messages)
        {
            if (conversationId != ConversationId) return false;
            List<ConversationMessage> incoming = messages.ToList();
            Messages = MergeMessages(Messages, incoming);
            TrimOldest();
            IndexWork(incoming);
            IndexProposals(incoming, null);
            IndexCliPermissions(incoming, null);
            IndexQuestionSets(incoming);
            if (Streaming != null && Streaming.Finished) Streaming = null;
            Changed();
            return true;
        }

        /// <summary>
        /// Apply a thread detail refetch (tracked work, snapshots, pending proposals).
        /// </summary>
        /// <param name="conversationId">Thread id.</param>
        /// <param name="state">Detail with its paged collections.</param>
        /// <returns>False when for another thread.</returns>
        public bool Detail(string conversationId, AskThreadState? state)
        {
            ConversationDetail? detail = state?.Detail;
            if (conversationId != ConversationId || state == null || detail == null) return false;
            foreach (TrackedWork w in state.TrackedWork) UpsertWork(w);
            foreach (TrackedWork w in TrackedWork)
            {
                if (w.Snapshot != null) Snapshots[w.Id] = w.Snapshot;
            }

            if (detail.Conversation != null) Thread = detail.Conversation;
            SetQueue(detail);
            IndexProposals(new List<ConversationMessage>(), state.PendingProposals);
            IndexCliPermissions(new List<ConversationMessage>(), state.PendingCliPermissions);
            Changed();
            return true;
        }

        /// <summary>
        /// Add an optimistic user message and mark a turn active.
        /// </summary>
        /// <param name="message">Message with <see cref="ConversationMessage.IsLocal"/> set.</param>
        public void OptimisticUser(ConversationMessage message)
        {
            Messages = MergeMessages(Messages, new List<ConversationMessage> { message });
            TrimOldest();
            TurnActive = true;
            TurnError = null;
            Changed();
        }

        /// <summary>
        /// Confirm an optimistic message with the server's ids and start following the turn.
        /// </summary>
        /// <param name="localId">Local id.</param>
        /// <param name="messageId">Persisted message id, or null.</param>
        /// <param name="turnId">Turn id, or null.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="queued">True when the message waits for the turn under way.</param>
        public void ConfirmUser(string localId, string? messageId, string? turnId, DateTime nowUtc, bool queued = false)
        {
            // The event that empties the queue may have come before this answer.
            if (queued && !String.IsNullOrEmpty(messageId) && Streaming != null && !QueuedMessageIds.Contains(messageId!)) QueuedMessageIds.Add(messageId!);
            if (!String.IsNullOrEmpty(messageId))
            {
                foreach (ConversationMessage m in Messages)
                {
                    if (m.Id == localId && m.IsLocal)
                    {
                        m.Id = messageId!;
                        m.IsLocal = false;
                    }
                }
            }

            Messages = MergeMessages(new List<ConversationMessage>(), Messages);

            // The socket already reported this turn finished (a reply faster than the send's round trip): keep it ended.
            if (!String.IsNullOrEmpty(turnId) && _ClosedTurns.Contains(turnId!))
            {
                Changed();
                return;
            }

            if (!String.IsNullOrEmpty(turnId) && (Streaming == null || Streaming.TurnId != turnId))
            {
                if (Streaming != null && !Streaming.Finished && Streaming.TextLength == 0 && Streaming.Tools.Count == 0)
                {
                    AskStreamingTurn replacement = new AskStreamingTurn(turnId!, Streaming.StartedUtc);
                    replacement.AppendThinking(Streaming.Thinking);
                    Streaming = replacement;
                }
                else
                {
                    Streaming = new AskStreamingTurn(turnId!, nowUtc);
                }
            }

            if (!String.IsNullOrEmpty(turnId)) TurnActive = true;
            Changed();
        }

        /// <summary>
        /// Remove an optimistic message after a failed send.
        /// </summary>
        /// <param name="localId">Local id.</param>
        public void DropOptimistic(string localId)
        {
            Messages = Messages.Where(m => m.Id != localId).ToList();
            TurnActive = Streaming != null && !Streaming.Finished;
            Changed();
        }

        /// <summary>
        /// Record a proposal copy (from an event, a decision, or a quick action).
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        public void ApplyProposal(Proposal proposal)
        {
            if (proposal == null || String.IsNullOrEmpty(proposal.Id)) return;
            Proposals.TryGetValue(proposal.Id, out Proposal? previous);
            Proposals[proposal.Id] = MergeProposal(previous, proposal);
            Changed();
        }

        /// <summary>
        /// The rows read for a work card, or null before they are read.
        /// </summary>
        /// <param name="workId">Tracked work id.</param>
        /// <returns>Rows or null.</returns>
        public AskWorkRows? WorkRowsFor(string? workId)
        {
            if (String.IsNullOrEmpty(workId)) return null;
            return WorkRows.TryGetValue(workId!, out AskWorkRows? rows) ? rows : null;
        }

        /// <summary>
        /// Store the rows read for a work card.
        /// </summary>
        /// <param name="conversationId">Thread the rows were read for.</param>
        /// <param name="workId">Tracked work id.</param>
        /// <param name="rows">Rows.</param>
        /// <returns>False when for another thread.</returns>
        public bool ApplyWorkRows(string conversationId, string workId, AskWorkRows rows)
        {
            if (conversationId != ConversationId || String.IsNullOrEmpty(workId) || rows == null) return false;
            WorkRows[workId] = rows;
            Changed();
            return true;
        }

        /// <summary>
        /// Record a fetched snapshot.
        /// </summary>
        /// <param name="workId">Tracked work id.</param>
        /// <param name="snapshot">Snapshot.</param>
        public void ApplySnapshot(string workId, TrackedWorkSnapshot snapshot)
        {
            if (snapshot == null) return;
            Snapshots[workId] = snapshot;
            TrackedWork? w = Work(workId);
            if (w != null) AskWorkLogic.ApplySnapshot(w, snapshot);
            Changed();
        }

        /// <summary>
        /// Record an updated copy of the open thread.
        /// </summary>
        /// <param name="thread">Thread.</param>
        /// <returns>False when for another thread.</returns>
        public bool ApplyThread(Conversation thread)
        {
            if (thread == null || thread.Id != ConversationId) return false;
            Thread = thread;
            Changed();
            return true;
        }

        /// <summary>
        /// Settle a turn locally (the stop grace period elapsed without an <c>turn.changed</c>).
        /// </summary>
        public void TurnEnded()
        {
            TurnActive = false;
            if (Streaming != null && Streaming.TextLength == 0 && Streaming.Tools.Count == 0) Streaming = null;
            if (Streaming != null) Streaming.Finished = true;
            Changed();
        }

        /// <summary>
        /// Apply a socket event for the open thread.
        /// </summary>
        /// <param name="e">Event.</param>
        /// <param name="nowUtc">Arrival time.</param>
        /// <returns>True when applied (false for other threads).</returns>
        public bool Apply(AskEvent e, DateTime nowUtc)
        {
            if (e == null || ConversationId == null || e.ConversationId != ConversationId) return false;
            switch (e.Type)
            {
                case "conversation.chunk":
                case "conversation.thinking":
                case "conversation.tool":
                    return ApplyStream(e, nowUtc);
                case "turn.changed":
                    return ApplyTurn(e, nowUtc);
                case "conversation.message":
                    return ApplyMessage(e);
                case "employee.inbox.changed":
                    QueuedMessageIds = e.QueuedMessageIds;
                    WaitDetail = e.WaitDetail;
                    Changed();
                    return true;
                case "proposal.changed":
                    if (e.Proposal != null) ApplyProposal(e.Proposal);
                    return true;
                case "conversation.work":
                    return ApplyWork(e);
                case "conversation.changed":
                    if (e.Thread != null)
                    {
                        Thread = e.Thread;
                        Changed();
                    }

                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Private-Methods

        private void Changed()
        {
            Version++;
        }

        private void SetQueue(ConversationDetail detail)
        {
            QueuedMessageIds = (detail.Queue ?? new List<QueuedMessage>()).Select(q => q.MessageId).ToList();
            WaitDetail = detail.ActiveTurn?.WaitDetail;
        }

        private void TrimOldest()
        {
            if (Messages.Count <= _MaxMessages) return;
            Messages = Messages.GetRange(Messages.Count - _MaxMessages, _MaxMessages);
            HasMore = true;
        }

        private void IndexQuestionSets(IEnumerable<ConversationMessage> messages)
        {
            foreach (ConversationMessage m in messages)
            {
                if (m?.QuestionSet == null || String.IsNullOrEmpty(m.QuestionSet.Id)) continue;
                QuestionSets.TryGetValue(m.QuestionSet.Id, out ConversationQuestionSet? previous);
                m.QuestionSet = MergeQuestionSet(previous, m.QuestionSet);
                QuestionSets[m.QuestionSet.Id] = m.QuestionSet;
            }
        }

        private bool ApplyStream(AskEvent e, DateTime nowUtc)
        {
            // Late events for a turn that already finished are ignored (even after its stream was replaced).
            if (_ClosedTurns.Contains(e.TurnId)) return false;
            AskStreamingTurn? stream = Streaming != null && Streaming.TurnId == e.TurnId ? Streaming : null;
            if (stream == null)
            {
                // A late event for a turn that already closed is ignored; otherwise follow the new turn.
                if (Streaming != null && Streaming.Finished && Streaming.TurnId == e.TurnId) return false;
                stream = new AskStreamingTurn(e.TurnId, nowUtc);
            }
            else if (stream.Finished)
            {
                return false;
            }

            if (e.Type == "conversation.chunk") stream.AppendText(e.Delta, nowUtc);
            else if (e.Type == "conversation.thinking") stream.AppendThinking(e.Delta);
            else ApplyTool(stream.Tools, e);
            Streaming = stream;
            TurnActive = true;
            Changed();
            return true;
        }

        private static void ApplyTool(List<AskToolChip> tools, AskEvent e)
        {
            if (String.IsNullOrEmpty(e.ToolId)) return;
            int idx = tools.FindIndex(t => t.Id == e.ToolId);
            if (e.ToolPhase == ToolCallPhaseEnum.Started)
            {
                if (idx >= 0) return;
                AskToolChip chip = new AskToolChip();
                chip.Id = e.ToolId!;
                chip.Name = e.ToolName ?? "tool";
                chip.Status = AskToolChipStatusEnum.Running;
                chip.Arguments = e.ToolArguments;
                tools.Add(chip);
            }
            else if (e.ToolPhase == ToolCallPhaseEnum.Completed)
            {
                AskToolChip? prior = idx >= 0 ? tools[idx] : null;
                AskToolChip done = new AskToolChip();
                done.Id = e.ToolId!;
                done.Name = !String.IsNullOrEmpty(e.ToolName) ? e.ToolName! : prior?.Name ?? "tool";
                done.Status = e.ToolOk == false || e.ToolPermissionDenied == true ? AskToolChipStatusEnum.Failed : AskToolChipStatusEnum.Success;
                done.Arguments = prior?.Arguments;
                done.Result = e.ToolResult;
                done.ElapsedMs = e.ToolElapsedMs;
                done.PermissionDenied = e.ToolPermissionDenied == true;
                if (idx >= 0) tools[idx] = done;
                else tools.Add(done);
            }
        }

        private bool ApplyTurn(AskEvent e, DateTime nowUtc)
        {
            if (e.State == TurnPhaseEnum.Started)
            {
                _ClosedTurns.Remove(e.TurnId);
                if (Streaming == null || Streaming.TurnId != e.TurnId) Streaming = new AskStreamingTurn(e.TurnId, nowUtc);
                TurnActive = true;
                TurnError = null;
                Changed();
                return true;
            }

            _ClosedTurns.Add(e.TurnId);
            bool failed = e.State == TurnPhaseEnum.Failed;
            bool alreadyPersisted = e.MessageId != null && Messages.Any(m => m.Id == e.MessageId);
            AskStreamingTurn? streaming = Streaming;
            if (streaming != null && streaming.TurnId == e.TurnId)
            {
                streaming.Finished = true;
                streaming.FinalMessageId = e.MessageId;
                streaming.FinishedUtc = nowUtc;
                if (e.MessageId != null) Metrics[e.MessageId] = streaming.Metrics(nowUtc);
            }

            if (alreadyPersisted || (streaming != null && streaming.Finished && streaming.TextLength == 0 && streaming.Tools.Count == 0)) streaming = null;
            Streaming = streaming;
            TurnActive = false;
            TurnError = failed ? (e.Error ?? "failed") : null;
            Changed();
            return true;
        }

        private bool ApplyMessage(AskEvent e)
        {
            if (e.Message == null) return false;
            List<ConversationMessage> one = new List<ConversationMessage> { e.Message };
            Messages = MergeMessages(Messages, one);
            TrimOldest();
            IndexWork(one);
            IndexProposals(one, null);
            IndexCliPermissions(one, null);
            IndexQuestionSets(one);
            if (ClosesStream(e.Message)) Streaming = null;
            Changed();
            return true;
        }

        private bool ClosesStream(ConversationMessage message)
        {
            if (Streaming == null) return false;
            if (Streaming.FinalMessageId != null && message.Id == Streaming.FinalMessageId) return true;
            return Streaming.Finished && message.Role == ConversationMessageRoleEnum.Assistant
                && (message.Kind == ConversationMessageKindEnum.Text || message.Kind == ConversationMessageKindEnum.Error);
        }

        private bool ApplyWork(AskEvent e)
        {
            if (e.TrackedWork != null) UpsertWork(e.TrackedWork);
            if (e.Snapshot != null)
            {
                if (Work(e.TrackedWorkId) == null)
                {
                    TrackedWork created = new TrackedWork();
                    created.Id = e.TrackedWorkId;
                    created.ConversationId = e.ConversationId;
                    created.EntityType = e.Snapshot.EntityType;
                    created.EntityId = e.Snapshot.EntityId;
                    created.Title = e.Snapshot.Title;
                    created.Status = e.Snapshot.Status;
                    created.State = e.Snapshot.State;
                    TrackedWork.Add(created);
                }

                AskWorkLogic.ApplySnapshot(Work(e.TrackedWorkId)!, e.Snapshot);
                Snapshots[e.TrackedWorkId] = e.Snapshot;
            }

            Changed();
            return true;
        }

        private void UpsertWork(TrackedWork work)
        {
            if (work == null) return;
            int idx = TrackedWork.FindIndex(w => w.Id == work.Id);
            if (idx < 0)
            {
                TrackedWork.Add(work);
                return;
            }

            TrackedWork prior = TrackedWork[idx];
            if (work.Snapshot == null && prior.Snapshot != null) work.Snapshot = prior.Snapshot;
            if (String.IsNullOrEmpty(work.Title)) work.Title = prior.Title;
            TrackedWork[idx] = work;
        }

        private void IndexWork(IEnumerable<ConversationMessage> messages)
        {
            foreach (ConversationMessage m in messages)
            {
                if (m.TrackedWork != null && !String.IsNullOrEmpty(m.TrackedWork.Id) && Work(m.TrackedWork.Id) == null) UpsertWork(m.TrackedWork);
            }

            foreach (TrackedWork w in TrackedWork)
            {
                if (w.Snapshot != null && !Snapshots.ContainsKey(w.Id)) Snapshots[w.Id] = w.Snapshot;
            }
        }

        private void IndexCliPermissions(IEnumerable<ConversationMessage> messages, IEnumerable<CliPermissionRequest>? extra)
        {
            foreach (ConversationMessage m in messages)
            {
                CliPermissionRequest? r = m.CliPermissionRequest;
                if (r == null || String.IsNullOrEmpty(r.Id)) continue;
                CliPermissions.TryGetValue(r.Id, out CliPermissionRequest? previous);
                CliPermissions[r.Id] = MergeCliPermission(previous, r);
            }

            foreach (CliPermissionRequest r in extra ?? Enumerable.Empty<CliPermissionRequest>())
            {
                if (r == null || String.IsNullOrEmpty(r.Id)) continue;
                CliPermissions.TryGetValue(r.Id, out CliPermissionRequest? previous);
                CliPermissions[r.Id] = MergeCliPermission(previous, r);
            }
        }

        private void IndexProposals(IEnumerable<ConversationMessage> messages, IEnumerable<Proposal>? extra)
        {
            foreach (ConversationMessage m in messages)
            {
                if (m.Proposal != null && !String.IsNullOrEmpty(m.Proposal.Id))
                {
                    Proposals.TryGetValue(m.Proposal.Id, out Proposal? previous);
                    Proposals[m.Proposal.Id] = MergeProposal(previous, m.Proposal);
                }
            }

            foreach (Proposal p in extra ?? Enumerable.Empty<Proposal>())
            {
                if (p == null || String.IsNullOrEmpty(p.Id)) continue;
                Proposals.TryGetValue(p.Id, out Proposal? previous);
                Proposals[p.Id] = MergeProposal(previous, p);
            }
        }

        #endregion
    }
}
