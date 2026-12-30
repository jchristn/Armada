namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// conversations: owner-scoped CRUD, message persistence and paging, unread tracking, automatic
    /// titles, summaries, proposals, and tracked work. Threads are private to the user who created them: every
    /// caller-facing method resolves the conversation by (tenant, user, id), so another user's conversation reads as not found.
    /// Persisted changes are announced through <see cref="OnUserEvent"/> (conversation.message, conversation.changed, proposal.changed,
    /// conversation.work), which the server routes to the owner's sockets only.
    /// </summary>
    /// <remarks>Thread safety: stateless apart from injected services; safe for concurrent use. Message sequence
    /// numbers are assigned by the database under a per-thread row lock.</remarks>
    public class ConversationService
    {
        #region Public-Members

        /// <summary>
        /// Default conversation title until the first message names the conversation.
        /// </summary>
        public const string DefaultTitle = "New conversation";

        /// <summary>
        /// Maximum length of an automatic title taken from the first user message. Default 60, minimum 10, maximum 200.
        /// </summary>
        public int AutoTitleLength
        {
            get => _AutoTitleLength;
            set => _AutoTitleLength = value < 10 ? 10 : (value > 200 ? 200 : value);
        }

        /// <summary>
        /// Sink for owner-scoped events: (tenantId, userId, eventType, payload). Null disables events.
        /// </summary>
        public Action<string, string, string, object>? OnUserEvent { get; set; } = null;

        /// <summary>
        /// Called after a proposal is created (any status), for example to push a pending proposal to the conversation
        /// owner's devices. Must not block; exceptions are caught and logged. Null disables the callback.
        /// </summary>
        public Action<Proposal>? OnProposalCreated { get; set; } = null;

        /// <summary>
        /// Returns the id of the captain turn running in a conversation, or null. Null resolver means no turn is ever reported.
        /// </summary>
        public Func<string, string?>? ActiveTurnResolver { get; set; } = null;

        /// <summary>
        /// Reclaims the reading dock of a conversation on a vessel when it is archived or deleted (AG-3.13). Null keeps docks
        /// until the idle sweep.
        /// </summary>
        public IReadingDockReleaser? ReadingDocks { get; set; } = null;

        /// <summary>
        /// Returns what the captain turn running in a conversation has produced so far, or null. Conversation detail carries it as
        /// <see cref="ConversationDetail.ActiveTurn"/>. Null resolver means no progress is ever reported.
        /// </summary>
        public Func<string, ConversationTurnProgress?>? ActiveTurnProgressResolver { get; set; } = null;

        /// <summary>
        /// Whether conversation turns get run tokens (the run token service is configured). Used only to
        /// report the CLI permission fallback on conversations. Default true.
        /// </summary>
        public bool SessionTokensAvailable { get; set; } = true;

        /// <summary>
        /// Whether a connected Harbor a tenant's Ask turn may run on can send a runtime's permission prompts to Armada
        /// (tenant id, runtime). Null means no Harbor can. Used to resolve Approve in Armada before the turn is routed.
        /// </summary>
        public Func<string?, AgentRuntimeEnum, bool>? HarborPromptSupport { get; set; } = null;

        /// <summary>
        /// Whether a connected Harbor the conversation's turn may run on can send a runtime's permission prompts to Armada.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="runtime">Captain runtime.</param>
        /// <returns>True when such a Harbor is connected.</returns>
        public bool HarborCanPrompt(Conversation conversation, AgentRuntimeEnum runtime)
        {
            Func<string?, AgentRuntimeEnum, bool>? support = HarborPromptSupport;
            if (support == null || conversation == null) return false;
            try
            {
                return support(conversation.TenantId, runtime);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not check Harbor permission prompt support: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Snapshot builder used to embed the latest work snapshot in conversation details and messages.
        /// </summary>
        public AskWorkSnapshotBuilder Snapshots => _Snapshots;

        /// <summary>
        /// The questions employees ask in conversations.
        /// </summary>
        public ConversationQuestionService Questions { get; }

        #endregion

        #region Private-Members

        private readonly string _Header = "[ConversationService] ";
        private const string _MessageList = "conversation_messages";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly AskWorkSnapshotBuilder _Snapshots;
        private readonly OfficeService _Offices;
        private readonly ConcurrentDictionary<string, ConversationReaders> _Readers = new ConcurrentDictionary<string, ConversationReaders>(StringComparer.Ordinal);
        private int _AutoTitleLength = 60;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings (executives section).</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="offices">Office service, whose changes of members this service follows; null uses one of its own.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, OfficeService? offices = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Snapshots = new AskWorkSnapshotBuilder(database);
            _Offices = offices ?? new OfficeService(database);
            _Offices.OnOfficeChanged += ForgetReaders;
            Questions = new ConversationQuestionService(database, this, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a conversation owned by the caller.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="request">Optional title, captain, Harbor, and working directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created conversation.</returns>
        /// <exception cref="ArgumentException">Thrown when the captain or Harbor is not visible to the caller, the employee is
        /// retired or remote, or the working directory is longer than <see cref="Conversation.MaxWorkingDirectoryLength"/> characters.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller has no tenant or user.</exception>
        public async Task<Conversation> CreateConversationAsync(AuthContext auth, ConversationCreateRequest? request, CancellationToken token = default)
        {
            RequireOwner(auth);
            request ??= new ConversationCreateRequest();

            Conversation conversation = new Conversation();
            conversation.TenantId = auth.TenantId;
            conversation.UserId = auth.UserId;
            conversation.Title = String.IsNullOrWhiteSpace(request.Title) ? DefaultTitle : request.Title!;
            conversation.Shared = request.Shared == true;
            ConversationFolder? folder = null;
            if (!String.IsNullOrWhiteSpace(request.FolderId))
            {
                folder = await _Database.ConversationFolders.ReadAsync(auth.TenantId!, auth.UserId!, request.FolderId.Trim(), token).ConfigureAwait(false)
                    ?? throw new AskReferenceNotFoundException("Folder not found: " + request.FolderId);
            }

            Employee? executive = await RequireExecutiveAsync(auth, String.IsNullOrWhiteSpace(request.EmployeeId) ? folder?.EmployeeId : request.EmployeeId, token).ConfigureAwait(false);
            if (folder != null && !String.Equals(executive?.Id, folder.EmployeeId, StringComparison.Ordinal)) throw new ArgumentException("The folder is for another executive.");
            if (executive?.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(executive.Name + " is retired. Name another employee.");
            if (executive?.RuntimeKind == EmployeeRuntimeKindEnum.Remote) throw new ArgumentException(executive.Name + " is a remote employee: an agent outside Armada, which holds no conversation here. Send it a task instead.");
            conversation.EmployeeId = executive?.Id;
            if (request.VesselId != null) conversation.VesselId = await RequireVesselAsync(auth, request.VesselId, token).ConfigureAwait(false);
            if (request.ObjectiveId != null) conversation.ObjectiveId = await RequireObjectiveAsync(auth, request.ObjectiveId, token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(request.CaptainId))
            {
                conversation.CaptainId = await RequireCaptainIdAsync(auth, request.CaptainId, token).ConfigureAwait(false);
            }

            if (!String.IsNullOrWhiteSpace(request.HarborId))
                conversation.HarborId = await RequireVisibleHarborIdAsync(auth, request.HarborId!, token).ConfigureAwait(false);
            conversation.WorkingDirectory = ValidateWorkingDirectory(request.WorkingDirectory);
            conversation.SelectedPlaybooks = ValidatePlaybooks(request.SelectedPlaybooks, conversation.VesselId);

            if (folder != null && (await _Database.ConversationFolders.EnumerateConversationIdsAsync(auth.TenantId!, auth.UserId!, folder.Id, token).ConfigureAwait(false)).Count >= ConversationFolder.MaxConversations)
                throw new ConversationFolderRefusedException(ConversationFolderRefusedException.FullCode, "A folder can hold " + ConversationFolder.MaxConversations + " conversations.");

            conversation = await _Database.Conversations.CreateAsync(conversation, token).ConfigureAwait(false);
            if (folder != null) conversation = await FileNewAsync(auth, conversation, folder, token).ConfigureAwait(false);
            if (conversation.ObjectiveId != null) await LinkObjectiveAsync(auth, conversation, token).ConfigureAwait(false);
            await DecorateAsync(conversation, token).ConfigureAwait(false);
            EmitChanged(conversation);
            return conversation;
        }

        /// <summary>
        /// Read one of the caller's conversations.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation with ActiveWorkCount and ActiveTurnId, or null when not found or not owned.</returns>
        public async Task<Conversation?> GetConversationAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            Conversation? conversation = await ReadOwnedAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            await DecorateAsync(conversation, token).ConfigureAwait(false);
            return conversation;
        }

        /// <summary>
        /// Read a conversation to say something in it: the caller's own, or one that is shared in an office the caller owns or
        /// is a member of.
        /// </summary>
        /// <param name="auth">Authenticated caller.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation, or null when it does not exist for the caller.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        public async Task<Conversation?> GetForPostingAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            await DecorateAsync(conversation, token).ConfigureAwait(false);
            return conversation;
        }

        /// <summary>
        /// The messages of a conversation that wait for the next turn.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The messages, oldest first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<List<QueuedMessage>> ReadQueueAsync(DatabaseDriver database, string conversationId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            List<QueuedMessage> queue = new List<QueuedMessage>();
            foreach (EmployeeInboxItem item in await database.EmployeeInbox.EnumeratePendingAsync(conversationId, CollectionLimits.MaxConfigItems, token).ConfigureAwait(false))
            {
                if (item.Kind != InboxItemKindEnum.Message || item.MessageId == null) continue;
                // A turn that was started for it reads it at once, unless the turn cannot start.
                if (item.TurnId != null && (await database.Turns.ReadAsync(item.TurnId, token).ConfigureAwait(false))?.WaitReason == null) continue;
                queue.Add(new QueuedMessage { ItemId = item.Id, MessageId = item.MessageId, Position = queue.Count + 1, CreatedUtc = item.CreatedUtc });
            }

            return queue;
        }

        /// <summary>
        /// Read a conversation with counts of its tracked work, pending proposals, and pending CLI permission requests, and the
        /// running turn's progress. The collections themselves are read with <see cref="EnumerateTrackedWorkAsync"/>,
        /// <see cref="EnumerateProposalsAsync"/>, and <see cref="EnumerateToolCallsAsync"/>.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The detail, or null when not found or not owned.</returns>
        public async Task<ConversationDetail?> GetConversationDetailAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;

            ConversationDetail detail = new ConversationDetail();
            detail.TrackedWorkCount = await _Database.TrackedWork.CountByConversationAsync(conversation.TenantId!, conversation.Id, null, token).ConfigureAwait(false);
            detail.PendingProposalCount = await _Database.Proposals.CountByConversationAsync(conversation.TenantId!, conversation.Id, ProposalStatusEnum.Pending, token).ConfigureAwait(false);
            EnumerationResult<CliPermissionRequest> cli = await _Database.CliPermissionRequests.EnumeratePageAsync(new CliPermissionRequestQuery { TenantId = conversation.TenantId, ConversationId = conversation.Id, Status = CliPermissionRequestStatusEnum.Pending, MaxResults = 1 }, token).ConfigureAwait(false);
            detail.PendingCliPermissionCount = cli.TotalRecords;
            detail.OpenQuestions = await Questions.ReadOpenAsync(conversation, token).ConfigureAwait(false);

            conversation.ActiveWorkCount = (int)await _Database.TrackedWork.CountByConversationAsync(conversation.TenantId!, conversation.Id, TrackedWorkStateEnum.Active, token).ConfigureAwait(false);
            conversation.ActiveTurnId = ActiveTurnResolver?.Invoke(conversation.Id);
            if (conversation.ActiveTurnId != null)
            {
                ConversationTurnProgress? progress = ActiveTurnProgressResolver?.Invoke(conversation.Id);
                if (progress != null && String.Equals(progress.TurnId, conversation.ActiveTurnId, StringComparison.Ordinal))
                {
                    progress.ToolCallCount = progress.ToolCalls.Count;
                    detail.ActiveTurn = progress;
                }
            }

            detail.Queue = await ReadQueueAsync(_Database, conversation.Id, token).ConfigureAwait(false);
            conversation.CliPermission = await ResolveCliPermissionAsync(conversation, token).ConfigureAwait(false);
            if (conversation.Shared && conversation.UserId != null) conversation.UserName = await ReadNameAsync(conversation.UserId, token).ConfigureAwait(false);
            detail.Conversation = conversation;
            return detail;
        }

        /// <summary>
        /// Read one page of the work a caller's conversation tracks, each item with a freshly built snapshot (counts only; the
        /// mission and target rows are paged separately). Paged in the database: newest first (CreatedDescending, the
        /// default) or oldest first, id as the tie-break. Query.Status filters by state (Active, Succeeded, Failed,
        /// Cancelled).
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="query">Paging, order, and state filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the conversation is not found or not owned.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="ArgumentException">Thrown when Status is not a tracked work state.</exception>
        public async Task<EnumerationResult<TrackedWork>?> EnumerateTrackedWorkAsync(AuthContext auth, string conversationId, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            TrackedWorkStateEnum? state = null;
            if (!String.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<TrackedWorkStateEnum>(query.Status, true, out TrackedWorkStateEnum parsed))
                    throw new ArgumentException("Status must be one of " + String.Join(", ", Enum.GetNames(typeof(TrackedWorkStateEnum))) + ".", nameof(query));
                state = parsed;
            }

            EnumerationResult<TrackedWork> page = await _Database.TrackedWork.EnumeratePageByConversationAsync(conversation.TenantId!, conversation.Id, state, query, token).ConfigureAwait(false);
            foreach (TrackedWork work in page.Objects) work.Snapshot = await TryBuildSnapshotAsync(work, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Read one page of a caller's conversation's proposals, paged in the database: newest first (CreatedDescending, the
        /// default) or oldest first, id as the tie-break. Query.Status filters by proposal status (for example Pending).
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="query">Paging, order, and status filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the conversation is not found or not owned.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="ArgumentException">Thrown when Status is not a proposal status.</exception>
        public async Task<EnumerationResult<Proposal>?> EnumerateProposalsAsync(AuthContext auth, string conversationId, EnumerationQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            ProposalStatusEnum? status = null;
            if (!String.IsNullOrWhiteSpace(query.Status))
            {
                if (!Enum.TryParse<ProposalStatusEnum>(query.Status, true, out ProposalStatusEnum parsed))
                    throw new ArgumentException("Status must be one of " + String.Join(", ", Enum.GetNames(typeof(ProposalStatusEnum))) + ".", nameof(query));
                status = parsed;
            }

            EnumerationResult<Proposal> page = await _Database.Proposals.EnumeratePageByConversationAsync(conversation.TenantId!, conversation.Id, status, query, token).ConfigureAwait(false);
            foreach (Proposal proposal in page.Objects) Decorate(proposal);
            return page;
        }

        /// <summary>
        /// One page of the tool calls the captain made while writing one message, or in the running turn so far.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="query">The message or the turn, paging and order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the conversation or the message is not found.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the query names neither a message nor a turn, or both.</exception>
        public async Task<EnumerationResult<ConversationToolCall>?> EnumerateToolCallsAsync(AuthContext auth, string conversationId, ConversationToolCallQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            bool byMessage = !String.IsNullOrWhiteSpace(query.MessageId);
            if (byMessage == !String.IsNullOrWhiteSpace(query.TurnId)) throw new ArgumentException("Name either MessageId or TurnId.");
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            if (byMessage)
            {
                ConversationMessage? message = await _Database.ConversationMessages.ReadAsync(conversation.TenantId!, query.MessageId!, token).ConfigureAwait(false);
                if (message == null || !String.Equals(message.ConversationId, conversation.Id, StringComparison.Ordinal)) return null;
                return await _Database.ConversationToolCalls.EnumeratePageByMessageAsync(conversation.TenantId!, conversation.Id, message.Id, query, token).ConfigureAwait(false);
            }

            ConversationTurnProgress? progress = ActiveTurnProgressResolver?.Invoke(conversation.Id);
            List<ConversationToolCall> calls = progress != null && String.Equals(progress.TurnId, query.TurnId, StringComparison.Ordinal) ? progress.ToolCalls : new List<ConversationToolCall>();
            if (query.Order != EnumerationOrderEnum.CreatedAscending) calls = Enumerable.Reverse(calls).ToList();
            query.BindTo(conversation.Id, query.TurnId);
            return CollectionLimits.Page(query, calls);
        }

        /// <summary>
        /// Enumerate the caller's conversations (pinned first, then most recent activity).
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="request">Paging, search, and archive filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A page of conversations with ActiveWorkCount and ActiveTurnId.</returns>
        /// <exception cref="ArgumentException">Thrown when the folder filters exclude each other.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such folder.</exception>
        public async Task<EnumerationResult<Conversation>> EnumerateConversationsAsync(AuthContext auth, ConversationEnumerateRequest? request, CancellationToken token = default)
        {
            RequireOwner(auth);
            bool inFolder = !String.IsNullOrWhiteSpace(request?.FolderId);
            if (inFolder && request!.Unfiled) throw new ArgumentException("Send FolderId or Unfiled, not both.");
            if ((inFolder || request?.Unfiled == true) && request!.SharedWithMe) throw new ArgumentException("Conversations that other people shared have no folders. Leave out FolderId and Unfiled, or SharedWithMe.");
            if (inFolder && await _Database.ConversationFolders.ReadAsync(auth.TenantId!, auth.UserId!, request!.FolderId!, token).ConfigureAwait(false) == null) throw new KeyNotFoundException("Folder not found: " + request.FolderId);
            EnumerationResult<Conversation> result = await _Database.Conversations.EnumerateAsync(auth.TenantId!, auth.UserId!, request ?? new ConversationEnumerateRequest(), token).ConfigureAwait(false);
            Dictionary<string, int> active = await _Database.TrackedWork.CountByConversationsAsync(auth.TenantId!, result.Objects.Select(c => c.Id).ToList(), TrackedWorkStateEnum.Active, token).ConfigureAwait(false);
            foreach (Conversation conversation in result.Objects) await DecorateAsync(conversation, active.GetValueOrDefault(conversation.Id), token).ConfigureAwait(false);
            if (request?.SharedWithMe == true) result.Objects = result.Objects.Select(c => c.ForReaders()).ToList();
            return result;
        }

        /// <summary>
        /// Update one of the caller's conversations. Absent fields are unchanged; CaptainId present with null or empty clears it.
        /// HarborId and WorkingDirectory are unchanged when null and cleared when empty or whitespace.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="request">Fields to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated conversation, or null when not found or not owned.</returns>
        /// <exception cref="ArgumentException">Thrown when the captain or Harbor is not visible to the caller, or the
        /// working directory is longer than <see cref="Conversation.MaxWorkingDirectoryLength"/> characters.</exception>
        public async Task<Conversation?> UpdateConversationAsync(AuthContext auth, string conversationId, ConversationUpdateRequest? request, CancellationToken token = default)
        {
            Conversation? conversation = await ReadOwnedAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            request ??= new ConversationUpdateRequest();

            if (request.Title != null) conversation.Title = request.Title;
            if (request.Pinned.HasValue) conversation.Pinned = request.Pinned.Value;
            if (request.Archived.HasValue) conversation.Archived = request.Archived.Value;
            if (request.CaptainIdSpecified || request.CaptainId != null)
            {
                if (String.IsNullOrWhiteSpace(request.CaptainId))
                {
                    conversation.CaptainId = null;
                }
                else
                {
                    conversation.CaptainId = await RequireCaptainIdAsync(auth, request.CaptainId, token).ConfigureAwait(false);
                }
            }

            if (request.HarborId != null)
            {
                conversation.HarborId = String.IsNullOrWhiteSpace(request.HarborId)
                    ? null
                    : await RequireVisibleHarborIdAsync(auth, request.HarborId, token).ConfigureAwait(false);
            }

            if (request.WorkingDirectory != null) conversation.WorkingDirectory = ValidateWorkingDirectory(request.WorkingDirectory);
            if (request.VesselId != null) conversation.VesselId = await RequireVesselAsync(auth, request.VesselId, token).ConfigureAwait(false);
            string? linkedObjective = conversation.ObjectiveId;
            if (request.ObjectiveId != null) conversation.ObjectiveId = await RequireObjectiveAsync(auth, request.ObjectiveId, token).ConfigureAwait(false);
            if (request.SelectedPlaybooks != null) conversation.SelectedPlaybooks = ValidatePlaybooks(request.SelectedPlaybooks, conversation.VesselId);
            if (request.Shared.HasValue) conversation.Shared = request.Shared.Value;

            bool setsPolicy = request.CliPermissionPolicySpecified || request.CliPermissionPolicy.HasValue;
            if (setsPolicy)
            {
                if (CliPermissionAccess.IsCaptainSession(auth)) throw new UnauthorizedAccessException("A captain cannot change the CLI tool permission policy.");
                if (request.CliPermissionPolicy == CliPermissionPolicyEnum.Bypass && !CliPermissionAccess.IsAdminFor(auth, conversation.TenantId))
                    throw new UnauthorizedAccessException("Only an admin can set Bypass for CLI tools.");
                await _Database.Conversations.UpdateCliPermissionPolicyAsync(conversation.TenantId!, conversation.Id, request.CliPermissionPolicy, token).ConfigureAwait(false);
                conversation.CliPermissionPolicy = request.CliPermissionPolicy;
                _Logging.Info(_Header + "conversation " + conversation.Id + " CLI permission policy set to " + (request.CliPermissionPolicy?.ToString() ?? "inherit") + " by " + auth.UserId);
            }

            conversation = await _Database.Conversations.UpdateAsync(conversation, token).ConfigureAwait(false);
            if (conversation.ObjectiveId != null && !String.Equals(conversation.ObjectiveId, linkedObjective, StringComparison.Ordinal))
                await LinkObjectiveAsync(auth, conversation, token).ConfigureAwait(false);
            if (conversation.Archived && conversation.DockId != null && ReadingDocks != null)
                await ReadingDocks.ReleaseAsync(conversation, "archived", token).ConfigureAwait(false);
            await DecorateAsync(conversation, token).ConfigureAwait(false);
            EmitChanged(conversation);
            return conversation;
        }

        /// <summary>
        /// Check a captain that is chosen for a conversation: the caller sees it, it is active, and it can hold a tool call for
        /// approval.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="captainId">Captain id, or null or empty for any free captain.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain's id, or null for any free captain.</returns>
        /// <exception cref="ArgumentException">Thrown when the captain cannot be chosen.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller has no tenant or user.</exception>
        public async Task<string?> RequireCaptainIdAsync(AuthContext auth, string? captainId, CancellationToken token = default)
        {
            RequireOwner(auth);
            if (String.IsNullOrWhiteSpace(captainId)) return null;
            Captain? captain = await ReadVisibleCaptainAsync(auth, captainId, token).ConfigureAwait(false);
            if (captain == null) throw new AskReferenceNotFoundException("Captain not found: " + captainId);
            CaptainEligibility.RequireActive(captain);
            RequireApprovalGating(captain);
            return captain.Id;
        }

        /// <summary>
        /// Delete one of the caller's conversations with its messages, tool calls, proposals, and tracked work (the work itself
        /// is untouched).
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when deleted; false when not found or not owned.</returns>
        public async Task<bool> DeleteConversationAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            RequireOwner(auth);
            if (String.IsNullOrWhiteSpace(conversationId)) return false;
            if (ReadingDocks != null)
            {
                Conversation? existing = await _Database.Conversations.ReadAsync(auth.TenantId!, auth.UserId!, conversationId, token).ConfigureAwait(false);
                if (existing?.DockId != null) await ReadingDocks.ReleaseAsync(existing, "deleted", token).ConfigureAwait(false);
            }

            ConversationQuestionSet? open = await _Database.ConversationQuestions.ReadOpenAsync(auth.TenantId!, conversationId, token).ConfigureAwait(false);
            bool deleted = await _Database.Conversations.DeleteAsync(auth.TenantId!, auth.UserId!, conversationId, token).ConfigureAwait(false);
            if (deleted && open != null) Questions.Forget(open);
            return deleted;
        }

        /// <summary>
        /// Mark one of the caller's conversations read (UnreadCount = 0).
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated conversation, or null when not found or not owned.</returns>
        public async Task<Conversation?> MarkReadAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            RequireOwner(auth);
            if (String.IsNullOrWhiteSpace(conversationId)) return null;
            bool updated = await _Database.Conversations.MarkReadAsync(auth.TenantId!, auth.UserId!, conversationId, token).ConfigureAwait(false);
            if (!updated) return null;
            Conversation? conversation = await GetConversationAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation != null) EmitChanged(conversation);
            return conversation;
        }

        /// <summary>
        /// Mark one of the caller's conversations unread (UnreadCount = 1 when it was 0).
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated conversation, or null when not found or not owned.</returns>
        public async Task<Conversation?> MarkUnreadAsync(AuthContext auth, string conversationId, CancellationToken token = default)
        {
            RequireOwner(auth);
            if (String.IsNullOrWhiteSpace(conversationId)) return null;
            bool updated = await _Database.Conversations.MarkUnreadAsync(auth.TenantId!, auth.UserId!, conversationId, token).ConfigureAwait(false);
            if (!updated) return null;
            Conversation? conversation = await GetConversationAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation != null) EmitChanged(conversation);
            return conversation;
        }

        /// <summary>
        /// Read a page of a conversation's messages, newest page first when BeforeSequence is null, each with its tool call count,
        /// proposal, and tracked work (with a counts-only snapshot) populated. Messages within the page are in ascending
        /// sequence; the page holds at most 200 messages.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="request">Paging request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the conversation is not found or not owned.</returns>
        /// <exception cref="PagingException">Thrown when the continuation token is damaged, belongs to another conversation, or comes with BeforeSequence.</exception>
        public async Task<ConversationMessagePage?> EnumerateMessagesAsync(AuthContext auth, string conversationId, ConversationMessageEnumerateRequest? request, CancellationToken token = default)
        {
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return null;
            request ??= new ConversationMessageEnumerateRequest();

            string binding = QueryBinding.OfScope(conversation.TenantId, conversation.Id);
            int? before = request.BeforeSequence;
            if (!String.IsNullOrEmpty(request.ContinuationToken))
            {
                if (before.HasValue) throw PagingException.Mixed("BeforeSequence cannot be combined with ContinuationToken. Send one of them.");
                ContinuationToken position = ContinuationToken.Decode(request.ContinuationToken);
                if (!position.IsKeyset || position.List != _MessageList || position.Binding != binding || position.SortKey > Int32.MaxValue) throw PagingException.MismatchedToken();
                before = (int)position.SortKey!.Value;
            }

            int size = request.MaxResults ?? ConversationMessageEnumerateRequest.DefaultPageSize;
            ConversationMessagePage page = await _Database.ConversationMessages.EnumerateAsync(conversation.TenantId!, conversation.Id, before, size, token).ConfigureAwait(false);
            if (page.HasMore && page.Messages.Count > 0)
                page.ContinuationToken = new ContinuationToken { List = _MessageList, Binding = binding, SortKey = page.Messages[0].Sequence, Id = page.Messages[0].Id }.Encode();
            await PopulateAsync(conversation, page.Messages, token, auth).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Read the most recent messages of a conversation (for prompt history), oldest first, without nested data.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="count">Maximum messages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Messages in ascending sequence.</returns>
        public async Task<List<ConversationMessage>> ReadRecentMessagesAsync(Conversation conversation, int count, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            ConversationMessagePage page = await _Database.ConversationMessages.EnumerateAsync(conversation.TenantId!, conversation.Id, null, count, token).ConfigureAwait(false);
            return page.Messages;
        }

        /// <summary>
        /// Read a conversation by id regardless of owner (server-internal: MCP gate, work tracker, turn runner).
        /// </summary>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation, or null.</returns>
        public async Task<Conversation?> ReadConversationInternalAsync(string conversationId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(conversationId)) return null;
            return await _Database.Conversations.ReadByIdAsync(conversationId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Append a message to a conversation, store its tool calls, and announce it (conversation.message with nested data, then
        /// conversation.changed with the new counters).
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="message">Message; tenant, user, and conversation are filled in from the conversation.</param>
        /// <param name="countsAsUnread">Whether the message increments the unread counter.</param>
        /// <param name="toolCalls">Tool calls to store with the message, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored message with its sequence and nested data.</returns>
        public async Task<ConversationMessage> AppendMessageAsync(Conversation conversation, ConversationMessage message, bool countsAsUnread, List<ConversationToolCall>? toolCalls = null, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (message == null) throw new ArgumentNullException(nameof(message));
            message.TenantId = conversation.TenantId;
            // A message of a person in a shared office names that person; everything else belongs to the conversation's owner.
            if (message.Role != ConversationMessageRoleEnum.User || String.IsNullOrEmpty(message.UserId)) message.UserId = conversation.UserId;
            message.ConversationId = conversation.Id;
            message = await _Database.ConversationMessages.CreateAsync(message, countsAsUnread, token).ConfigureAwait(false);

            if (toolCalls != null && toolCalls.Count > 0)
            {
                foreach (ConversationToolCall call in toolCalls)
                {
                    call.TenantId = conversation.TenantId;
                    call.UserId = conversation.UserId;
                    call.ConversationId = conversation.Id;
                    call.MessageId = message.Id;
                }

                await _Database.ConversationToolCalls.CreateManyAsync(toolCalls, token).ConfigureAwait(false);
            }

            await PopulateAsync(conversation, new List<ConversationMessage> { message }, token).ConfigureAwait(false);
            Emit(conversation, "conversation.message", new { conversationId = conversation.Id, message });
            await EmitConversationAsync(conversation.Id, token).ConfigureAwait(false);
            return message;
        }

        /// <summary>
        /// Finish a message that was reserved earlier with <see cref="AppendMessageAsync"/> (for example the
        /// captain's reply, reserved when the turn starts so that confirm cards and work updates posted while the
        /// captain is still writing appear after it). Updates the content and kind, stores the tool calls, and
        /// emits <c>conversation.message</c> with the final message.
        /// </summary>
        /// <param name="conversation">Conversation that owns the message.</param>
        /// <param name="message">The reserved message with its final content.</param>
        /// <param name="countsAsUnread">True to count the finished message as unread now. Reserve the message with
        /// countsAsUnread false and pass true here, so a reply that arrives after the user looked away is unread.</param>
        /// <param name="toolCalls">Tool calls made while producing it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or message is null.</exception>
        public async Task<ConversationMessage> CompleteMessageAsync(Conversation conversation, ConversationMessage message, bool countsAsUnread, List<ConversationToolCall>? toolCalls = null, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (message == null) throw new ArgumentNullException(nameof(message));
            message = await _Database.ConversationMessages.UpdateAsync(message, token).ConfigureAwait(false);
            if (countsAsUnread) await _Database.Conversations.IncrementUnreadAsync(conversation.TenantId!, conversation.Id, token).ConfigureAwait(false);

            if (toolCalls != null && toolCalls.Count > 0)
            {
                foreach (ConversationToolCall call in toolCalls)
                {
                    call.TenantId = conversation.TenantId;
                    call.UserId = conversation.UserId;
                    call.ConversationId = conversation.Id;
                    call.MessageId = message.Id;
                }

                await _Database.ConversationToolCalls.CreateManyAsync(toolCalls, token).ConfigureAwait(false);
            }

            await PopulateAsync(conversation, new List<ConversationMessage> { message }, token).ConfigureAwait(false);
            Emit(conversation, "conversation.message", new { conversationId = conversation.Id, message });
            await EmitConversationAsync(conversation.Id, token).ConfigureAwait(false);
            return message;
        }

        /// <summary>
        /// Name a conversation after its first user message when it still has the default title.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="content">First user message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation (renamed when applicable).</returns>
        public async Task<Conversation> ApplyAutoTitleAsync(Conversation conversation, string content, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (!String.Equals(conversation.Title, DefaultTitle, StringComparison.Ordinal)) return conversation;
            string title = BuildAutoTitle(content, _AutoTitleLength);
            if (String.IsNullOrWhiteSpace(title)) return conversation;
            conversation.Title = title;
            return await _Database.Conversations.UpdateAsync(conversation, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Store a conversation summary on the conversation and post it as a Summary message.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="summary">Summary text.</param>
        /// <param name="captainId">Captain that wrote it, or null for a deterministic summary.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The Summary message.</returns>
        public async Task<ConversationMessage> SetSummaryAsync(Conversation conversation, string summary, string? captainId, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            Conversation? fresh = await _Database.Conversations.ReadByIdAsync(conversation.Id, token).ConfigureAwait(false) ?? conversation;
            fresh.SummaryText = summary;
            fresh.SummaryUtc = DateTime.UtcNow;
            await _Database.Conversations.UpdateAsync(fresh, token).ConfigureAwait(false);

            ConversationMessage message = new ConversationMessage();
            message.Role = captainId != null ? ConversationMessageRoleEnum.Assistant : ConversationMessageRoleEnum.System;
            message.Kind = ConversationMessageKindEnum.Summary;
            message.ContentText = summary;
            message.CaptainId = captainId;
            return await AppendMessageAsync(fresh, message, true, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Append the CliPermission card of a CLI permission request: store the message (unless a message with the
        /// card's id is already stored, so a retry with the same card does not add a second one), link the request to
        /// it (the request stores the message id), then announce the message with the request attached.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="card">Card message (Kind CliPermission).</param>
        /// <param name="request">The stored request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored card with the request attached.</returns>
        public async Task<ConversationMessage> AppendCliPermissionCardAsync(Conversation conversation, ConversationMessage card, CliPermissionRequest request, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (card == null) throw new ArgumentNullException(nameof(card));
            if (request == null) throw new ArgumentNullException(nameof(request));
            card.TenantId = conversation.TenantId;
            card.UserId = conversation.UserId;
            card.ConversationId = conversation.Id;
            // A retry after the message was stored but the link failed reuses the stored message instead of adding a
            // second card.
            ConversationMessage? existing = await _Database.ConversationMessages.ReadAsync(conversation.TenantId!, card.Id, token).ConfigureAwait(false);
            card = existing ?? await _Database.ConversationMessages.CreateAsync(card, true, token).ConfigureAwait(false);
            await _Database.CliPermissionRequests.UpdateMessageAsync(request.Id, card.Id, token).ConfigureAwait(false);
            request.MessageId = card.Id;
            // conversation.message goes only to the conversation owner's sessions, so the card says whether the owner can decide it.
            await PopulateAsync(conversation, new List<ConversationMessage> { card }, token, await OwnerContextAsync(conversation, token).ConfigureAwait(false)).ConfigureAwait(false);
            Emit(conversation, "conversation.message", new { conversationId = conversation.Id, message = card });
            await EmitConversationAsync(conversation.Id, token).ConfigureAwait(false);
            return card;
        }

        /// <summary>
        /// Announce the current state of one message again (conversation.message with nested data), for example after the CLI
        /// permission request of a card was decided.
        /// </summary>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="messageId">Message identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message, or null when the conversation or message no longer exists.</returns>
        public async Task<ConversationMessage?> RefreshMessageAsync(string conversationId, string messageId, CancellationToken token = default)
        {
            Conversation? conversation = await _Database.Conversations.ReadByIdAsync(conversationId, token).ConfigureAwait(false);
            if (conversation == null || String.IsNullOrEmpty(conversation.TenantId)) return null;
            ConversationMessage? message = await _Database.ConversationMessages.ReadAsync(conversation.TenantId!, messageId, token).ConfigureAwait(false);
            if (message == null) return null;
            await PopulateAsync(conversation, new List<ConversationMessage> { message }, token, await OwnerContextAsync(conversation, token).ConfigureAwait(false)).ConfigureAwait(false);
            Emit(conversation, "conversation.message", new { conversationId = conversation.Id, message });
            return message;
        }

        /// <summary>
        /// Create a proposal and, unless suppressed, the ActionProposal message that renders its confirm card.
        /// </summary>
        /// <param name="conversation">Conversation it belongs to, or null for a proposal that a mission or an unattended turn made.</param>
        /// <param name="proposal">Proposal; tenant, user, and conversation are filled in from the conversation.</param>
        /// <param name="postCard">Whether to post an ActionProposal message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored proposal.</returns>
        public async Task<Proposal> CreateProposalAsync(Conversation? conversation, Proposal proposal, bool postCard, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            if (conversation != null)
            {
                proposal.TenantId = conversation.TenantId;
                proposal.UserId = conversation.UserId;
                proposal.ConversationId = conversation.Id;
                if (proposal.Source == ProposalSourceEnum.Captain)
                {
                    proposal.EmployeeId ??= conversation.EmployeeId;
                    proposal.ExecutiveId ??= conversation.EmployeeId;
                }
            }

            string filed = proposal.Id;
            proposal = await _Database.Proposals.CreateAsync(proposal, token).ConfigureAwait(false);

            if (!String.Equals(proposal.Id, filed, StringComparison.Ordinal)) return proposal;
            if (postCard && conversation != null)
            {
                ConversationMessage card = new ConversationMessage();
                card.Role = ConversationMessageRoleEnum.System;
                card.Kind = ConversationMessageKindEnum.ActionProposal;
                card.ContentText = proposal.SummaryText;
                card.ProposalId = proposal.Id;
                card.CaptainId = conversation.CaptainId;
                card = await AppendMessageAsync(conversation, card, true, null, token).ConfigureAwait(false);
                proposal.MessageId = card.Id;
                proposal = await _Database.Proposals.UpdateAsync(proposal, token).ConfigureAwait(false);
            }

            AnnounceProposal(conversation, proposal);
            Action<Proposal>? created = OnProposalCreated;
            if (created != null)
            {
                try { created(proposal); }
                catch (Exception ex) { _Logging.Warn(_Header + "proposal created callback failed: " + ex.Message); }
            }

            return proposal;
        }

        /// <summary>
        /// Persist a proposal change and announce it (proposal.changed).
        /// </summary>
        /// <param name="conversation">Conversation, or null when the proposal has none.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored proposal.</returns>
        public async Task<Proposal> SaveProposalAsync(Conversation? conversation, Proposal proposal, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            proposal = await _Database.Proposals.UpdateAsync(proposal, token).ConfigureAwait(false);
            AnnounceProposal(conversation, proposal);
            return proposal;
        }

        /// <summary>
        /// Announce a proposal without saving it (after a compare-and-set transition).
        /// </summary>
        /// <param name="conversation">Conversation, or null when the proposal has none.</param>
        /// <param name="proposal">Proposal.</param>
        public void AnnounceProposal(Conversation? conversation, Proposal proposal)
        {
            if (proposal == null) return;
            Decorate(proposal);
            if (conversation != null) Emit(conversation, "proposal.changed", new { conversationId = conversation.Id, proposal });
            else if (!String.IsNullOrEmpty(proposal.TenantId) && !String.IsNullOrEmpty(proposal.UserId)) OnUserEvent?.Invoke(proposal.TenantId, proposal.UserId, "proposal.changed", new { conversationId = (string?)null, proposal });
        }

        /// <summary>
        /// Start tracking work in a conversation, or return the existing row.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="link">Work to track.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tracked work row.</returns>
        public async Task<TrackedWork> TrackWorkAsync(Conversation conversation, AskWorkLink link, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (link == null) throw new ArgumentNullException(nameof(link));
            TrackedWork work = new TrackedWork();
            work.TenantId = conversation.TenantId;
            work.UserId = conversation.UserId;
            work.ConversationId = conversation.Id;
            work.EmployeeId = conversation.EmployeeId;
            work.LineageId = (await _Database.Turns.ReadLatestWithLineageAsync(conversation.TenantId!, conversation.Id, token).ConfigureAwait(false))?.LineageId;
            work.EntityType = link.EntityType;
            work.EntityId = link.EntityId;
            work.Title = link.EntityType + " " + link.EntityId;
            work.LastChangeUtc = DateTime.UtcNow;
            work = await _Database.TrackedWork.CreateOrGetAsync(work, token).ConfigureAwait(false);
            if (!link.Reopens || work.State == TrackedWorkStateEnum.Active) return work;
            work.State = TrackedWorkStateEnum.Active;
            work.CompletedUtc = null;
            return await _Database.TrackedWork.UpdateAsync(work, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Find the row tracking an entity in a conversation, if any.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="link">Entity.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The row, or null.</returns>
        public async Task<TrackedWork?> FindTrackedWorkAsync(Conversation conversation, AskWorkLink link, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            if (link == null) throw new ArgumentNullException(nameof(link));
            List<TrackedWork> rows = await _Database.TrackedWork.EnumerateByConversationAsync(conversation.TenantId!, conversation.Id, token).ConfigureAwait(false);
            return rows.FirstOrDefault(w => w.EntityType == link.EntityType && String.Equals(w.EntityId, link.EntityId, StringComparison.Ordinal));
        }

        /// <summary>
        /// Read one tracked work item of one of the caller's conversations with a freshly built snapshot.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="workId">Tracked work identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The snapshot, or null when the conversation or item is not found or not owned.</returns>
        public async Task<TrackedWorkSnapshot?> GetWorkSnapshotAsync(AuthContext auth, string conversationId, string workId, CancellationToken token = default)
        {
            TrackedWork? work = await ReadWorkAsync(auth, conversationId, workId, token).ConfigureAwait(false);
            if (work == null) return null;
            return await _Snapshots.BuildAsync(work, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one page of the mission rows of one tracked work item of a caller's conversation (a voyage's missions, or the
        /// mission itself), paged in the database.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="workId">Tracked work identifier.</param>
        /// <param name="query">Paging and order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the conversation or item is not found or not owned.</returns>
        /// <exception cref="ArgumentException">Thrown when the tracked item has no mission rows.</exception>
        public async Task<EnumerationResult<TrackedWorkMissionSnapshot>?> EnumerateWorkMissionsAsync(AuthContext auth, string conversationId, string workId, EnumerationQuery query, CancellationToken token = default)
        {
            TrackedWork? work = await ReadWorkAsync(auth, conversationId, workId, token).ConfigureAwait(false);
            if (work == null) return null;
            return await _Snapshots.EnumerateMissionRowsAsync(work, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one page of the target rows of one tracked fleet action run of a caller's conversation, paged in the database.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="workId">Tracked work identifier.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the conversation or item is not found or not owned.</returns>
        /// <exception cref="ArgumentException">Thrown when the tracked item is not a fleet action run.</exception>
        public async Task<EnumerationResult<TrackedWorkTargetSnapshot>?> EnumerateWorkTargetsAsync(AuthContext auth, string conversationId, string workId, EnumerationQuery query, CancellationToken token = default)
        {
            TrackedWork? work = await ReadWorkAsync(auth, conversationId, workId, token).ConfigureAwait(false);
            if (work == null) return null;
            return await _Snapshots.EnumerateTargetRowsAsync(work, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Announce a work snapshot to the owner (conversation.work).
        /// </summary>
        /// <param name="work">Tracked work row.</param>
        /// <param name="snapshot">Snapshot.</param>
        public void AnnounceWork(TrackedWork work, TrackedWorkSnapshot snapshot)
        {
            if (work == null || snapshot == null) return;
            if (String.IsNullOrEmpty(work.TenantId) || String.IsNullOrEmpty(work.UserId)) return;
            work.Snapshot = snapshot;
            SendToReaders(work.TenantId!, work.UserId!, work.ConversationId, "conversation.work", new { conversationId = work.ConversationId, trackedWorkId = work.Id, snapshot, trackedWork = work });
        }

        /// <summary>
        /// Announce the current state of a conversation to its owner (conversation.changed).
        /// </summary>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task EmitConversationAsync(string conversationId, CancellationToken token = default)
        {
            Conversation? conversation = await _Database.Conversations.ReadByIdAsync(conversationId, token).ConfigureAwait(false);
            if (conversation == null) return;
            await DecorateAsync(conversation, token).ConfigureAwait(false);
            EmitChanged(conversation);
        }

        /// <summary>
        /// Announce a conversation as it is now (conversation.changed). The other people of a shared one get it without the
        /// folder its owner keeps it in.
        /// </summary>
        /// <param name="conversation">Conversation with its computed fields.</param>
        public void EmitChanged(Conversation conversation)
        {
            if (conversation == null || String.IsNullOrEmpty(conversation.TenantId) || String.IsNullOrEmpty(conversation.UserId)) return;
            Send(conversation.TenantId, conversation.UserId, "conversation.changed", new { conversationId = conversation.Id, conversation });
            if (!_Readers.TryGetValue(conversation.Id, out ConversationReaders? readers)) return;
            Conversation shown = conversation.ForReaders();
            foreach (string reader in readers.UserIds) Send(conversation.TenantId, reader, "conversation.changed", new { conversationId = shown.Id, conversation = shown });
        }

        /// <summary>
        /// Send an event to one person's sockets, and to nobody else's.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Person.</param>
        /// <param name="eventType">Event type.</param>
        /// <param name="payload">Payload.</param>
        internal void EmitToOwner(string tenantId, string userId, string eventType, object payload)
        {
            Send(tenantId, userId, eventType, payload);
        }

        /// <summary>
        /// Send an owner-scoped event for a conversation.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="eventType">Event type.</param>
        /// <param name="payload">Payload.</param>
        public void Emit(Conversation conversation, string eventType, object payload)
        {
            if (conversation == null || String.IsNullOrEmpty(conversation.TenantId) || String.IsNullOrEmpty(conversation.UserId)) return;
            SendToReaders(conversation.TenantId!, conversation.UserId!, conversation.Id, eventType, payload);
        }

        /// <summary>
        /// Leave the deadline out of a decided proposal.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        public void Decorate(Proposal proposal)
        {
            if (proposal == null) return;
            if (proposal.Status != ProposalStatusEnum.Pending) proposal.ExpiresUtc = null;
        }

        /// <summary>
        /// Build an automatic title from a message: the first line, trimmed to a word boundary.
        /// </summary>
        /// <param name="content">Message text.</param>
        /// <param name="maxLength">Maximum length (10-200).</param>
        /// <returns>The title; empty when the message is blank.</returns>
        public static string BuildAutoTitle(string? content, int maxLength)
        {
            if (String.IsNullOrWhiteSpace(content)) return String.Empty;
            int max = maxLength < 10 ? 10 : (maxLength > 200 ? 200 : maxLength);
            string line = content.Trim().Split('\n')[0].Trim();
            line = System.Text.RegularExpressions.Regex.Replace(line, "\\s+", " ");
            if (line.Length <= max) return line;
            string cut = line.Substring(0, max);
            int space = cut.LastIndexOf(' ');
            if (space >= max / 2) cut = cut.Substring(0, space);
            return cut.TrimEnd(' ', ',', '.', ';', ':') + "...";
        }

        #endregion

        #region Private-Methods

        internal static void RequireOwner(AuthContext auth)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrEmpty(auth.TenantId) || String.IsNullOrEmpty(auth.UserId))
                throw new UnauthorizedAccessException("Conversations require an authenticated user.");
        }

        // The conversation exists already, so one that lost its folder meanwhile starts outside folders instead of failing.
        private async Task<Conversation> FileNewAsync(AuthContext auth, Conversation conversation, ConversationFolder folder, CancellationToken token)
        {
            try
            {
                await _Database.ConversationFolders.MoveConversationsAsync(auth.TenantId!, auth.UserId!, new[] { conversation.Id }, folder.Id, null, token).ConfigureAwait(false);
                conversation.FolderId = folder.Id;
                EmitToOwner(auth.TenantId!, auth.UserId!, ConversationFolderService.ChangedEvent, new { employeeId = folder.EmployeeId });
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is ConversationFolderRefusedException)
            {
                _Logging.Info(_Header + "conversation " + conversation.Id + " starts outside folder " + folder.Id + ": " + ex.Message);
            }

            return conversation;
        }

        private async Task<Conversation?> ReadOwnedAsync(AuthContext auth, string conversationId, CancellationToken token)
        {
            RequireOwner(auth);
            if (String.IsNullOrWhiteSpace(conversationId)) return null;
            return await _Database.Conversations.ReadAsync(auth.TenantId!, auth.UserId!, conversationId, token).ConfigureAwait(false);
        }

        // The caller's own conversation, or one shared in an office the caller owns or is a member of.
        private async Task<Conversation?> ReadReadableAsync(AuthContext auth, string conversationId, CancellationToken token)
        {
            Conversation? conversation = await ReadOwnedAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation != null || String.IsNullOrWhiteSpace(conversationId)) return conversation;
            conversation = await _Database.Conversations.ReadByIdAsync(conversationId, token).ConfigureAwait(false);
            bool readable = conversation != null && String.Equals(conversation.TenantId, auth.TenantId, StringComparison.Ordinal)
                && await _Offices.CanReadSharedAsync(auth.UserId, conversation, token).ConfigureAwait(false);
            return readable ? conversation!.ForReaders() : null;
        }

        private async Task<string?> RequireVesselAsync(AuthContext auth, string vesselId, CancellationToken token)
        {
            string id = vesselId.Trim();
            if (id.Length == 0) return null;
            Vessel? vessel = auth.IsAdmin || auth.IsTenantAdmin
                ? await _Database.Vessels.ReadAsync(auth.TenantId!, id, token).ConfigureAwait(false)
                : await _Database.Vessels.ReadAsync(auth.TenantId!, auth.UserId!, id, token).ConfigureAwait(false);
            return vessel != null ? vessel.Id : throw new AskReferenceNotFoundException("Vessel not found: " + id);
        }

        private async Task<string?> RequireObjectiveAsync(AuthContext auth, string objectiveId, CancellationToken token)
        {
            string id = objectiveId.Trim();
            if (id.Length == 0) return null;
            // The objective service applies the same scope as GET /api/v1/objectives/{id}: an admin reads any tenant's.
            Objective? objective = await new ObjectiveService(_Database).ReadAsync(auth, id, token).ConfigureAwait(false);
            return objective != null ? objective.Id : throw new AskReferenceNotFoundException("Objective not found: " + id);
        }

        // The objective lists the conversations about it (AG-3.13); a person who may read but not change it still talks.
        private async Task LinkObjectiveAsync(AuthContext auth, Conversation conversation, CancellationToken token)
        {
            try
            {
                await new ObjectiveService(_Database).LinkConversationAsync(auth, conversation.ObjectiveId!, conversation.Id, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is KeyNotFoundException || ex is InvalidOperationException || ex is ArgumentException)
            {
                _Logging.Debug(_Header + "conversation " + conversation.Id + " not listed on objective " + conversation.ObjectiveId + ": " + ex.Message);
            }
        }

        private static List<SelectedPlaybook> ValidatePlaybooks(List<SelectedPlaybook>? playbooks, string? vesselId)
        {
            if (playbooks == null || playbooks.Count == 0) return new List<SelectedPlaybook>();
            if (vesselId == null) throw new ArgumentException("Playbooks are chosen for a conversation on a vessel. Name the vessel first.");
            if (playbooks.Count > CollectionLimits.MaxConfigItems) throw new ArgumentException("A conversation takes at most " + CollectionLimits.MaxConfigItems + " playbooks.");
            if (playbooks.Any(p => p == null || String.IsNullOrWhiteSpace(p.PlaybookId))) throw new ArgumentException("Each playbook needs its id.");
            return playbooks.GroupBy(p => p.PlaybookId.Trim(), StringComparer.Ordinal).Select(g => g.First()).ToList();
        }

        internal async Task<Employee?> RequireExecutiveAsync(AuthContext auth, string? employeeId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(employeeId)) return await _Offices.ReadBuiltInAsync(auth.TenantId, token).ConfigureAwait(false);
            // Any employee the caller can see (AG-3.13); only an executive's own rules decide who may talk to it.
            Employee? executive = await _Offices.ReadConversableAsync(auth, employeeId, token).ConfigureAwait(false);
            if (executive == null || !String.Equals(executive.TenantId, auth.TenantId, StringComparison.Ordinal)) throw new AskReferenceNotFoundException("Employee not found: " + employeeId);
            return executive;
        }

        // Who else hears about the conversation, kept in memory because streamed events are sent without waiting.
        private async Task RefreshReadersAsync(Conversation conversation, CancellationToken token)
        {
            if (conversation.Shared) _Readers[conversation.Id] = new ConversationReaders(conversation.EmployeeId, await _Offices.ReadersAsync(conversation, token).ConfigureAwait(false));
            else _Readers.TryRemove(conversation.Id, out _);
        }

        private void ForgetReaders(string employeeId)
        {
            foreach (KeyValuePair<string, ConversationReaders> entry in _Readers)
                if (String.Equals(entry.Value.EmployeeId, employeeId, StringComparison.Ordinal)) _Readers.TryRemove(entry.Key, out _);
        }

        private async Task<TrackedWork?> ReadWorkAsync(AuthContext auth, string conversationId, string workId, CancellationToken token)
        {
            Conversation? conversation = await ReadReadableAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null || String.IsNullOrWhiteSpace(workId)) return null;
            TrackedWork? work = await _Database.TrackedWork.ReadAsync(conversation.TenantId!, workId, token).ConfigureAwait(false);
            if (work == null || !String.Equals(work.ConversationId, conversation.Id, StringComparison.Ordinal)) return null;
            return work;
        }

        private async Task<string> RequireVisibleHarborIdAsync(AuthContext auth, string harborId, CancellationToken token)
        {
            // The Harbors a turn of this tenant can be routed to: the tenant's own, or a shared Harbor registered
            // without a tenant (the same candidates launch routing considers).
            string id = harborId.Trim();
            Armada.Core.Models.Harbor? harbor = await _Database.Harbors.ReadAsync(id, token).ConfigureAwait(false);
            bool visible = harbor != null
                && (String.IsNullOrEmpty(harbor.TenantId) || String.Equals(harbor.TenantId, auth.TenantId, StringComparison.Ordinal));
            if (!visible)
                throw new AskReferenceNotFoundException("Harbor not found: " + id + ". HarborId must name a Harbor registered in your tenant.");
            return harbor!.Id;
        }

        private static string? ValidateWorkingDirectory(string? workingDirectory)
        {
            if (String.IsNullOrWhiteSpace(workingDirectory)) return null;
            string trimmed = workingDirectory.Trim();
            if (trimmed.Length > Conversation.MaxWorkingDirectoryLength)
                throw new ArgumentException("WorkingDirectory must be at most " + Conversation.MaxWorkingDirectoryLength + " characters.");
            return trimmed;
        }

        // A captain that cannot hold a tool call for approval never answers a turn, so it is refused when it is chosen.
        private static void RequireApprovalGating(Captain captain)
        {
            if (!CaptainThreadMcpPlanner.SupportsApprovalGating(captain.Runtime)) throw new ArgumentException(ExecutiveCaptainReader.CannotHoldApprovalMessage(captain));
        }

        private async Task<Captain?> ReadVisibleCaptainAsync(AuthContext auth, string captainId, CancellationToken token)
        {
            // Same visibility as captain chat: a global admin any, a tenant admin any in their tenant, a user their own.
            if (auth.IsAdmin) return await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (auth.IsTenantAdmin) return await _Database.Captains.ReadAsync(auth.TenantId!, captainId, token).ConfigureAwait(false);
            return await _Database.Captains.ReadAsync(auth.TenantId!, auth.UserId!, captainId, token).ConfigureAwait(false);
        }

        private async Task DecorateAsync(Conversation conversation, CancellationToken token)
        {
            long active = await _Database.TrackedWork.CountByConversationAsync(conversation.TenantId!, conversation.Id, TrackedWorkStateEnum.Active, token).ConfigureAwait(false);
            await DecorateAsync(conversation, (int)active, token).ConfigureAwait(false);
        }

        private async Task DecorateAsync(Conversation conversation, int activeWork, CancellationToken token)
        {
            await RefreshReadersAsync(conversation, token).ConfigureAwait(false);
            if (conversation.Shared && conversation.UserId != null) conversation.UserName = await ReadNameAsync(conversation.UserId, token).ConfigureAwait(false);
            conversation.ActiveWorkCount = activeWork;
            conversation.ActiveTurnId = ActiveTurnResolver?.Invoke(conversation.Id);
            conversation.CliPermission = await ResolveCliPermissionAsync(conversation, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The CLI tool permission policy the conversation's next turn would run with (null when the conversation has no captain).
        /// </summary>
        private async Task<CliPermissionResolution?> ResolveCliPermissionAsync(Conversation conversation, CancellationToken token)
        {
            if (String.IsNullOrEmpty(conversation.CaptainId)) return null;
            try
            {
                Captain? captain = await _Database.Captains.ReadAsync(conversation.CaptainId!, token).ConfigureAwait(false);
                if (captain == null) return null;
                Employee? executive = String.IsNullOrEmpty(conversation.EmployeeId) ? null : await _Database.Employees.ReadAsync(conversation.EmployeeId, token).ConfigureAwait(false);
                return CliPermissionPolicyResolver.ResolveForAsk(_Settings, conversation, captain, SessionTokensAvailable, HarborCanPrompt(conversation, captain.Runtime), executive);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not resolve the CLI permission policy of conversation " + conversation.Id + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Set the caller's decision flags on a CLI permission request (false without a caller), the same way the
        /// request routes, the inbox, and the WebSocket events do.
        /// </summary>
        private void AnnotateCliPermission(AuthContext? caller, CliPermissionRequest request)
        {
            request.CanDecide = caller != null && request.Status == CliPermissionRequestStatusEnum.Pending
                && CliPermissionAccess.CanDecide(caller, request, _Settings.Permissions);
            request.CanRemember = request.CanDecide && caller != null && CliPermissionAccess.CanRemember(caller, request);
        }

        /// <summary>
        /// The conversation owner's identity (tenant, user, and admin flags from the user record), or null when the owner
        /// cannot be read.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The owner's context, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conversation"/> is null.</exception>
        public Task<AuthContext?> ReadOwnerContextAsync(Conversation conversation, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            return OwnerContextAsync(conversation, token);
        }

        private async Task<AuthContext?> OwnerContextAsync(Conversation conversation, CancellationToken token)
        {
            if (String.IsNullOrEmpty(conversation.TenantId) || String.IsNullOrEmpty(conversation.UserId)) return null;
            try
            {
                UserMaster? owner = await _Database.Users.ReadAsync(conversation.TenantId!, conversation.UserId!, token).ConfigureAwait(false);
                if (owner == null) return null;
                return AuthContext.Authenticated(conversation.TenantId!, conversation.UserId!, owner.IsAdmin, owner.IsTenantAdmin, "ConversationOwner");
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Debug(_Header + "could not read the owner of conversation " + conversation.Id + ": " + ex.Message);
                return null;
            }
        }

        private async Task PopulateAsync(Conversation conversation, List<ConversationMessage> messages, CancellationToken token, AuthContext? caller = null)
        {
            if (messages.Count == 0) return;
            Dictionary<string, int> callCounts = await _Database.ConversationToolCalls.CountByMessagesAsync(conversation.TenantId!, conversation.Id, messages.Select(m => m.Id).ToList(), token).ConfigureAwait(false);
            Dictionary<string, Proposal?> proposals = new Dictionary<string, Proposal?>(StringComparer.Ordinal);
            Dictionary<string, TrackedWork?> works = new Dictionary<string, TrackedWork?>(StringComparer.Ordinal);
            List<CliPermissionRequest>? cliRequests = null;
            await ChatSources.FillAsync(_Database, messages, token).ConfigureAwait(false);
            List<string> asked = messages.Where(m => m.Kind == ConversationMessageKindEnum.Question).Select(m => m.Id).ToList();
            Dictionary<string, ConversationQuestionSet>? questions = asked.Count == 0 ? null : await _Database.ConversationQuestions.ReadByMessagesAsync(conversation.TenantId!, asked, token).ConfigureAwait(false);

            await NameWritersAsync(conversation, messages, token).ConfigureAwait(false);
            foreach (ConversationMessage message in messages)
            {
                message.ToolCallCount = callCounts.TryGetValue(message.Id, out int callCount) ? callCount : 0;
                message.QuestionSet = questions?.GetValueOrDefault(message.Id);

                if (!String.IsNullOrEmpty(message.ProposalId))
                {
                    if (!proposals.TryGetValue(message.ProposalId!, out Proposal? proposal))
                    {
                        proposal = await _Database.Proposals.ReadAsync(conversation.TenantId!, message.ProposalId!, token).ConfigureAwait(false);
                        if (proposal != null) Decorate(proposal);
                        proposals[message.ProposalId!] = proposal;
                    }

                    message.Proposal = proposal;
                }

                if (message.Kind == ConversationMessageKindEnum.CliPermission)
                {
                    if (cliRequests == null)
                    {
                        cliRequests = await _Database.CliPermissionRequests.EnumerateAsync(new CliPermissionRequestQuery { TenantId = conversation.TenantId, ConversationId = conversation.Id, MaxResults = 1000 }, token).ConfigureAwait(false);
                    }

                    message.CliPermissionRequest = cliRequests.FirstOrDefault(r => String.Equals(r.MessageId, message.Id, StringComparison.Ordinal));
                    if (message.CliPermissionRequest != null) AnnotateCliPermission(caller, message.CliPermissionRequest);
                }

                if (!String.IsNullOrEmpty(message.TrackedWorkId))
                {
                    if (!works.TryGetValue(message.TrackedWorkId!, out TrackedWork? work))
                    {
                        work = await _Database.TrackedWork.ReadAsync(conversation.TenantId!, message.TrackedWorkId!, token).ConfigureAwait(false);
                        if (work != null) work.Snapshot = await TryBuildSnapshotAsync(work, token).ConfigureAwait(false);
                        works[message.TrackedWorkId!] = work;
                    }

                    message.TrackedWork = work;
                }
            }
        }

        // Several people write in a shared conversation, so each of their messages names who wrote it, also after the sharing ended.
        private async Task NameWritersAsync(Conversation conversation, List<ConversationMessage> messages, CancellationToken token)
        {
            Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ConversationMessage message in messages)
            {
                if (message.Role != ConversationMessageRoleEnum.User || String.IsNullOrEmpty(message.UserId)) continue;
                if (!conversation.Shared && String.Equals(message.UserId, conversation.UserId, StringComparison.Ordinal)) continue;
                if (!names.TryGetValue(message.UserId, out string? name)) names[message.UserId] = name = await ReadNameAsync(message.UserId, token).ConfigureAwait(false);
                message.UserName = name;
            }
        }

        private async Task<string> ReadNameAsync(string userId, CancellationToken token)
        {
            return PersonName.InRecords(await _Database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false), userId);
        }

        private async Task<TrackedWorkSnapshot?> TryBuildSnapshotAsync(TrackedWork work, CancellationToken token)
        {
            try
            {
                return await _Snapshots.BuildAsync(work, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "snapshot of " + work.EntityType + " " + work.EntityId + " failed: " + ex.Message);
                return null;
            }
        }

        private void SendToReaders(string tenantId, string userId, string conversationId, string eventType, object payload)
        {
            Send(tenantId, userId, eventType, payload);
            if (!_Readers.TryGetValue(conversationId, out ConversationReaders? readers)) return;
            foreach (string reader in readers.UserIds) Send(tenantId, reader, eventType, payload);
        }

        private void Send(string tenantId, string userId, string eventType, object payload)
        {
            Action<string, string, string, object>? sink = OnUserEvent;
            if (sink == null) return;
            try { sink(tenantId, userId, eventType, payload); }
            catch (Exception ex) { _Logging.Warn(_Header + "event " + eventType + " delivery failed: " + ex.Message); }
        }

        #endregion
    }
}
