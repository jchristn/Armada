namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Conversations with executives: messages, turns, actions, proposals and tracked work.
    /// </summary>
    public sealed class ConversationsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ConversationsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>enumerateConversations</c>: POST /api/v1/conversations/enumerate (pinned first, then most recent message).
        /// </summary>
        /// <param name="query">Query, or null for the first 50.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateConversations")]
        public Task<EnumerationResult<Conversation>?> EnumerateAsync(ConversationEnumerateQuery? query = null, CancellationToken token = default)
        {
            ConversationEnumerateQuery q = query ?? new ConversationEnumerateQuery();
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            body["MaxResults"] = q.Limit;
            if (q.Skip > 0) body["Skip"] = q.Skip;
            if (!String.IsNullOrEmpty(q.ContinuationToken)) body["ContinuationToken"] = q.ContinuationToken;
            if (!String.IsNullOrEmpty(q.Search)) body["Search"] = q.Search;
            body["IncludeArchived"] = q.IncludeArchived;
            if (!String.IsNullOrEmpty(q.EmployeeId)) body["EmployeeId"] = q.EmployeeId;
            if (!String.IsNullOrEmpty(q.VesselId)) body["VesselId"] = q.VesselId;
            if (!String.IsNullOrEmpty(q.ObjectiveId)) body["ObjectiveId"] = q.ObjectiveId;
            if (!String.IsNullOrEmpty(q.FolderId)) body["FolderId"] = q.FolderId;
            if (q.Unfiled) body["Unfiled"] = true;
            if (q.SharedWithMe) body["SharedWithMe"] = true;
            return _Transport.PostAsync<EnumerationResult<Conversation>>("/api/v1/conversations/enumerate", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>createConversation</c>: POST /api/v1/conversations.
        /// </summary>
        /// <param name="data">Optional executive, focus, title, sharing, captain, auto-approve, Harbor and folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createConversation")]
        public Task<Conversation?> CreateAsync(ConversationCreateRequest? data = null, CancellationToken token = default)
        {
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            if (data != null && !String.IsNullOrEmpty(data.Title)) body["Title"] = data.Title;
            if (data != null && !String.IsNullOrEmpty(data.CaptainId)) body["CaptainId"] = data.CaptainId;
            if (data != null && !String.IsNullOrEmpty(data.EmployeeId)) body["EmployeeId"] = data.EmployeeId;
            if (data != null && !String.IsNullOrEmpty(data.FolderId)) body["FolderId"] = data.FolderId;
            if (data != null && !String.IsNullOrEmpty(data.VesselId)) body["VesselId"] = data.VesselId;
            if (data != null && !String.IsNullOrEmpty(data.ObjectiveId)) body["ObjectiveId"] = data.ObjectiveId;
            if (data != null && data.Shared.HasValue) body["Shared"] = data.Shared.Value;
            if (data != null && !String.IsNullOrEmpty(data.HarborId)) body["HarborId"] = data.HarborId;
            if (data != null && !String.IsNullOrEmpty(data.WorkingDirectory)) body["WorkingDirectory"] = data.WorkingDirectory;
            return _Transport.PostAsync<Conversation>("/api/v1/conversations", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>getConversation</c>: GET /api/v1/conversations/{id}.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getConversation")]
        public Task<ConversationDetail?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ConversationDetail>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>updateConversation</c>: PUT /api/v1/conversations/{id}. Only set fields are sent; set <see cref="ConversationUpdateRequest.CaptainIdSpecified"/> with a null captain to clear it.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="data">Fields to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateConversation")]
        public Task<Conversation?> UpdateAsync(string id, ConversationUpdateRequest data, CancellationToken token = default)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            if (data.Title != null) body["Title"] = data.Title;
            if (data.CaptainId != null || data.CaptainIdSpecified) body["CaptainId"] = data.CaptainId;
            if (data.Pinned.HasValue) body["Pinned"] = data.Pinned.Value;
            if (data.Archived.HasValue) body["Archived"] = data.Archived.Value;
            if (data.HarborId != null) body["HarborId"] = data.HarborId;
            if (data.WorkingDirectory != null) body["WorkingDirectory"] = data.WorkingDirectory;
            if (data.VesselId != null) body["VesselId"] = data.VesselId;
            if (data.ObjectiveId != null) body["ObjectiveId"] = data.ObjectiveId;
            if (data.Shared.HasValue) body["Shared"] = data.Shared.Value;
            if (data.CliPermissionPolicy.HasValue || data.CliPermissionPolicySpecified) body["CliPermissionPolicy"] = data.CliPermissionPolicy?.ToString();
            return _Transport.PutAsync<Conversation>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>setConversationCommandPolicy</c>: PUT /api/v1/conversations/{id} with only the command policy of the
        /// captain's own tools. Bypass requires an admin.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation with the policy its next turn runs with.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setConversationCommandPolicy")]
        public Task<Conversation?> SetCommandPolicyAsync(string id, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            return UpdateAsync(id, new ConversationUpdateRequest { CliPermissionPolicy = policy, CliPermissionPolicySpecified = true }, token);
        }

        /// <summary>
        /// Dashboard <c>moveConversations</c>: POST /api/v1/conversations/move. Puts conversations in a folder, changes their
        /// order in it, or takes them out.
        /// </summary>
        /// <param name="conversationIds">Conversations, in the order they get.</param>
        /// <param name="folderId">Folder, or null to take them out of theirs.</param>
        /// <param name="beforeConversationId">Conversation in the folder to put them in front of; null for the top, empty for the end.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What moved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conversationIds"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("moveConversations")]
        public Task<ConversationMoveResult?> MoveAsync(List<string> conversationIds, string? folderId, string? beforeConversationId = null, CancellationToken token = default)
        {
            if (conversationIds == null) throw new ArgumentNullException(nameof(conversationIds));
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            body["ConversationIds"] = conversationIds;
            body["FolderId"] = folderId;
            if (beforeConversationId != null) body["BeforeConversationId"] = beforeConversationId;
            return _Transport.PostAsync<ConversationMoveResult>("/api/v1/conversations/move", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteConversation</c>: DELETE /api/v1/conversations/{id}.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteConversation")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/conversations/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteConversations</c>: POST /api/v1/conversations/delete/multiple. Owner-scoped: another user's or an
        /// unknown conversation is skipped with a reason.
        /// </summary>
        /// <param name="ids">Conversation ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The deleted ids and the skipped ids with reasons.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteConversations")]
        public Task<ConversationDeleteMultipleResult?> DeleteMultipleAsync(List<string> ids, CancellationToken token = default)
        {
            return _Transport.PostAsync<ConversationDeleteMultipleResult>("/api/v1/conversations/delete/multiple", new { Ids = ids }, null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateConversationMessages</c>: POST /api/v1/conversations/{id}/messages/enumerate (newest page when no sequence is given).
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="query">Paging, or null for the newest 30.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateConversationMessages")]
        public Task<ConversationMessagePage?> EnumerateMessagesAsync(string id, ConversationMessageEnumerateQuery? query = null, CancellationToken token = default)
        {
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            if (query != null && query.BeforeSequence.HasValue) body["BeforeSequence"] = query.BeforeSequence.Value;
            body["MaxResults"] = query?.MaxResults ?? ConversationMessageEnumerateQuery.DefaultMaxResults;
            if (!String.IsNullOrEmpty(query?.ContinuationToken)) body["ContinuationToken"] = query.ContinuationToken;
            return _Transport.PostAsync<ConversationMessagePage>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/messages/enumerate", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>sendConversationMessage</c>: POST /api/v1/conversations/{id}/messages (the captain turn runs in the background).
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="content">Message text.</param>
        /// <param name="showThinking">Stream thinking for this turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("sendConversationMessage")]
        public Task<ConversationSendMessageResult?> SendMessageAsync(string id, string content, bool showThinking = false, CancellationToken token = default)
        {
            return _Transport.PostAsync<ConversationSendMessageResult>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/messages", new ConversationSendMessageRequest { Content = content ?? "", ShowThinking = showThinking }, null, token);
        }

        /// <summary>
        /// Dashboard <c>answerConversationQuestions</c>: POST /api/v1/conversations/{id}/questions/{questionSetId}/answer. The
        /// answer becomes the person's message and starts the next turn. 409 when the questions no longer wait.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="questionSetId">Question set id.</param>
        /// <param name="answers">One answer for each question.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answered set, its message, and the turn or the place in the queue.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("answerConversationQuestions")]
        public Task<ConversationQuestionAnswerResponse?> AnswerQuestionsAsync(string id, string questionSetId, List<ConversationQuestionAnswer> answers, CancellationToken token = default)
        {
            return _Transport.PostAsync<ConversationQuestionAnswerResponse>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/questions/{ArmadaQueryString.Escape(questionSetId)}/answer", new ConversationQuestionAnswerRequest { Answers = answers }, null, token);
        }

        /// <summary>
        /// Dashboard <c>dismissConversationQuestions</c>: POST /api/v1/conversations/{id}/questions/{questionSetId}/dismiss.
        /// Closes the questions without an answer. 409 when they no longer wait.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="questionSetId">Question set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dismissed set.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("dismissConversationQuestions")]
        public Task<ConversationQuestionSet?> DismissQuestionsAsync(string id, string questionSetId, CancellationToken token = default)
        {
            return _Transport.PostAsync<ConversationQuestionSet>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/questions/{ArmadaQueryString.Escape(questionSetId)}/dismiss", new Dictionary<string, object?>(), null, token);
        }

        /// <summary>
        /// Dashboard <c>cancelTurn</c>: POST `/api/v1/conversations/${id}/cancel`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("cancelTurn")]
        public Task CancelTurnAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Post, $"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/cancel", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>reassignConversationCaptain</c>: POST `/api/v1/conversations/${id}/captain-reassign`. Moves the reply
        /// that has not started yet, and the conversation with it. 409 when no reply waits.
        /// </summary>
        /// <param name="id">Conversation id.</param>
        /// <param name="captainId">Captain id, or null for any free captain.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation with its new captain.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("reassignConversationCaptain")]
        public Task<Conversation?> ReassignCaptainAsync(string id, string? captainId, CancellationToken token = default)
        {
            // A dictionary keeps the null, which the server tells apart from a missing field.
            Dictionary<string, object?> body = new Dictionary<string, object?> { ["CaptainId"] = captainId };
            return _Transport.PostAsync<Conversation>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/captain-reassign", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>summarizeConversation</c>: POST `/api/v1/conversations/${id}/summarize`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("summarizeConversation")]
        public Task SummarizeAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Post, $"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/summarize", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>markConversationRead</c>: POST `/api/v1/conversations/${id}/read`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("markConversationRead")]
        public Task MarkReadAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Post, $"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/read", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>markConversationUnread</c>: POST `/api/v1/conversations/${id}/unread`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation, marked unread.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("markConversationUnread")]
        public Task<Conversation?> MarkUnreadAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<Conversation>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/unread", new { }, null, token);
        }

        /// <summary>
        /// Dashboard <c>runConversationAction</c>: POST `/api/v1/conversations/${id}/actions`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="toolName">toolName.</param>
        /// <param name="args">args.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("runConversationAction")]
        public Task<Proposal?> RunActionAsync(string id, string toolName, ArmadaRawJson args, CancellationToken token = default)
        {
            return _Transport.PostAsync<Proposal>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/actions", new { ToolName = toolName, Arguments = args }, ArmadaRequestOptions.WithTimeout(120000), token);
        }

        /// <summary>
        /// Dashboard <c>approveProposal</c>: POST `/api/v1/conversations/${id}/proposals/${encodeURIComponent(proposalId)}/approve`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="proposalId">proposalId.</param>
        /// <param name="reason">Why, for the executive to read, or null.</param>
        /// <param name="argumentsBasis">The proposal's ArgumentsBasis as it was shown, or null. A proposal that asks for something
        /// else by now is refused with the code ProposalChanged.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("approveProposal")]
        public Task<Proposal?> ApproveProposalAsync(string id, string proposalId, string? reason = null, string? argumentsBasis = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<Proposal>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/proposals/{ArmadaQueryString.Escape(proposalId)}/approve", new ProposalAnswerRequest { Reason = reason, ArgumentsBasis = argumentsBasis }, ArmadaRequestOptions.WithTimeout(120000), token);
        }

        /// <summary>
        /// Dashboard <c>denyProposal</c>: POST `/api/v1/conversations/${id}/proposals/${encodeURIComponent(proposalId)}/deny`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="proposalId">proposalId.</param>
        /// <param name="reason">Why, for the executive to read, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("denyProposal")]
        public Task<Proposal?> DenyProposalAsync(string id, string proposalId, string? reason = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<Proposal>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/proposals/{ArmadaQueryString.Escape(proposalId)}/deny", new { Reason = reason }, null, token);
        }

        /// <summary>
        /// Dashboard <c>getTrackedWork</c>: GET `/api/v1/conversations/${id}/work/${encodeURIComponent(workId)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="workId">workId.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getTrackedWork")]
        public Task<TrackedWorkSnapshot?> GetWorkSnapshotAsync(string id, string workId, CancellationToken token = default)
        {
            return _Transport.GetAsync<TrackedWorkSnapshot>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/work/{ArmadaQueryString.Escape(workId)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateTrackedWork</c>: POST `/api/v1/conversations/${id}/work/enumerate`. One page of the work the conversation
        /// tracks, newest first, each item with a counts-only snapshot. Query.Status filters by state.
        /// </summary>
        /// <param name="id">Conversation ID.</param>
        /// <param name="query">Paging, order, and state filter, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page with exact totals.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateTrackedWork")]
        public Task<EnumerationResult<TrackedWork>?> EnumerateWorkAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TrackedWork>>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/work/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateTrackedWorkMissions</c>: POST `/api/v1/conversations/${id}/work/${workId}/missions/enumerate`. One
        /// page of the mission rows of tracked work.
        /// </summary>
        /// <param name="id">Conversation ID.</param>
        /// <param name="workId">Tracked work ID.</param>
        /// <param name="query">Paging and order, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page with exact totals.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateTrackedWorkMissions")]
        public Task<EnumerationResult<TrackedWorkMissionSnapshot>?> EnumerateWorkMissionsAsync(string id, string workId, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TrackedWorkMissionSnapshot>>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/work/{ArmadaQueryString.Escape(workId)}/missions/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateTrackedWorkTargets</c>: POST `/api/v1/conversations/${id}/work/${workId}/targets/enumerate`. One page
        /// of the target rows of a tracked fleet action run.
        /// </summary>
        /// <param name="id">Conversation ID.</param>
        /// <param name="workId">Tracked work ID.</param>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page with exact totals.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateTrackedWorkTargets")]
        public Task<EnumerationResult<TrackedWorkTargetSnapshot>?> EnumerateWorkTargetsAsync(string id, string workId, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TrackedWorkTargetSnapshot>>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/work/{ArmadaQueryString.Escape(workId)}/targets/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateProposals</c>: POST `/api/v1/conversations/${id}/proposals/enumerate`. One page of the
        /// conversation's proposals, newest first. Query.Status filters by proposal status.
        /// </summary>
        /// <param name="id">Conversation ID.</param>
        /// <param name="query">Paging, order, and status filter, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page with exact totals.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateProposals")]
        public Task<EnumerationResult<Proposal>?> EnumerateProposalsAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Proposal>>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/proposals/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateConversationToolCalls</c>: POST `/api/v1/conversations/${id}/tool-calls/enumerate`. One
        /// page of the tool calls of one message (MessageId) or of the running turn so far (TurnId).
        /// </summary>
        /// <param name="id">Conversation ID.</param>
        /// <param name="query">The message or the turn, paging and order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page with exact totals.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="query"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateConversationToolCalls")]
        public Task<EnumerationResult<ConversationToolCall>?> EnumerateToolCallsAsync(string id, ConversationToolCallQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            return _Transport.PostAsync<EnumerationResult<ConversationToolCall>>($"/api/v1/conversations/{ArmadaQueryString.Escape(id)}/tool-calls/enumerate", query, null, token);
        }

        /// <summary>
        /// Dashboard <c>getConversationActions</c>: GET /api/v1/conversations/actions. Tolerates a bare array or a QuickActions/Actions/Objects wrapper.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getConversationActions")]
        public async Task<List<ConversationAction>> ListActionsAsync(CancellationToken token = default)
        {
            ConversationActionList? list = await _Transport.GetAsync<ConversationActionList>("/api/v1/conversations/actions", null, token).ConfigureAwait(false);
            return list?.Actions ?? new List<ConversationAction>();
        }

        #endregion
    }
}
