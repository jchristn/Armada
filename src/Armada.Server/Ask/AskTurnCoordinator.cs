namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Runs the turns of executives in conversations: one running turn per conversation, started for what waits in the
    /// <see cref="OfficeQueue"/>, a prompt written by <see cref="ExecutiveTurnBuilder"/>, a run token of
    /// the turn so state-changing tool calls become proposals, owner-scoped streaming (conversation.chunk, conversation.thinking, conversation.tool,
    /// turn.changed), persistence of the reply and its tool calls, cancellation, summaries, follow-up turns after an
    /// approval, short milestone narration when the captain is idle, and the report of finished work. What arrives while a turn
    /// runs waits in the queue, and the next turn reads it together.
    /// Every turn a captain answers is stored (<see cref="Turn"/>), runs as the conversation's executive, and starts when the
    /// Admiral's dispatcher admits it, under the limits missions have.
    /// </summary>
    /// <remarks>Thread safety: running turns are tracked in a concurrent dictionary; all public
    /// methods may be called concurrently.</remarks>
    public class AskTurnCoordinator
    {
        #region Public-Members

        /// <summary>
        /// CLI permission service: pending permission prompts of a conversation are cancelled when its turn ends. Null leaves
        /// them to expire.
        /// </summary>
        public CliPermissionService? CliPermissions { get; set; } = null;

        /// <summary>
        /// Where Harbors have vessels checked out, so a turn that runs on one is told (see
        /// <see cref="AskHarborCheckoutContext"/>). Null leaves the prompt as it is.
        /// </summary>
        public HarborCheckoutDirectory? HarborCheckouts { get; set; } = null;

        /// <summary>
        /// The turns that answer consults and have no conversation, so that a freeze stops them too. Null before they start.
        /// </summary>
        public ConsultTurns? Consults { get; set; } = null;

        /// <summary>
        /// Reading docks of conversations on a vessel (AG-3.13). Null runs such turns without a checkout.
        /// </summary>
        public ReadingDockService? ReadingDocks { get; set; } = null;

        /// <summary>
        /// Called with the text of each user message and captain reply, so the black box cards of the missions it
        /// mentions can be linked (<see cref="AskActionService.LinkMentionedBlackBoxesAsync"/>). Null links none. Errors
        /// are logged and never fail the turn.
        /// </summary>
        public Func<Conversation, string, Task>? OnConversationText { get; set; } = null;

        /// <summary>
        /// Called when a stored turn ended, with whether it finished with a reply and the reply or the error, or null. The
        /// tasks the turn read are settled from it.
        /// </summary>
        public Func<Turn, bool, string?, Task>? OnTurnEnded { get; set; } = null;

        /// <summary>
        /// The queue of what waits for each conversation's next turn.
        /// </summary>
        public OfficeQueue Queue => _Queue;

        /// <summary>
        /// The desks the organization section of a prompt is written from (AG-5.4). Null builds each desk for the turn.
        /// </summary>
        public DeskService? Desks
        {
            get => _Builder.Desks;
            set => _Builder.Desks = value;
        }

        /// <summary>
        /// Where the acts of an interrupted turn are read from, to tell the turn after it. The default reads the proposals
        /// of the conversation.
        /// </summary>
        public ITurnActReader TurnActs
        {
            get => _Turns.Acts;
            set => _Turns.Acts = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Lineages that the turns of conversations join, or null for turns without one.
        /// </summary>
        public LineageContext? Lineages
        {
            get => _Turns.Lineages;
            set => _Turns.Lineages = value;
        }

        #endregion

        #region Private-Members

        private readonly string _Header = "[AskTurnCoordinator] ";
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly OfficeService _Offices;
        private readonly IAskCaptainTurnRunner _Runner;
        private readonly ITurnDispatcher _Dispatcher;
        private readonly RunTokenService? _Tokens;
        private readonly TurnService _Turns;
        private readonly OfficeQueue _Queue;
        private readonly ExecutiveTurnBuilder _Builder;
        private readonly AskSessionContinuity _Sessions;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, AskTurnHandle> _Running = new ConcurrentDictionary<string, AskTurnHandle>(StringComparer.Ordinal);

        // A milestone is worded only when the captain is free now; otherwise the plain sentence is posted.
        private static readonly TimeSpan _NarrationAdmissionWait = TimeSpan.FromSeconds(2);

        // How soon a conversation is told that its turn cannot start, and how often the reason is looked at again.
        private static readonly TimeSpan _WaitNotice = TimeSpan.FromSeconds(2);

        // What a wake may do and still have nothing to say: its own wakes, and notes to itself.
        private static readonly HashSet<string> _Bookkeeping = new HashSet<string>(StringComparer.Ordinal)
        {
            OneTimeWakeService.ScheduleTool, OneTimeWakeService.CancelTool, "armada_submit_wake_outcome", "create_memory", "update_memory", "delete_memory"
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="runner">Captain turn runner.</param>
        /// <param name="dispatcher">Admits queued turns.</param>
        /// <param name="tokens">Run token service; null disables MCP tools.</param>
        /// <param name="templates">Prompt templates (executive.system); may be null.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public AskTurnCoordinator(DatabaseDriver database, ConversationService conversations, IAskCaptainTurnRunner runner, ITurnDispatcher dispatcher, RunTokenService? tokens, IPromptTemplateService? templates, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Offices = new OfficeService(_Database);
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
            _Dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _Tokens = tokens;
            _Queue = new OfficeQueue(database, conversations, logging);
            _Builder = new ExecutiveTurnBuilder(database, templates, logging);
            if (settings != null) _Builder.Memory = settings.Memory;
            _Sessions = new AskSessionContinuity(database, logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Turns = new TurnService(database, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Settle the turns the previous Admiral process left open: each becomes Interrupted, and its conversation says so
        /// where the reply would have been. No turn is run again. Call once at startup, before turns can be started.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of turns settled.</returns>
        public async Task<int> RecoverAsync(CancellationToken token = default)
        {
            List<Turn> settled = await _Turns.RecoverAsync(ExplainInterruptionAsync, token).ConfigureAwait(false);
            return settled.Count;
        }

        /// <summary>
        /// Start a turn in every conversation in which something waits. Call it after <see cref="RecoverAsync"/>, once the
        /// dispatcher runs.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of turns started.</returns>
        public async Task<int> ResumeAsync(CancellationToken token = default)
        {
            int started = 0;
            foreach (string conversationId in await _Queue.ResumeAsync(token).ConfigureAwait(false))
            {
                try
                {
                    if (await StartNextAsync(conversationId, token).ConfigureAwait(false)) started++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "could not resume the queue of conversation " + conversationId + ": " + ex.Message);
                }
            }

            return started;
        }

        /// <summary>
        /// The id of the turn running in a conversation, or null.
        /// </summary>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <returns>Turn identifier, or null.</returns>
        public string? ActiveTurnId(string conversationId)
        {
            if (String.IsNullOrEmpty(conversationId)) return null;
            return _Running.TryGetValue(conversationId, out AskTurnHandle? handle) ? handle.TurnId : null;
        }

        /// <summary>
        /// What the turn running in a conversation has streamed so far (reply text, thinking, tool calls), or null when no turn
        /// is running. A turn that holds its reply back (<see cref="AskTurnHandle.HeldBack"/>) shows nothing either.
        /// </summary>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <returns>Progress, or null.</returns>
        public ConversationTurnProgress? ActiveTurnProgress(string conversationId)
        {
            if (String.IsNullOrEmpty(conversationId)) return null;
            return _Running.TryGetValue(conversationId, out AskTurnHandle? handle) && !handle.HeldBack ? handle.Live.Snapshot(handle) : null;
        }

        /// <summary>
        /// Persist the caller's message and, when the conversation has a captain, start a captain turn in the background.
        /// </summary>
        /// <param name="auth">Caller (conversation owner).</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="request">Message content and options.</param>
        /// <param name="token">Cancellation token for the request (the turn itself runs on its own token).</param>
        /// <returns>202 with MessageId and TurnId; 400 for an empty or oversized message; 404 when the conversation is not
        /// found; 409 when the executive is retired or too many messages wait. TurnId is null and QueuePosition is set when the message waits for the turn under way.</returns>
        public async Task<AskTurnStart> SendMessageAsync(AuthContext auth, string conversationId, ConversationMessageSendRequest? request, CancellationToken token = default)
        {
            string content = request?.Content?.Trim() ?? String.Empty;
            if (content.Length == 0) return new AskTurnStart(400, null, "Content is required");
            if (content.Length > 32000) return new AskTurnStart(400, null, "Content exceeds 32000 characters");

            Conversation? conversation = await _Conversations.GetForPostingAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return new AskTurnStart(404, null, "Conversation not found");
            AskTurnStart? closed = await RefuseAsync(auth, conversation, token).ConfigureAwait(false);
            if (closed != null) return closed;

            ConversationMessageSendResponse response = new ConversationMessageSendResponse();
            using (await _Queue.LockAsync(conversation.Id, token).ConfigureAwait(false))
            {
                List<QueuedMessage> before = await ConversationService.ReadQueueAsync(_Database, conversation.Id, token).ConfigureAwait(false);
                if (before.Count >= OfficeQueue.MaxWaiting) return new AskTurnStart(409, null, OfficeQueue.MaxWaiting + " messages already wait in this conversation. Wait for the next answer.");
                // The captain may have been changed since the conversation was read.
                Conversation? current = await _Conversations.ReadConversationInternalAsync(conversation.Id).ConfigureAwait(false);
                if (current != null) conversation.CaptainId = current.CaptainId;
                conversation = await _Conversations.ApplyAutoTitleAsync(conversation, content, token).ConfigureAwait(false);
                ConversationMessage message = new ConversationMessage { UserId = auth.UserId, Role = ConversationMessageRoleEnum.User, Kind = ConversationMessageKindEnum.Text, ContentText = content, FromRun = CallerKinds.IsRun(auth) };
                // A person who writes instead of answering the card has answered: the turn is told what was asked.
                ConversationQuestionSet? asked = CallerKinds.IsRun(auth) ? null : await _Conversations.Questions.ReadOpenAsync(conversation, token).ConfigureAwait(false);
                // Recorded first: from the moment the message is stored the set closes, also when the Admiral stops in between.
                if (asked != null) await _Database.ConversationQuestions.SetReplyAsync(asked.Id, message.Id, auth.UserId, token).ConfigureAwait(false);
                // What the person answered before in a chat thread is dropped with the set, so the turn is told it here.
                string? note = asked == null ? null : ConversationQuestionText.SupersededNote(asked, await _Database.ConversationQuestions.ReadKeptAnswersAsync(asked.TenantId, asked.Id, token).ConfigureAwait(false));
                EmployeeInboxItem item = await _Queue.FileMessageAsync(conversation, message, request?.ShowThinking == true, token, note).ConfigureAwait(false);
                if (asked != null) await _Conversations.Questions.CloseAsync(conversation, asked, ConversationQuestionStateEnum.Superseded, auth.UserId, message.Id, CancellationToken.None).ConfigureAwait(false);
                response.MessageId = message.Id;
                AskTurnHandle? handle = await TryStartAsync(conversation, TurnKindEnum.Message, item).ConfigureAwait(false);
                if (handle != null) response.TurnId = handle.TurnId;
                else response.QueuePosition = before.Count + 1;
            }

            if (response.QueuePosition != null) await _Queue.AnnounceAsync(conversation, RunningTurn(conversation.Id)).ConfigureAwait(false);
            await NotifyConversationTextAsync(conversation, content).ConfigureAwait(false);
            return new AskTurnStart(202, response, null);
        }

        /// <summary>
        /// Tell the clients of a conversation what waits in it now.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <returns>Task.</returns>
        internal Task AnnounceQueueAsync(Conversation conversation)
        {
            return _Queue.AnnounceAsync(conversation, RunningTurn(conversation.Id));
        }

        /// <summary>
        /// Stop the turn running in one of the caller's conversations.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>404 when the conversation is not found, 409 when no turn is running, 200 when the turn was asked to stop.</returns>
        public async Task<int> CancelAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            Conversation? conversation = await _Conversations.GetForPostingAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return 404;
            if (!_Running.TryGetValue(conversation.Id, out AskTurnHandle? handle)) return 409;
            try { handle.Cancellation.Cancel(); }
            catch (ObjectDisposedException) { }
            return 200;
        }

        /// <summary>
        /// Move the reply that waits for a captain to another one, and the conversation with it, so the messages behind it follow.
        /// The message, the turn and its place in the queue stay. A reply that already runs is left alone.
        /// </summary>
        /// <param name="auth">Caller (conversation owner).</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="captainId">Captain id, or null for any free captain, as the executive's captain routing allows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>200 with the conversation; 404 when it is not found or not the caller's; 409 when no reply waits.</returns>
        /// <exception cref="ArgumentException">Thrown when the caller does not see the captain, or it is inactive or cannot hold approvals.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        public async Task<AskCaptainReassignment> ReassignCaptainAsync(AuthContext auth, string conversationId, string? captainId, CancellationToken token = default)
        {
            Conversation? conversation = await _Conversations.GetConversationAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return new AskCaptainReassignment(404, null, "Conversation not found");
            string? chosen = await _Conversations.RequireCaptainIdAsync(auth, captainId, token).ConfigureAwait(false);
            string id = conversation.Id;
            AskTurnHandle? handle;
            // No turn starts meanwhile from a conversation that was read before the change.
            using (await _Queue.LockAsync(id, token).ConfigureAwait(false))
            {
                bool moved = _Running.TryGetValue(id, out handle) && handle.Stored
                    && await _Dispatcher.TryReassignAsync(handle.Turn, chosen, cancel => _Database.Turns.TryReassignAsync(handle.TurnId, chosen, cancel), token).ConfigureAwait(false);
                if (!moved) return new AskCaptainReassignment(409, null, "No reply waits in this conversation: it has already started or ended. Nothing was changed.");
                handle!.Moved();
            }

            _Logging.Info(_Header + "turn " + handle.TurnId + " in conversation " + id + " moved to " + (chosen ?? "any free captain") + " by " + auth.UserId);
            conversation = await _Conversations.GetConversationAsync(auth, id, token).ConfigureAwait(false);
            if (conversation == null) return new AskCaptainReassignment(404, null, "Conversation not found");
            await _Queue.AnnounceAsync(conversation, handle.Turn).ConfigureAwait(false);
            await _Conversations.EmitConversationAsync(id, token).ConfigureAwait(false);
            return new AskCaptainReassignment(200, conversation, null);
        }

        /// <summary>
        /// Stop one turn, whoever owns its conversation. Used by a freeze that cancels running work.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="reason">Why, for the record.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task StopAsync(Turn turn, string reason, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            // The stored end comes first: it revokes the token, so the captain can do nothing more while its process stops.
            await _Turns.EndAsync(turn.Id, TurnStateEnum.Cancelled, reason, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(turn.ConversationId)) Consults?.Stop(turn.Id);
            if (String.IsNullOrEmpty(turn.ConversationId) || !_Running.TryGetValue(turn.ConversationId, out AskTurnHandle? handle) || handle.TurnId != turn.Id) return;
            try { handle.Cancellation.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        /// <summary>
        /// Summarize one of the caller's conversations in the background: the captain writes the summary when the conversation has
        /// one, otherwise a deterministic summary is posted. Uses the conversation's turn slot.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>202 (with TurnId when a captain writes it), 404 when not found, 409 when a turn is running.</returns>
        public async Task<AskTurnStart> SummarizeAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            Conversation? conversation = await _Conversations.GetConversationAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return new AskTurnStart(404, null, "Conversation not found");
            AskTurnStart? closed = await RefuseAsync(auth, conversation, token).ConfigureAwait(false);
            if (closed != null) return closed;

            AskTurnHandle handle = new AskTurnHandle(conversation, TurnKindEnum.Summary);
            // Without a captain that may answer, the summary is written without a model.
            bool modelled = (await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, _Settings, handle.Turn, token).ConfigureAwait(false)).Count > 0;
            if (!_Running.TryAdd(conversation.Id, handle)) return new AskTurnStart(409, null, "A captain turn is already running in this conversation");
            if (modelled) await StoreAsync(handle).ConfigureAwait(false);

            ConversationMessageSendResponse response = new ConversationMessageSendResponse();
            response.TurnId = modelled ? handle.TurnId : null;
            Conversation summaryThread = conversation;
            _ = Task.Run(() => RunSummaryAsync(summaryThread, handle));
            return new AskTurnStart(202, response, null);
        }

        /// <summary>
        /// Tell the executive of a conversation something, and start a turn that reads it when the conversation is free.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="note">What it is told.</param>
        /// <param name="dedupeKey">Key under which it is told once, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the conversation is gone or the key was used before.</returns>
        public async Task<bool> WakeAsync(string conversationId, string note, string? dedupeKey, CancellationToken token = default)
        {
            Conversation? conversation = String.IsNullOrEmpty(conversationId) ? null : await _Conversations.ReadConversationInternalAsync(conversationId).ConfigureAwait(false);
            if (conversation == null || !await _Queue.FileNoteAsync(conversation, note, dedupeKey, token).ConfigureAwait(false)) return false;
            await StartNextAsync(conversation.Id, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// File a note its sender prepared in a conversation, with the sender, lineage and key it carries, and start a turn
        /// that reads it when the conversation is free.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="note">The note.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the conversation is gone or the key was used before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when note is null.</exception>
        public async Task<bool> TellAsync(string conversationId, EmployeeInboxItem note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(note);
            Conversation? conversation = String.IsNullOrEmpty(conversationId) ? null : await _Conversations.ReadConversationInternalAsync(conversationId).ConfigureAwait(false);
            if (conversation == null || !await _Queue.FileNoteAsync(conversation, note, token).ConfigureAwait(false)) return false;
            await StartNextAsync(conversation.Id, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Stop the running turn of a conversation because a person has to answer a permission prompt first. The answer wakes
        /// the executive (<see cref="TurnCliPermissionParking"/>).
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="toolName">Tool the prompt is about.</param>
        /// <returns>False when no turn runs there.</returns>
        public bool Park(string conversationId, string toolName)
        {
            if (String.IsNullOrEmpty(conversationId) || !_Running.TryGetValue(conversationId, out AskTurnHandle? handle)) return false;
            handle.ParkedOn = toolName;
            try { handle.Cancellation.Cancel(); }
            catch (ObjectDisposedException) { return false; }
            return true;
        }

        /// <summary>
        /// Start the turn that reads what waits in a conversation: its messages and notes, else the oldest notice of work
        /// that ended. Nothing starts while another turn is under way; that turn's end calls this again.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a turn was started.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversationId is null.</exception>
        public async Task<bool> StartNextAsync(string conversationId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversationId);
            using (await _Queue.LockAsync(conversationId, token).ConfigureAwait(false))
            {
                if (_Running.ContainsKey(conversationId)) return false;
                Conversation? conversation = await _Conversations.ReadConversationInternalAsync(conversationId).ConfigureAwait(false);
                if (conversation == null)
                {
                    foreach (EmployeeInboxItem orphan in await _Database.EmployeeInbox.EnumeratePendingAsync(conversationId, 1000, token).ConfigureAwait(false))
                        await _Database.EmployeeInbox.CompleteAsync(orphan.Id, InboxItemOutcomeEnum.Skipped, token).ConfigureAwait(false);
                    return false;
                }

                List<EmployeeInboxItem> waiting = await _Queue.WaitingAsync(conversation, token).ConfigureAwait(false);
                EmployeeInboxItem? next = waiting.Find(i => i.Kind == InboxItemKindEnum.Message);
                if (next != null) return await TryStartAsync(conversation, TurnKindEnum.Message, next).ConfigureAwait(false) != null;
                next = waiting.Find(i => EmployeeInboxKinds.IsNoteLike(i.Kind));
                if (next != null) return await TryStartAsync(conversation, TurnKindEnum.FollowUp, next).ConfigureAwait(false) != null;
                foreach (EmployeeInboxItem notice in waiting)
                {
                    if (await _Queue.WaitsForPartsAsync(conversation, notice, token).ConfigureAwait(false))
                    {
                        // The end of the last part calls this again; the timer is for a part that does not end.
                        ContinueQueue(conversationId, OfficeQueue.MaxPartsWait);
                        continue;
                    }

                    string? skip = await NoReportReasonAsync(conversation, notice, token).ConfigureAwait(false);
                    if (skip == null) return await TryStartAsync(conversation, TurnKindEnum.Report, notice).ConfigureAwait(false) != null;
                    _Logging.Debug(_Header + "report of " + notice.TrackedWorkId + " in conversation " + conversationId + " skipped: " + skip);
                    await _Database.EmployeeInbox.CompleteAsync(notice.Id, InboxItemOutcomeEnum.Skipped, token).ConfigureAwait(false);
                }

                return false;
            }
        }

        /// <summary>
        /// Ask the conversation's captain to word a milestone update, only when the captain is idle: Ask.NarrateMilestones is
        /// on, the conversation has a captain whose state is Idle, no turn is running in the conversation, and the dispatcher admits the
        /// narration at once. It holds one slot of the captain while it runs and is bounded by Ask.NarrationTimeoutSeconds.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="milestoneText">Deterministic milestone sentence.</param>
        /// <param name="snapshot">Current work snapshot.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain's wording, or null to use the deterministic sentence.</returns>
        public async Task<string?> NarrateAsync(Conversation conversation, string milestoneText, TrackedWorkSnapshot snapshot, CancellationToken token = default)
        {
            if (conversation == null || _Running.ContainsKey(conversation.Id)) return null;
            ExecutiveSettings limits = await LimitsAsync(conversation.EmployeeId, token).ConfigureAwait(false);
            if (!limits.NarrateMilestones) return null;

            AskTurnHandle handle = new AskTurnHandle(conversation, TurnKindEnum.Narration);
            Captain? captain = (await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, _Settings, handle.Turn, token).ConfigureAwait(false)).Find(c => c.Active && c.State == CaptainStateEnum.Idle);
            if (captain == null) return null;
            handle.Turn.CaptainId = captain.Id;
            string state = "failed";
            string? error = null;
            try
            {
                StringBuilder prompt = new StringBuilder();
                prompt.AppendLine("Rewrite this status update about work the user started, for the user, in one or two short sentences. Do not call any tools and do not add facts that are not given.");
                prompt.AppendLine();
                prompt.AppendLine("Update: " + milestoneText);
                prompt.AppendLine("Work: " + AskMilestoneDetector.Describe(snapshot));

                CaptainChatTurnOptions options = new CaptainChatTurnOptions();
                await ApplyCliPermissionsAsync(options, conversation, captain, false).ConfigureAwait(false);
                options.Prompt = prompt.ToString();
                options.TenantId = conversation.TenantId;
                options.UserId = conversation.UserId;
                options.EmployeeId = handle.Turn.EmployeeId;
                options.TimeoutMs = limits.NarrationTimeoutSeconds * 1000;
                options.Display = HarborLaunchDisplayBuilder.ForAskTurn(conversation.Id, null, captain);

                await _Turns.CreateAsync(handle.Turn, token).ConfigureAwait(false);
                handle.Stored = true;
                using (CancellationTokenSource admission = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    admission.CancelAfter(_NarrationAdmissionWait);
                    await WaitForAdmissionAsync(handle, admission.Token).ConfigureAwait(false);
                }

                // Known once the turn is stored: that places it in its lineage.
                options.LineageId = handle.Turn.LineageId;
                options.McpSessionToken = await MintTokenAsync(handle, TimeSpan.FromSeconds(limits.NarrationTimeoutSeconds + 60)).ConfigureAwait(false);
                using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(limits.NarrationTimeoutSeconds + 5));
                    CaptainChatTurnResult result = await _Runner.RunTurnAsync(options, timeout.Token).ConfigureAwait(false);
                    if (!result.Response.Success || String.IsNullOrWhiteSpace(result.Response.Reply)) return null;
                    string reply = result.Response.Reply.Trim();
                    state = "completed";
                    return reply.Length > 1000 ? reply.Substring(0, 1000) + "..." : reply;
                }
            }
            catch (OperationCanceledException)
            {
                state = "cancelled";
                return null;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                _Logging.Debug(_Header + "narration for conversation " + conversation.Id + " failed: " + ex.Message);
                return null;
            }
            finally
            {
                await EndTurnAsync(handle, state, error, null).ConfigureAwait(false);
                handle.Cancellation.Dispose();
            }
        }

        #endregion

        #region Private-Methods

        // Run the turn where the conversation asks: on its Harbor (pinned, named in messages) and in its folder, and tell
        // the captain where that is.
        private async Task ApplyRunLocationAsync(CaptainChatTurnOptions options, Conversation conversation)
        {
            options.DescribeRunLocation = true;
            options.WorkingDirectory = conversation.WorkingDirectory;
            options.HarborId = conversation.HarborId;
            if (String.IsNullOrEmpty(conversation.HarborId)) return;

            try
            {
                Armada.Core.Models.Harbor? harbor = await _Database.Harbors.ReadAsync(conversation.HarborId!).ConfigureAwait(false);
                if (harbor != null && !String.IsNullOrWhiteSpace(harbor.Name)) options.HarborName = harbor.Name;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not read Harbor " + conversation.HarborId + " for conversation " + conversation.Id + ": " + ex.Message);
            }
        }

        // A conversation on a vessel reads it in its reading dock, with the vessel's context and playbooks in the prompt, and
        // what the conversation quotes from an imported objective wrapped (AG-3.13).
        private async Task ApplyReadingDockAsync(CaptainChatTurnOptions options, Conversation conversation, Captain captain, CancellationToken token)
        {
            ReadingDockService? readingDocks = ReadingDocks;
            if (readingDocks == null || String.IsNullOrEmpty(conversation.VesselId)) return;
            ReadingDockTurn? reading = await readingDocks.PrepareAsync(conversation, captain, token).ConfigureAwait(false);
            if (reading == null) return;
            if (reading.WorkingDirectory != null)
            {
                if (!String.Equals(options.HarborId, reading.HarborId, StringComparison.Ordinal)) options.HarborName = null;
                options.WorkingDirectory = reading.WorkingDirectory;
                options.HarborId = reading.HarborId;
            }

            List<Objective> imported = await new ImportedObjectiveText(_Database).ForConversationAsync(conversation, token).ConfigureAwait(false);
            options.Prompt = ReadingDockPrompt.Compose(options.Prompt, imported, reading.PromptSection);
        }

        private async Task RunTurnAsync(Conversation conversation, AskTurnHandle handle)
        {
            string state = "failed";
            string? messageId = null;
            string? error = null;
            string? replyText = null;
            InterruptedTurnNote? told = null;
            // Set once the reply is being stored with the runner's tool calls; a failure after that must not store them twice.
            bool finishing = false;
            ConversationMessage? placeholder = null;
            string? standingOrderId = null;
            ConversationMessageKindEnum replyKind = ConversationMessageKindEnum.Text;
            try
            {
                Emit(conversation, "turn.changed", new { conversationId = conversation.Id, turnId = handle.TurnId, state = "started", messageId = (string?)null });

                await WaitForAdmissionAsync(handle, conversation, handle.Cancellation.Token).ConfigureAwait(false);
                using IDisposable logScope = RunLogScope.Push(RunWork.Of(handle.Turn));
                Conversation current = await _Conversations.ReadConversationInternalAsync(conversation.Id).ConfigureAwait(false) ?? conversation;

                // Everything that waits by now is read by this turn; what arrives from here on is the next turn's.
                List<EmployeeInboxItem> held;
                long moreWaiting;
                using (await _Queue.LockAsync(conversation.Id).ConfigureAwait(false))
                {
                    held = await _Queue.DeliverAsync(current, handle.Turn).ConfigureAwait(false);
                    moreWaiting = held.Count < InboxSection.MaxItems ? 0 : (await _Queue.WaitingAsync(current).ConfigureAwait(false)).Count(i => i.Kind != InboxItemKindEnum.CompletionNotice);
                }

                if (held.Count == 0) throw new OperationCanceledException("Nothing is left to answer.");
                await _Queue.AnnounceAsync(current, handle.Turn).ConfigureAwait(false);
                List<ConversationMessage> messages = await ReadMessagesAsync(held).ConfigureAwait(false);
                await RecordSpeakersAsync(handle.Turn, messages).ConfigureAwait(false);
                standingOrderId = messages.Count == 0 ? await WokenOrderAsync(held).ConfigureAwait(false) : null;
                bool reports = messages.Count == 0 && held.All(i => i.Kind == InboxItemKindEnum.CompletionNotice);
                if (messages.Count == 0) TurnTelemetry.Is(handle.Turn, standingOrderId != null ? TurnTelemetry.Wake : TurnTelemetry.Management);
                replyKind = reports ? ConversationMessageKindEnum.WorkReport : ConversationMessageKindEnum.Text;

                // Whether a wake has anything to say is known only when it ends. Its reply takes no place and is not streamed
                // until then, so nobody sees a message begin and disappear; it is posted whole, or not at all.
                handle.HeldBack = messages.Count == 0 && await ReadsOnlyOwnWakesAsync(held).ConfigureAwait(false);
                if (!handle.HeldBack)
                {
                    // Reserve the reply's place in the conversation now. Confirm cards, approvals, and work updates can be
                    // posted while the captain is still writing; reserving the sequence keeps them after the reply
                    // that introduced them instead of above it.
                    ConversationMessage reservation = new ConversationMessage();
                    reservation.Role = ConversationMessageRoleEnum.Assistant;
                    reservation.Kind = replyKind;
                    reservation.CaptainId = handle.CaptainId;
                    reservation.TrackedWorkId = reports ? held[0].TrackedWorkId : null;
                    reservation.ContentText = String.Empty;
                    // Not unread yet: the user is usually still looking at the conversation when the turn starts. The reply
                    // counts as unread when FinishReplyAsync fills it in, so one that lands after they left shows a badge.
                    placeholder = await _Conversations.AppendMessageAsync(conversation, reservation, false).ConfigureAwait(false);
                    messageId = placeholder.Id;
                    handle.Live.MessageId = placeholder.Id;
                    await _Database.Turns.SetReplyMessageAsync(handle.TurnId, placeholder.Id).ConfigureAwait(false);
                    handle.Turn.ReplyMessageId = placeholder.Id;
                }

                Captain? captain = await _Database.Captains.ReadAsync(handle.CaptainId!).ConfigureAwait(false);
                if (captain == null) throw new InvalidOperationException("The conversation's captain no longer exists.");
                Armada.Core.Services.CaptainEligibility.RequireActive(captain);
                told = await _Turns.DescribeInterruptedAsync(handle.Turn).ConfigureAwait(false);
                List<string> notes = InboxSection.Notes(held, moreWaiting);
                if (told != null) notes.Insert(0, told.Text);
                string? note = notes.Count == 0 ? null : String.Join("\n\n", notes);

                ExecutiveSettings limits = await LimitsAsync(handle.Turn.EmployeeId, CancellationToken.None).ConfigureAwait(false);
                List<ConversationMessage> history = await ReadHistoryAsync(current, limits.HistoryTurns, messages, placeholder?.Id).ConfigureAwait(false);
                // What the captain's session knows after this turn. What is posted while the turn runs comes after it.
                long seen = placeholder?.Sequence ?? (history.Count == 0 ? 0 : history[history.Count - 1].Sequence);

                CaptainChatTurnOptions options = new CaptainChatTurnOptions();
                await ApplyCliPermissionsAsync(options, current, captain, true).ConfigureAwait(false);
                string fullPrompt = await _Builder.BuildAsync(handle.Turn, current, captain, history, note, handle.Cancellation.Token).ConfigureAwait(false);
                await UntrustedInputRecorder.RecordAsync(_Database, _Logging, handle.Turn, "prompt", UntrustedInputRecorder.SourcesOf(fullPrompt), handle.Cancellation.Token).ConfigureAwait(false);
                bool resumeSessions = _Settings.Executives.ResumeSessions;
                RunSession? session = await _Sessions.ResumableAsync(resumeSessions, current, captain, standingOrderId, handle.Cancellation.Token).ConfigureAwait(false);
                List<ConversationMessage>? unseen = session == null ? null : AskSessionContinuity.Unseen(session, history);
                if (session != null && unseen != null)
                {
                    options.Prompt = await _Builder.BuildResumeAsync(unseen, note, handle.Cancellation.Token).ConfigureAwait(false);
                    options.SessionId = session.SessionId;
                    options.ResumeSession = true;
                }
                else
                {
                    options.Prompt = fullPrompt;
                    options.SessionId = AskSessionContinuity.Starts(resumeSessions, current, captain) ? Guid.NewGuid().ToString() : null;
                }
                options.ShowThinking = held.Any(i => i.ShowThinking);
                options.TenantId = conversation.TenantId;
                options.UserId = handle.Turn.UserId;
                options.EmployeeId = handle.Turn.EmployeeId;
                options.LineageId = handle.Turn.LineageId;
                options.McpSessionToken = await MintTokenAsync(handle, TimeSpan.FromMinutes(limits.TurnTimeoutMinutes + 5)).ConfigureAwait(false);
                options.TimeoutMs = limits.TurnTimeoutMinutes * 60000;
                options.Display = HarborLaunchDisplayBuilder.ForAskTurn(conversation.Id, messages.Count > 0 ? messages[messages.Count - 1].ContentText : history.FindLast(m => m.Role == ConversationMessageRoleEnum.User)?.ContentText, captain);
                await ApplyRunLocationAsync(options, current).ConfigureAwait(false);
                HarborCheckoutDirectory? harborCheckouts = HarborCheckouts;
                if (harborCheckouts != null)
                    options.HarborContext = (harborId, cancel) => AskHarborCheckoutContext.BuildAsync(_Database, harborCheckouts, _Conversations, current, harborId, cancel);
                await ApplyReadingDockAsync(options, current, captain, handle.Cancellation.Token).ConfigureAwait(false);
                string turnId = handle.TurnId;
                // Every streamed event is also recorded on the handle: a client that opens the conversation mid-turn restores the
                // live reply from conversation detail, and a turn that is stopped or crashes still persists its tool calls.
                options.OnChunk = delta => { handle.Live.AppendText(delta); if (!handle.HeldBack) Emit(conversation, "conversation.chunk", new { conversationId = conversation.Id, turnId, delta }); };
                options.OnThinking = delta => { handle.Live.AppendThinking(delta); if (!handle.HeldBack) Emit(conversation, "conversation.thinking", new { conversationId = conversation.Id, turnId, delta }); };
                options.OnTool = activity => { handle.Live.ObserveTool(activity); if (!handle.HeldBack) Emit(conversation, "conversation.tool", new { conversationId = conversation.Id, turnId, phase = activity.Phase, id = activity.Id, name = activity.Name, arguments = activity.Arguments, ok = activity.Ok, elapsedMs = activity.ElapsedMs, result = activity.Result, permissionDenied = activity.PermissionDenied }); };

                CaptainChatTurnResult result = await _Runner.RunTurnAsync(options, handle.Cancellation.Token).ConfigureAwait(false);
                ThrowIfStopped(handle, result);
                string sessionOutcome = options.ResumeSession ? SessionTelemetry.OutcomeResumed : SessionTelemetry.OutcomeFresh;
                // A launch with no Harbor to run on says nothing about the session, and a second try would wait for the Harbor again.
                // A timed out turn may have started work before its deadline (a dispatch among its tool calls), so it is
                // never run again.
                if (options.ResumeSession && result.Response.ErrorCode != CaptainChatErrorCodeEnum.HarborRequired && !result.TimedOut && (result.SessionUnavailable || (!result.Response.Success && result.ToolCalls.Count == 0 && String.IsNullOrEmpty(result.Response.Reply))))
                {
                    // The session could not be continued (gone, or the captain cannot): run the turn fresh with the whole prompt.
                    _Logging.Info(_Header + "turn " + handle.TurnId + " could not continue session " + options.SessionId + ", running it fresh: " + result.Response.Error);
                    await _Sessions.ForgetAsync(conversation.Id, standingOrderId).ConfigureAwait(false);
                    options.Prompt = fullPrompt;
                    options.ResumeSession = false;
                    options.SessionId = AskSessionContinuity.Starts(resumeSessions, current, captain) ? Guid.NewGuid().ToString() : null;
                    sessionOutcome = SessionTelemetry.OutcomeFellBack;
                    result = await _Runner.RunTurnAsync(options, handle.Cancellation.Token).ConfigureAwait(false);
                    ThrowIfStopped(handle, result);
                }

                // Every turn records its prompt length, so the saving of continued sessions can be measured against fresh turns.
                SessionTelemetry.Turn(sessionOutcome, captain.Runtime, options.Prompt.Length);
                await _Sessions.MarkAsync(handle.TurnId, options.ResumeSession, options.Prompt.Length).ConfigureAwait(false);
                CaptainChatMetrics? metrics = result.Response.Metrics;
                double? sessionCost = metrics?.CostUsd;
                if (metrics != null && options.ResumeSession) metrics.CostUsd = AskSessionContinuity.TurnCost(session, sessionCost);
                if (resumeSessions)
                {
                    if (result.Response.Success && !String.IsNullOrEmpty(options.SessionId)) await _Sessions.SaveAsync(current, captain, options.SessionId!, seen, sessionCost, standingOrderId).ConfigureAwait(false);
                    else await _Sessions.ForgetAsync(conversation.Id, standingOrderId).ConfigureAwait(false);
                }

                ConversationMessage reply = new ConversationMessage();
                reply.CaptainId = captain.Id;
                reply.DurationMs = result.Response.Metrics?.TotalMs.HasValue == true ? (long)Math.Round(result.Response.Metrics.TotalMs!.Value) : (long?)null;
                if (result.Response.Success)
                {
                    reply.Role = ConversationMessageRoleEnum.Assistant;
                    reply.Kind = replyKind;
                    reply.ContentText = result.Response.Reply;
                    reply.ThinkingText = result.Response.Thinking;
                    reply.Metrics = result.Response.Metrics;
                    replyText = reply.ContentText;
                    state = "completed";
                }
                else
                {
                    reply.Role = ConversationMessageRoleEnum.System;
                    reply.Kind = ConversationMessageKindEnum.Error;
                    reply.ContentText = result.Response.Error ?? "The captain did not respond.";
                    // A timed out turn keeps its metrics, as its duration does above.
                    if (result.Response.Metrics?.TotalMs != null) reply.Metrics = result.Response.Metrics;
                    error = reply.ContentText;
                }

                if (handle.HeldBack && result.Response.Success && await HasNothingToSayAsync(handle, held).ConfigureAwait(false))
                {
                    // Whoever hears of the end of the turn, such as a chat thread, gets no text to post either.
                    replyText = String.Empty;
                    _Logging.Debug(_Header + "turn " + handle.TurnId + " in conversation " + conversation.Id + " woke, found nothing and posts no reply");
                }
                else
                {
                    finishing = true;
                    reply = await FinishTurnReplyAsync(conversation, handle, placeholder, reply, result.ToolCalls).ConfigureAwait(false);
                    messageId = reply.Id;
                    CrashPoints.Hit(CrashPointNames.TurnReplyStored);
                    if (reply.Role == ConversationMessageRoleEnum.Assistant) await NotifyConversationTextAsync(conversation, reply.ContentText).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                state = "cancelled";
                try
                {
                    if (placeholder != null || handle.HeldBack)
                    {
                        ConversationMessage stopped = new ConversationMessage();
                        stopped.Role = ConversationMessageRoleEnum.System;
                        stopped.Kind = handle.ParkedOn == null ? ConversationMessageKindEnum.Error : ConversationMessageKindEnum.Text;
                        stopped.ContentText = handle.ParkedOn == null ? "Stopped before the captain finished replying." : "Waiting for an answer to the permission prompt for " + handle.ParkedOn + ". The answer continues this conversation.";
                        messageId = (await FinishTurnReplyAsync(conversation, handle, placeholder, stopped, finishing ? null : handle.Live.ToolCalls()).ConfigureAwait(false)).Id;
                    }
                }
                catch (Exception storing)
                {
                    _Logging.Warn(_Header + "could not store the last message of stopped turn " + handle.TurnId + " in conversation " + conversation.Id + ": " + storing.ToString());
                }
            }
            catch (Exception ex)
            {
                state = "failed";
                error = ex.Message;
                _Logging.Warn(_Header + "turn " + handle.TurnId + " in conversation " + conversation.Id + " failed: " + ex.ToString());
                try
                {
                    ConversationMessage failure = new ConversationMessage();
                    failure.Role = ConversationMessageRoleEnum.System;
                    failure.Kind = ConversationMessageKindEnum.Error;
                    failure.ContentText = ex.Message;
                    failure = await FinishTurnReplyAsync(conversation, handle, placeholder, failure, finishing ? null : handle.Live.ToolCalls()).ConfigureAwait(false);
                    messageId = failure.Id;
                }
                catch (Exception storing)
                {
                    _Logging.Warn(_Header + "could not store the last message of failed turn " + handle.TurnId + " in conversation " + conversation.Id + ": " + storing.ToString());
                }
            }
            finally
            {
                if (state != "completed" && _Settings.Executives.ResumeSessions) await _Sessions.ForgetAsync(conversation.Id, standingOrderId).ConfigureAwait(false);
                await DisposeItemsAsync(handle, state).ConfigureAwait(false);
                await EndTurnAsync(handle, state, error, told).ConfigureAwait(false);
                await NotifyTurnEndedAsync(handle, state, replyText ?? error).ConfigureAwait(false);
                await CancelPendingCliPermissionsAsync(conversation.Id).ConfigureAwait(false);
                Release(handle);
                Emit(conversation, "turn.changed", new { conversationId = conversation.Id, turnId = handle.TurnId, state, messageId, error });
                try { await _Conversations.EmitConversationAsync(conversation.Id).ConfigureAwait(false); }
                catch { }
                ContinueQueue(conversation.Id);
            }
        }

        // A turn stopped while its captain ran is cancelled, whatever the runner returned. Its process may end because of the
        // stop and be read as a failure first ("exited with code -1"); a failed turn would return a note it held for redelivery,
        // and a cancelled task would then be answered again.
        private static void ThrowIfStopped(AskTurnHandle handle, CaptainChatTurnResult result)
        {
            if (!result.Response.Success && handle.Cancellation.IsCancellationRequested) throw new OperationCanceledException(handle.Cancellation.Token);
        }

        // Store what a turn ends with: in the place it reserved, or as a new message when it held its reply back.
        private async Task<ConversationMessage> FinishTurnReplyAsync(Conversation conversation, AskTurnHandle handle, ConversationMessage? placeholder, ConversationMessage reply, List<ConversationToolCall>? toolCalls)
        {
            if (handle.HeldBack)
            {
                reply.CaptainId ??= handle.CaptainId;
                // Named first: after a stop in between, the turn is known to have no reply, and one that was stored is not posted twice.
                await _Database.Turns.SetReplyMessageAsync(handle.TurnId, reply.Id).ConfigureAwait(false);
                handle.Turn.ReplyMessageId = reply.Id;
            }

            return await FinishReplyAsync(conversation, placeholder, reply, toolCalls).ConfigureAwait(false);
        }

        // Whether all a turn reads are one-time wakes that its employee set for itself. A wake a person asked for is answered always.
        private async Task<bool> ReadsOnlyOwnWakesAsync(List<EmployeeInboxItem> held)
        {
            List<Wake> wakes = await _Database.Wakes.EnumerateByInboxItemsAsync(held.Select(i => i.Id).ToList()).ConfigureAwait(false);
            return wakes.All(OneTimeWakeService.IsOwn) && held.All(i => wakes.Any(w => String.Equals(w.InboxItemId, i.Id, StringComparison.Ordinal)));
        }

        // Whether the wakes of a turn all reported Quiet, and it proposed, asked and changed nothing a person should hear of. In
        // doubt it has something to say.
        private async Task<bool> HasNothingToSayAsync(AskTurnHandle handle, List<EmployeeInboxItem> held)
        {
            try
            {
                List<Wake> wakes = await _Database.Wakes.EnumerateByInboxItemsAsync(held.Select(i => i.Id).ToList()).ConfigureAwait(false);
                // An outcome of an earlier turn, which failed and gave its note back, says nothing about this one.
                if (wakes.Count == 0 || wakes.Any(w => w.State != WakeStateEnum.Ended || w.Outcome != WakeOutcomeEnum.Quiet || !String.Equals(w.TurnId, handle.TurnId, StringComparison.Ordinal))) return false;
                Turn turn = await _Database.Turns.ReadAsync(handle.TurnId).ConfigureAwait(false) ?? handle.Turn;
                if ((await _Database.ConversationQuestions.EnumerateByTurnAsync(turn.TenantId, turn.Id).ConfigureAwait(false)).Count > 0) return false;
                if ((await _Database.Proposals.EnumerateByConversationAsync(turn.TenantId, handle.ConversationId, null).ConfigureAwait(false)).Any(p => String.Equals(p.TurnId, turn.Id, StringComparison.Ordinal))) return false;
                DateTime started = turn.StartedUtc ?? turn.CreatedUtc;
                if ((await _Database.TrackedWork.EnumerateByConversationAsync(turn.TenantId, handle.ConversationId).ConfigureAwait(false)).Any(w => w.CreatedUtc >= started)) return false;
                // The reader also returns proposals from just before the turn, which are another turn's.
                return !(await TurnActs.ReadAsync(turn, Int32.MaxValue).ConfigureAwait(false)).Any(a => a.AtUtc >= started && !_Bookkeeping.Contains(a.Name));
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not tell whether turn " + handle.TurnId + " has something to say, so its reply is posted: " + ex.Message);
                return false;
            }
        }

        private async Task<ConversationMessage> FinishReplyAsync(Conversation conversation, ConversationMessage? placeholder, ConversationMessage reply, List<ConversationToolCall>? toolCalls)
        {
            if (placeholder == null)
                return await _Conversations.AppendMessageAsync(conversation, reply, true, toolCalls).ConfigureAwait(false);

            placeholder.Role = reply.Role;
            placeholder.Kind = reply.Kind;
            placeholder.ContentText = reply.ContentText;
            placeholder.ThinkingText = reply.ThinkingText;
            placeholder.CaptainId = reply.CaptainId ?? placeholder.CaptainId;
            placeholder.DurationMs = reply.DurationMs;
            placeholder.Metrics = reply.Metrics;
            return await _Conversations.CompleteMessageAsync(conversation, placeholder, true, toolCalls).ConfigureAwait(false);
        }

        private async Task RunSummaryAsync(Conversation conversation, AskTurnHandle handle)
        {
            string state = "failed";
            string? messageId = null;
            string? error = null;
            try
            {
                Emit(conversation, "turn.changed", new { conversationId = conversation.Id, turnId = handle.TurnId, state = "started", messageId = (string?)null });
                List<ConversationMessage> history = await _Conversations.ReadRecentMessagesAsync(conversation, 200).ConfigureAwait(false);

                string? summary = null;
                string? captainId = null;
                if (handle.Stored)
                {
                    await WaitForAdmissionAsync(handle, conversation, handle.Cancellation.Token).ConfigureAwait(false);
                    Captain? captain = await _Database.Captains.ReadAsync(handle.CaptainId!).ConfigureAwait(false);
                    if (captain != null && captain.Active)
                    {
                        ExecutiveSettings limits = await LimitsAsync(handle.Turn.EmployeeId, CancellationToken.None).ConfigureAwait(false);
                        CaptainChatTurnOptions options = new CaptainChatTurnOptions();
                        await ApplyCliPermissionsAsync(options, conversation, captain, false).ConfigureAwait(false);
                        options.Prompt = ExecutiveTurnBuilder.BuildPrompt(conversation, captain, history,
                            "Summarize this conversation for the user in 3 to 6 short bullet points: what was asked, what was decided or started (with ids), and what is still open. Do not call any tools.", null, null,
                            await PersonLocale.PromptLineForAsync(_Database, conversation.UserId).ConfigureAwait(false));
                        options.TenantId = conversation.TenantId;
                        options.UserId = conversation.UserId;
                        options.EmployeeId = handle.Turn.EmployeeId;
                        options.LineageId = handle.Turn.LineageId;
                        options.McpSessionToken = await MintTokenAsync(handle, TimeSpan.FromMinutes(limits.TurnTimeoutMinutes + 5)).ConfigureAwait(false);
                        options.TimeoutMs = limits.TurnTimeoutMinutes * 60000;
                        options.Display = HarborLaunchDisplayBuilder.ForAskTurn(conversation.Id, null, captain);
                        CaptainChatTurnResult result = await _Runner.RunTurnAsync(options, handle.Cancellation.Token).ConfigureAwait(false);
                        if (result.Response.Success && !String.IsNullOrWhiteSpace(result.Response.Reply))
                        {
                            summary = result.Response.Reply.Trim();
                            captainId = captain.Id;
                        }
                    }
                }

                if (summary == null) summary = BuildDeterministicSummary(history);
                ConversationMessage message = await _Conversations.SetSummaryAsync(conversation, summary, captainId).ConfigureAwait(false);
                messageId = message.Id;
                state = "completed";
            }
            catch (OperationCanceledException)
            {
                state = "cancelled";
            }
            catch (Exception ex)
            {
                error = ex.Message;
                _Logging.Warn(_Header + "summary of conversation " + conversation.Id + " failed: " + ex.Message);
            }
            finally
            {
                await EndTurnAsync(handle, state, error, null).ConfigureAwait(false);
                Release(handle);
                Emit(conversation, "turn.changed", new { conversationId = conversation.Id, turnId = handle.TurnId, state, messageId, error });
                try { await _Conversations.EmitConversationAsync(conversation.Id).ConfigureAwait(false); }
                catch { }
                ContinueQueue(conversation.Id);
            }
        }

        /// <summary>
        /// A summary written without a captain: message counts, the first and latest requests, and the actions taken.
        /// </summary>
        private static string BuildDeterministicSummary(List<ConversationMessage> history)
        {
            List<ConversationMessage> userMessages = history.Where(m => m.Role == ConversationMessageRoleEnum.User).ToList();
            List<ConversationMessage> results = history.Where(m => m.Kind == ConversationMessageKindEnum.ActionResult).ToList();
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("- " + history.Count + " message(s), " + userMessages.Count + " from you.");
            if (userMessages.Count > 0) builder.AppendLine("- First request: " + Clip(userMessages.First().ContentText, 200));
            if (userMessages.Count > 1) builder.AppendLine("- Latest request: " + Clip(userMessages.Last().ContentText, 200));
            foreach (ConversationMessage result in results.TakeLast(5)) builder.AppendLine("- " + Clip(result.ContentText, 200));
            return builder.ToString().TrimEnd();
        }

        private void ContinueQueue(string conversationId, TimeSpan delay = default)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    if (delay > TimeSpan.Zero) await Task.Delay(delay).ConfigureAwait(false);
                    await StartNextAsync(conversationId).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "could not continue the queue of conversation " + conversationId + ": " + ex.Message);
                }
            });
        }

        // Start the turn that answers an item. Null when a turn is under way; the item then waits for its end.
        private async Task<AskTurnHandle?> TryStartAsync(Conversation conversation, TurnKindEnum kind, EmployeeInboxItem item)
        {
            AskTurnHandle handle = new AskTurnHandle(conversation, kind);
            if (item.SenderUserId != null) handle.Turn.UserId = item.SenderUserId;
            handle.Turn.InboxItemId = item.Id;
            handle.Turn.LineageId = item.LineageId;
            if (!_Running.TryAdd(conversation.Id, handle))
            {
                handle.Cancellation.Dispose();
                return null;
            }

            await StoreAsync(handle).ConfigureAwait(false);
            try
            {
                await _Database.EmployeeInbox.TryBindAsync(item.Id, handle.TurnId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // Unbound, the item is still read by this turn, with everything else that waits.
                _Logging.Warn(_Header + "could not bind " + item.Id + " to turn " + handle.TurnId + ": " + ex.Message);
            }

            _ = Task.Run(() => RunTurnAsync(conversation, handle));
            return handle;
        }

        private async Task<string?> NoReportReasonAsync(Conversation conversation, EmployeeInboxItem notice, CancellationToken token)
        {
            if (!(await LimitsAsync(conversation.EmployeeId, token).ConfigureAwait(false)).ReportResultsOnCompletion) return "reports are turned off";
            if (conversation.Archived) return "the conversation is archived";
            AskTurnHandle probe = new AskTurnHandle(conversation, TurnKindEnum.Report);
            probe.Cancellation.Dispose();
            if ((await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, _Settings, probe.Turn, token).ConfigureAwait(false)).Count == 0) return "no captain may write it";
            List<ConversationMessage> recent = await _Conversations.ReadRecentMessagesAsync(conversation, 200).ConfigureAwait(false);
            if (recent.Any(m => m.Role == ConversationMessageRoleEnum.User && m.Sequence > (notice.AfterSequence ?? Int32.MaxValue))) return "the user posted after the work finished";
            if (recent.Any(m => m.Kind == ConversationMessageKindEnum.WorkReport && String.Equals(m.TrackedWorkId, notice.TrackedWorkId, StringComparison.Ordinal))) return "a report already exists";
            return null;
        }

        private Turn? RunningTurn(string conversationId)
        {
            return _Running.TryGetValue(conversationId, out AskTurnHandle? handle) ? handle.Turn : null;
        }

        private async Task<ExecutiveSettings> LimitsAsync(string? employeeId, CancellationToken token)
        {
            Employee? executive = String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            return ExecutiveTurnSettings.Resolve(_Settings.Executives, executive);
        }

        // The one standing order whose wake a turn runs, or null. A turn that runs wakes of several orders is the thread's, and a
        // one-time wake, which has no order, goes on in the session of the conversation that asked for it.
        private async Task<string?> WokenOrderAsync(List<EmployeeInboxItem> held)
        {
            List<Wake> wakes = await _Database.Wakes.EnumerateByInboxItemsAsync(held.Select(i => i.Id).ToList()).ConfigureAwait(false);
            List<string> orders = wakes.Select(w => w.StandingOrderId).Distinct(StringComparer.Ordinal).ToList();
            return orders.Count == 1 && orders[0].Length > 0 ? orders[0] : null;
        }

        private async Task<List<ConversationMessage>> ReadMessagesAsync(List<EmployeeInboxItem> held)
        {
            List<ConversationMessage> messages = new List<ConversationMessage>();
            foreach (EmployeeInboxItem item in held.Where(i => i.MessageId != null))
            {
                ConversationMessage? message = await _Database.ConversationMessages.ReadAsync(item.TenantId, item.MessageId!).ConfigureAwait(false);
                if (message != null) messages.Add(message);
            }

            return messages.OrderBy(m => m.Sequence).ToList();
        }

        // The last messages of the conversation with every one this turn answers, and without those that wait for the next.
        private async Task<List<ConversationMessage>> ReadHistoryAsync(Conversation conversation, int count, List<ConversationMessage> answered, string? placeholderId)
        {
            HashSet<string> waiting = new HashSet<string>((await ConversationService.ReadQueueAsync(_Database, conversation.Id).ConfigureAwait(false)).Select(q => q.MessageId), StringComparer.Ordinal);
            List<ConversationMessage> history = await _Conversations.ReadRecentMessagesAsync(conversation, count).ConfigureAwait(false);
            history.RemoveAll(m => m.Id == placeholderId || waiting.Contains(m.Id));
            history.AddRange(answered.Where(a => !history.Any(m => m.Id == a.Id)));
            return history.OrderBy(m => m.Sequence).ToList();
        }

        // Who speaks in the turn. It acts for the one who may do the least, and its lineage remembers all of them.
        private async Task RecordSpeakersAsync(Turn turn, List<ConversationMessage> messages)
        {
            List<string> speakers = messages.Where(m => !String.IsNullOrEmpty(m.UserId)).Select(m => m.UserId!).Distinct(StringComparer.Ordinal).ToList();
            if (speakers.Count == 0) return;
            string least = speakers[0];
            int rank = Int32.MaxValue;
            foreach (string speaker in speakers)
            {
                await _Database.EmployeeInbox.AddSpeakerAsync(turn.Id, speaker).ConfigureAwait(false);
                if (turn.LineageId != null && speaker != turn.UserId) await _Database.Lineages.AddUserAsync(turn.LineageId, turn.TenantId, speaker).ConfigureAwait(false);
                UserMaster? user = await _Database.Users.ReadByIdAsync(speaker).ConfigureAwait(false);
                int own = user == null || !user.Active ? 0 : user.IsAdmin ? 3 : user.IsTenantAdmin ? 2 : 1;
                if (own >= rank) continue;
                rank = own;
                least = speaker;
            }

            if (String.Equals(least, turn.UserId, StringComparison.Ordinal)) return;
            await _Database.Turns.SetUserAsync(turn.Id, least).ConfigureAwait(false);
            turn.UserId = least;
        }

        private async Task DisposeItemsAsync(AskTurnHandle handle, string state)
        {
            try
            {
                await _Queue.CompleteAsync(handle.TurnId, state == "completed" ? InboxItemOutcomeEnum.Answered : state == "cancelled" ? InboxItemOutcomeEnum.Cancelled : InboxItemOutcomeEnum.Failed).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not dispose of what turn " + handle.TurnId + " held: " + ex.Message);
            }
        }

        // Store the turn of a handle that already holds its conversation; a failure frees the conversation again.
        private async Task StoreAsync(AskTurnHandle handle)
        {
            try
            {
                await _Turns.CreateAsync(handle.Turn).ConfigureAwait(false);
                handle.Stored = true;
            }
            catch
            {
                Release(handle);
                throw;
            }
        }

        // Wait for the dispatcher, and tell the conversation why the turn cannot start while it cannot.
        private async Task WaitForAdmissionAsync(AskTurnHandle handle, Conversation conversation, CancellationToken token)
        {
            using CancellationTokenSource over = CancellationTokenSource.CreateLinkedTokenSource(token);
            Task telling = TellWaitAsync(handle, conversation, over.Token);
            try
            {
                await WaitForAdmissionAsync(handle, token).ConfigureAwait(false);
            }
            finally
            {
                over.Cancel();
                await telling.ConfigureAwait(false);
            }
        }

        private async Task TellWaitAsync(AskTurnHandle handle, Conversation conversation, CancellationToken token)
        {
            string? told = null;
            try
            {
                while (true)
                {
                    await Task.Delay(_WaitNotice, token).ConfigureAwait(false);
                    string? reason = handle.Turn.WaitReason == null ? null : handle.Moves + ":" + handle.Turn.WaitReason + handle.Turn.WaitDetail;
                    if (reason == null || reason == told) continue;
                    told = reason;
                    await _Queue.AnnounceAsync(conversation, handle.Turn).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task WaitForAdmissionAsync(AskTurnHandle handle, CancellationToken token)
        {
            TurnAdmission admission = await _Dispatcher.WaitForAdmissionAsync(handle.Turn, token).ConfigureAwait(false);
            if (!admission.Admitted) throw new InvalidOperationException(admission.Refusal);
            CrashPoints.Hit(CrashPointNames.TurnAdmitted);
        }

        // End the stored turn and give its slot back. The slot is held until the row says so, so a write that fails is tried again.
        private async Task EndTurnAsync(AskTurnHandle handle, string state, string? error, InterruptedTurnNote? told)
        {
            if (!handle.Stored) return;
            TurnStateEnum end = state == "completed" ? TurnStateEnum.Finished : state == "cancelled" ? TurnStateEnum.Cancelled : TurnStateEnum.Failed;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    Turn? stored = await _Database.Turns.ReadAsync(handle.TurnId).ConfigureAwait(false);
                    // A summary whose captain is gone is written without the model, so its turn never ran.
                    if (end == TurnStateEnum.Finished && stored?.State == TurnStateEnum.Queued)
                    {
                        end = TurnStateEnum.Cancelled;
                        error = "The turn was answered without its captain.";
                    }

                    await _Turns.EndAsync(handle.TurnId, end, ReasonOf(handle, end, error)).ConfigureAwait(false);
                    if (end == TurnStateEnum.Finished) await _Turns.MarkToldAsync(told, handle.TurnId).ConfigureAwait(false);
                    break;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "could not store the end of turn " + handle.TurnId + " (attempt " + attempt + "): " + ex.Message);
                    if (attempt < 3) await Task.Delay(500 * attempt).ConfigureAwait(false);
                    else _Turns.EndLater(handle.TurnId, end, ReasonOf(handle, end, error), _Dispatcher.SlotFreed);
                }
            }

            _Dispatcher.SlotFreed();
        }

        private static string? ReasonOf(AskTurnHandle handle, TurnStateEnum end, string? error)
        {
            return end == TurnStateEnum.Cancelled && error == null ? (handle.ParkedOn == null ? "Stopped." : "Waits for an answer to the permission prompt for " + handle.ParkedOn + ".") : error;
        }

        private async Task NotifyTurnEndedAsync(AskTurnHandle handle, string state, string? text)
        {
            Func<Turn, bool, string?, Task>? ended = OnTurnEnded;
            if (ended == null || !handle.Stored) return;
            try
            {
                handle.Turn.State = state == "completed" ? TurnStateEnum.Finished : state == "cancelled" ? TurnStateEnum.Cancelled : TurnStateEnum.Failed;
                await ended(handle.Turn, state == "completed", text).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "end of turn " + handle.TurnId + " was not passed on: " + ex.Message);
            }
        }

        // Say in the conversation that a turn was cut off by a restart. Safe to run twice.
        private async Task ExplainInterruptionAsync(Turn turn, TurnRecoveryRule rule)
        {
            if (String.IsNullOrEmpty(turn.ConversationId) || turn.Kind == TurnKindEnum.Narration || turn.Kind == TurnKindEnum.Summary) return;
            Conversation? conversation = await _Conversations.ReadConversationInternalAsync(turn.ConversationId!).ConfigureAwait(false);
            ConversationMessage? placeholder = String.IsNullOrEmpty(turn.ReplyMessageId) ? null : await _Database.ConversationMessages.ReadAsync(turn.TenantId, turn.ReplyMessageId!).ConfigureAwait(false);
            // A reply that was stored before the Admiral stopped stays as it is.
            ConversationMessage? reply = placeholder == null || String.IsNullOrEmpty(placeholder.ContentText) ? null : placeholder;
            QueueRecoveryEnum say = await _Queue.RecoverAsync(turn, reply).ConfigureAwait(false);
            if (conversation == null || reply != null || say == QueueRecoveryEnum.Nothing) return;

            ConversationMessage notice = new ConversationMessage();
            notice.Role = ConversationMessageRoleEnum.System;
            notice.Kind = ConversationMessageKindEnum.Error;
            notice.CaptainId = turn.CaptainId;
            notice.ContentText = say == QueueRecoveryEnum.Retried ? TurnRecoveryTable.RetriedExplanation : rule.Explanation;
            if (placeholder != null)
            {
                await FinishReplyAsync(conversation, placeholder, notice, null).ConfigureAwait(false);
            }
            else
            {
                List<ConversationMessage> latest = await _Conversations.ReadRecentMessagesAsync(conversation, 1).ConfigureAwait(false);
                if (latest.Count > 0 && latest[latest.Count - 1].Role == ConversationMessageRoleEnum.User)
                    await _Conversations.AppendMessageAsync(conversation, notice, true).ConfigureAwait(false);
            }

            if (say == QueueRecoveryEnum.Explain) await _Queue.CompleteAsync(turn.Id, InboxItemOutcomeEnum.Interrupted).ConfigureAwait(false);
        }

        // A person taken out of an office keeps the old conversations and starts no more turns in them.
        internal async Task<AskTurnStart?> RefuseAsync(AuthContext auth, Conversation conversation, CancellationToken token)
        {
            Employee? executive = String.IsNullOrEmpty(conversation.EmployeeId) ? null : await _Database.Employees.ReadAsync(conversation.EmployeeId, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(conversation.CaptainId))
            {
                Captain? chosen = await _Database.Captains.ReadAsync(conversation.CaptainId, token).ConfigureAwait(false);
                if (chosen?.Active == false) return new AskTurnStart(409, null, "Captain is inactive. Enable Active before starting new work.");
                if (chosen != null && !CaptainThreadMcpPlanner.SupportsApprovalGating(chosen.Runtime)) return new AskTurnStart(409, null, ExecutiveCaptainReader.CannotHoldApprovalMessage(chosen));
            }

            if (executive == null) return null;
            if (executive.Status == EmployeeStatusEnum.Retired) return new AskTurnStart(409, null, executive.Name + " is retired. Start a conversation with another employee.");
            if (!executive.HasOffice) return await _Offices.ReadConversableAsync(auth, executive.Id, token).ConfigureAwait(false) != null ? null : new AskTurnStart(403, null, "You can no longer see " + executive.Name + ".");
            return await _Offices.CanConverseAsync(auth, executive, token).ConfigureAwait(false) ? null : new AskTurnStart(403, null, "You are no longer a member of this office. Ask the executive's owner to add you.");
        }

        private async Task<string?> MintTokenAsync(AskTurnHandle handle, TimeSpan lifetime)
        {
            if (_Tokens == null) return null;
            // A failure ends the turn: without the token the captain could reach Armada as someone else.
            MintedRunToken minted = await _Tokens.MintForTurnAsync(handle.Turn, lifetime).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.TurnTokenMinted);
            return minted.Value;
        }

        private async Task NotifyConversationTextAsync(Conversation conversation, string? text)
        {
            Func<Conversation, string, Task>? notify = OnConversationText;
            if (notify == null || String.IsNullOrWhiteSpace(text)) return;
            try
            {
                await notify(conversation, text!).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "conversation text handling for conversation " + conversation.Id + " failed: " + ex.Message);
            }
        }

        /// <summary>
        /// Apply the CLI tool permission policy of a conversation turn (see <see cref="CliPermissionPolicyResolver.ResolveForAsk(ArmadaSettings, Conversation?, Captain, bool, bool, Employee?)"/>):
        /// the launched captain is a copy whose auto-approve option is on only for Bypass (so the CLI's own shell and
        /// file tools are never pre-approved for whoever can post to a conversation unless an admin chose Bypass, O-02), and
        /// ApproveInArmada sends Claude Code's and Mux's permission prompts to Armada (on the Admiral host, or on a Harbor
        /// that can). Narrations and summaries never prompt
        /// (nobody is waiting for them), so ApproveInArmada runs them as Refuse.
        /// </summary>
        private async Task ApplyCliPermissionsAsync(CaptainChatTurnOptions options, Conversation conversation, Captain captain, bool interactive)
        {
            Employee? executive = String.IsNullOrEmpty(conversation.EmployeeId) ? null : await _Database.Employees.ReadAsync(conversation.EmployeeId).ConfigureAwait(false);
            CliPermissionResolution permission = CliPermissionPolicyResolver.ResolveForAsk(_Settings, conversation, captain, _Tokens != null, _Conversations.HarborCanPrompt(conversation, captain.Runtime), executive);
            CliPermissionPolicyEnum effective = permission.Effective;
            if (!interactive && effective == CliPermissionPolicyEnum.ApproveInArmada) effective = CliPermissionPolicyEnum.Refuse;
            options.Captain = CaptainRuntimeOptions.WithEffectiveAutoApprove(captain, effective == CliPermissionPolicyEnum.Bypass);
            options.CliPermissionPolicy = effective;
            options.PermissionPromptTimeoutSeconds = _Settings.Permissions.PromptParkSeconds;

            // API-endpoint captains run their shell tool in-process: their prompts go straight to the service.
            CliPermissionService? permissions = CliPermissions;
            if (permissions != null && effective == CliPermissionPolicyEnum.ApproveInArmada)
            {
                CliPermissionPromptContext context = new CliPermissionPromptContext
                {
                    TenantId = conversation.TenantId,
                    UserId = conversation.UserId,
                    ConversationId = conversation.Id,
                    CaptainId = captain.Id,
                    EmployeeId = executive?.Id,
                    ExecutiveId = executive?.Id,
                    Runtime = captain.Runtime
                };
                options.PermissionPrompt = (tool, input, cancel) => permissions.PromptAsync(context, tool, input, cancel);
            }
        }

        private async Task CancelPendingCliPermissionsAsync(string conversationId)
        {
            CliPermissionService? permissions = CliPermissions;
            if (permissions == null) return;
            try
            {
                await permissions.CancelPendingAsync(conversationId, null).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not cancel CLI permission requests of conversation " + conversationId + ": " + ex.Message);
            }
        }

        private void Release(AskTurnHandle handle)
        {
            _Running.TryRemove(new KeyValuePair<string, AskTurnHandle>(handle.ConversationId, handle));
            try { handle.Cancellation.Dispose(); }
            catch { }
        }

        private void Emit(Conversation conversation, string eventType, object payload)
        {
            _Conversations.Emit(conversation, eventType, payload);
        }

        private static string Clip(string? text, int max)
        {
            if (String.IsNullOrEmpty(text)) return String.Empty;
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        #endregion
    }
}
