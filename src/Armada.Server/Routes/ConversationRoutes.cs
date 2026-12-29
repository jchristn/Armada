namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Ask;
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for conversations with executives (/api/v1/conversations/...) and direct captain chat
    /// (/api/v1/captains/{id}/chat). A person reads their own conversations and those shared in an office they belong to; any
    /// other conversation returns 404, and only the person who started one changes it.
    /// </summary>
    public class ConversationRoutes
    {
        #region Private-Members
        private readonly CaptainChatService _CaptainChat;
        private readonly ConversationService? _Conversations;
        private readonly AskTurnCoordinator? _Turns;
        private readonly AskActionService? _Actions;
        private readonly JsonSerializerOptions _JsonOptions;
        private static readonly JsonSerializerOptions _BodyJsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="captainChat">Direct captain chat.</param>
        /// <param name="jsonOptions">JSON options.</param>
        /// <param name="conversations">Conversation service; null disables the conversation routes.</param>
        /// <param name="turns">Turn coordinator; null disables the conversation routes.</param>
        /// <param name="actions">Action service; null disables the conversation routes.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public ConversationRoutes(CaptainChatService captainChat, JsonSerializerOptions jsonOptions, ConversationService? conversations = null, AskTurnCoordinator? turns = null, AskActionService? actions = null)
        {
            _CaptainChat = captainChat ?? throw new ArgumentNullException(nameof(captainChat));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
            _Conversations = conversations;
            _Turns = turns;
            _Actions = actions;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Request authenticator.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(
            Webserver app,
            Func<HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            app.Post("/api/v1/captains/{id}/chat", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;

                string id = req.Parameters["id"];
                CaptainChatRequest request = JsonSerializer.Deserialize<CaptainChatRequest>(req.Http.Request.DataAsString, _BodyJsonOptions) ?? new CaptainChatRequest();
                CaptainChatResponse response = await _CaptainChat.ChatAsync(id, request, ctx).ConfigureAwait(false);
                return response;
            },
            api => api
                .WithTag("Captains")
                .WithSummary("Chat with a captain")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Captain ID (cpt_ prefix)"))
                .WithDescription("Send a chat turn directly to a captain's configured model (Mux/Ollama endpoints) and return the reply plus per-turn timing and token metrics.")
                .WithRequestBody(OpenApiJson.BodyFor<CaptainChatRequest>("The message and prior conversation", true))
                .WithResponse(200, OpenApiJson.For<CaptainChatResponse>("The captain reply and metrics")));

            if (_Conversations != null && _Turns != null && _Actions != null) RegisterConversationRoutes(app, authenticate, authz, _Conversations, _Turns, _Actions);
        }

        #endregion

        #region Private-Methods

        private void RegisterConversationRoutes(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, ConversationService conversations, AskTurnCoordinator turns, AskActionService actions)
        {
            ConversationDeletion deletion = new ConversationDeletion(conversations, turns);
            app.Post("/api/v1/conversations/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ConversationEnumerateRequest request = Body<ConversationEnumerateRequest>(req) ?? new ConversationEnumerateRequest();
                try
                {
                    return await conversations.EnumerateConversationsAsync(ctx, request).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate conversations")
                .WithDescription("Returns the caller's conversations, pinned first, then by most recent activity. SharedWithMe returns the ones other people shared in the offices the caller owns or is a member of instead. EmployeeId, VesselId and ObjectiveId narrow the list. FolderId returns only the conversations directly in that folder, in the order of the folder; Unfiled returns only those outside folders; both together are 400, and a folder of another user is 404. Archived conversations are excluded unless IncludeArchived is true.")
                .WithRequestBody(OpenApiJson.BodyFor<ConversationEnumerateRequest>("Paging, search and filters", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Conversation>>("A page of conversations"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                RemovedRequestNames.EnsureNoAutoApprove(req.Http.Request.DataAsString, "AskThread.AutoApprove");
                ConversationCreateRequest request = Body<ConversationCreateRequest>(req) ?? new ConversationCreateRequest();
                try
                {
                    Conversation conversation = await conversations.CreateConversationAsync(ctx, request).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return conversation;
                }
                catch (ArgumentException ex) when (!(ex is PagingException))
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
                catch (ConversationFolderRefusedException ex)
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Create a conversation")
                .WithDescription("Creates a conversation with an executive: EmployeeId, or the built-in executive without one. Only the caller reads it unless Shared is true, which lets the owner and the members of the office read it and write in it too. VesselId and ObjectiveId say what it is about. FolderId starts it at the top of one of the caller's folders, with the executive of the folder. The title defaults to \"New conversation\" and is replaced by the first message. "
                    + "HarborId (a Harbor in the caller's tenant) runs every turn on that Harbor's machine; WorkingDirectory (at most 1024 characters, a leading ~ is that machine's home directory) is the folder the captain runs in. Returns 400 for an unknown executive, folder, vessel, objective, captain or Harbor, a folder of another executive, or a directory that is too long, and 409 for a full folder.")
                .WithRequestBody(OpenApiJson.BodyFor<ConversationCreateRequest>("Optional executive, focus, title, sharing, captain, Harbor and working directory", false))
                .WithResponse(201, OpenApiJson.For<Conversation>("The created conversation"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The folder is full")));

            // Before the route with an id, which would take it.
            app.Get("/api/v1/conversations/actions", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                return ConversationActionCatalog.All().Where(a => actions.HasTool(a.ToolName)).ToList();
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("List actions")
                .WithDescription("Returns the actions a conversation offers, each with its MCP tool and argument schema.")
                .WithResponse(200, OpenApiJson.For<List<ConversationAction>>("Actions")));

            app.Get("/api/v1/conversations/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ConversationDetail? detail = await conversations.GetConversationDetailAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (detail == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                return detail;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Read a conversation")
                .WithDescription("Returns the conversation with TrackedWorkCount, PendingProposalCount, PendingCliPermissionCount, and the running turn's progress (ActiveTurn, with ToolCallCount). The collections are paged: POST .../work/enumerate, .../proposals/enumerate, .../tool-calls/enumerate, and POST /api/v1/cli-permissions/requests/enumerate with conversationId.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithResponse(200, OpenApiJson.For<ConversationDetail>("The conversation detail"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/conversations/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                RemovedRequestNames.EnsureNoAutoApprove(req.Http.Request.DataAsString, "AskThread.AutoApprove");
                ConversationUpdateRequest request = ParseUpdate(req.Http.Request.DataAsString);
                try
                {
                    Conversation? conversation = await conversations.UpdateConversationAsync(ctx, req.Parameters["id"], request).ConfigureAwait(false);
                    if (conversation == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                    return conversation;
                }
                catch (ArgumentException ex)
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
                catch (UnauthorizedAccessException ex)
                {
                    return Error(req, 403, ApiResultEnum.Forbidden, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Update a conversation")
                .WithDescription("Updates title, sharing, vessel, objective, captain, auto-approve, pinned, archived, Harbor, working directory or command policy. Only the person who started the conversation may. Absent fields are unchanged; CaptainId null clears the captain, and CliPermissionPolicy null clears the policy, so that it is inherited. Bypass needs an admin (403). "
                    + "HarborId, WorkingDirectory, VesselId and ObjectiveId are unchanged when null or absent and cleared when empty; one that is unknown returns 400.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationUpdateRequest>("Fields to change", true))
                .WithResponse(200, OpenApiJson.For<Conversation>("The updated conversation"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Bypass requires an admin"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/conversations/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                bool deleted = await deletion.RemoveAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (!deleted) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                req.Http.Response.StatusCode = 204;
                return null;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Delete a conversation")
                .WithDescription("Deletes the conversation with its messages, tool calls, proposals, and tracked-work rows. The work itself is untouched.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post<DeleteMultipleRequest>("/api/v1/conversations/delete/multiple", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                DeleteMultipleRequest request = Body<DeleteMultipleRequest>(req) ?? new DeleteMultipleRequest();
                if (request.Ids == null || request.Ids.Count == 0)
                    return Error(req, 400, ApiResultEnum.BadRequest, "Ids is required and must not be empty");
                try
                {
                    CollectionLimits.RequireRequestItems(request.Ids, "Ids");
                }
                catch (CollectionLimitExceededException ex)
                {
                    return RouteErrorMapper.LimitExceeded(req, ex);
                }

                ConversationDeleteMultipleResult result = new ConversationDeleteMultipleResult();
                foreach (string id in request.Ids)
                {
                    if (String.IsNullOrWhiteSpace(id))
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id ?? "", "Empty ID"));
                        continue;
                    }

                    bool deleted = await deletion.RemoveAsync(ctx, id).ConfigureAwait(false);
                    if (!deleted)
                    {
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Not found"));
                        continue;
                    }

                    result.Deleted++;
                    result.DeletedIds.Add(id);
                }

                result.ResolveStatus();
                return result;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Delete multiple conversations")
                .WithDescription("Deletes up to 1000 of the caller's conversations in one call (more is 400 CollectionLimitExceeded), cancelling any running turn first. Conversations of another user, or unknown IDs, are skipped with a reason. Returns the deleted IDs and the skipped IDs with their reasons, both bounded by the request. The work a conversation started is untouched.")
                .WithRequestBody(OpenApiJson.BodyFor<DeleteMultipleRequest>("List of conversation IDs to delete"))
                .WithResponse(200, OpenApiJson.For<ConversationDeleteMultipleResult>("Delete result with deleted and skipped IDs"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post("/api/v1/conversations/{id}/messages/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ConversationMessageEnumerateRequest request = Body<ConversationMessageEnumerateRequest>(req) ?? new ConversationMessageEnumerateRequest();
                ConversationMessagePage? page = await conversations.EnumerateMessagesAsync(ctx, req.Parameters["id"], request).ConfigureAwait(false);
                if (page == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                return page;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate conversation messages")
                .WithDescription("Returns the newest page of messages (or the page before BeforeSequence; MaxResults 1 to 200, default 50), oldest first within the page, each with ToolCallCount, Proposal, and TrackedWork (a counts-only snapshot). Tool calls are paged with POST .../tool-calls/enumerate.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationMessageEnumerateRequest>("Paging", false))
                .WithResponse(200, OpenApiJson.For<ConversationMessagePage>("A page of messages"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/messages", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ConversationMessageSendRequest request = Body<ConversationMessageSendRequest>(req) ?? new ConversationMessageSendRequest();
                AskTurnStart start = await turns.SendMessageAsync(ctx, req.Parameters["id"], request).ConfigureAwait(false);
                if (start.StatusCode != 202) return Error(req, start.StatusCode, ToResult(start.StatusCode), start.Message ?? "Request failed");
                req.Http.Response.StatusCode = 202;
                return start.Response;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Send a message")
                .WithDescription("Persists the user message and starts a turn that answers it in the background (202). While a turn runs the message waits: turnId is null, queuePosition is its place, and the next turn answers everything that waits. The detail of the conversation lists the waiting messages in queue, and employee.inbox.changed reports each change with the reason a turn cannot start. Streaming arrives as conversation.* and turn.changed WebSocket events. 403 when the caller is no longer a member of the office. 409 when the executive is retired or 50 messages wait already.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationMessageSendRequest>("Message", true))
                .WithResponse(202, OpenApiJson.For<ConversationMessageSendResponse>("Message id, and the turn id or the place in the queue")));

            app.Post("/api/v1/conversations/{id}/cancel", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                int status = await turns.CancelAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (status == 404) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                if (status == 409) return Error(req, 409, ApiResultEnum.Conflict, "No turn is running in this conversation");
                return new TurnCancelResult { Cancelled = true };
            },
            api => api
                .WithResponse(200, OpenApiJson.For<TurnCancelResult>("The turn was told to stop"))
                .WithTag("Conversations")
                .WithSummary("Stop the running turn")
                .WithDescription("Stops the captain turn running in the conversation. 409 when no turn is running.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Conflicts with the current state")));

            app.Post("/api/v1/conversations/{id}/captain-reassign", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                string body = req.Http.Request.DataAsString;
                ConversationCaptainReassignRequest? request = Body<ConversationCaptainReassignRequest>(req);
                if (request == null || !HasField(body, "CaptainId")) return Error(req, 400, ApiResultEnum.BadRequest, "CaptainId is required; null means any free captain");
                try
                {
                    AskCaptainReassignment moved = await turns.ReassignCaptainAsync(ctx, req.Parameters["id"], request.CaptainId).ConfigureAwait(false);
                    if (moved.StatusCode != 200) return Error(req, moved.StatusCode, ToResult(moved.StatusCode), moved.Message ?? "Request failed");
                    return moved.Conversation!;
                }
                catch (ArgumentException ex)
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Move a waiting reply to another captain")
                .WithDescription("Moves the reply that has not started, because its captain is busy or unavailable, to another captain, and tries to start it at once. The message, the turn and its place in the queue stay. The conversation gets the same captain, so the messages behind it and later ones follow. CaptainId is required; null means any free captain that the executive's routing allows. A busy captain may be named, and the reply then waits for it. Only the person who started the conversation may (404 for anybody else). 400 for a captain that is unknown, inactive or cannot hold approvals. 409 when no reply waits, because it already started or ended; nothing is changed then.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationCaptainReassignRequest>("The captain, or null for any free one", true))
                .WithResponse(200, OpenApiJson.For<Conversation>("The conversation with its new captain"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The reply already started or ended")));

            app.Post("/api/v1/conversations/{id}/summarize", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                AskTurnStart start = await turns.SummarizeAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (start.StatusCode != 202) return Error(req, start.StatusCode, ToResult(start.StatusCode), start.Message ?? "Request failed");
                req.Http.Response.StatusCode = 202;
                return start.Response;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Summarize a conversation")
                .WithDescription("Writes a summary in the background (202): by the captain when the conversation has one, otherwise deterministically. Posts a Summary message and sets SummaryText.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithResponse(202, OpenApiJson.For<ConversationMessageSendResponse>("Summary started")));

            app.Post("/api/v1/conversations/{id}/read", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                Conversation? conversation = await conversations.MarkReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (conversation == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                return conversation;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Mark a conversation read")
                .WithDescription("Resets UnreadCount to 0 and returns the conversation.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithResponse(200, OpenApiJson.For<Conversation>("The conversation"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/unread", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                Conversation? conversation = await conversations.MarkUnreadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                if (conversation == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                return conversation;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Mark a conversation unread")
                .WithDescription("Sets UnreadCount to 1 when it is 0 (a non-zero count is kept) and returns the conversation.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithResponse(200, OpenApiJson.For<Conversation>("The conversation"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/actions", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ConversationActionRequest? request;
                try { request = Body<ConversationActionRequest>(req); }
                catch (JsonException ex) { return Error(req, 400, ApiResultEnum.BadRequest, "Invalid body: " + ex.Message); }
                AskProposalDecision decision;
                try { decision = await actions.SubmitQuickActionAsync(ctx, req.Parameters["id"], request).ConfigureAwait(false); }
                catch (CollectionLimitExceededException ex) { return RouteErrorMapper.LimitExceeded(req, ex); }
                if (decision.StatusCode != 200) return Refused(req, decision);
                return decision.Proposal;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Run an action")
                .WithDescription("Runs an MCP tool (same names and argument shapes as MCP) as an already-approved QuickAction proposal and returns the executed proposal. A tool call that runs or stores a command on a host takes a fresh elevation first (403 ElevationRequired), and is refused through the remote-access Proxy or for a held account, before anything is recorded.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationActionRequest>("Tool name and arguments", true))
                .WithResponse(200, OpenApiJson.For<Proposal>("The executed proposal"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired or AccountHeld")));

            app.Post("/api/v1/conversations/{id}/proposals/{pid}/approve", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ProposalAnswerRequest? answer = Body<ProposalAnswerRequest>(req);
                AskProposalDecision decision = await actions.Decisions.ApproveAsync(ctx, req.Parameters["id"], req.Parameters["pid"], answer?.Reason, answer?.ArgumentsBasis).ConfigureAwait(false);
                if (decision.StatusCode != 200) return Refused(req, decision);
                return decision.Proposal;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Approve a proposal")
                .WithDescription("Approves this one act and runs it as the caller, through the same check as a direct call, then returns the proposal (Executed or Failed). The caller must be one of its approvers: the executive's owner, an approver of its office, a tenant admin, or the person whose request raised it, and must hold the role the act needs. 404 for anybody else. 409 when it was answered, has lapsed, or is stale (code Stale) because the branch, run or employee it was based on has changed. ArgumentsBasis, when sent, is the proposal's ArgumentsBasis as the client showed it: when the proposal asks for something else by now, the answer is 409 with the code ProposalChanged, nothing runs, and the proposal still waits. 403 with a code when the act takes more than the caller's session holds: an act that runs or stores a command on a host, or chooses where a secret goes, answers ElevationRequired without a fresh elevation and stays pending, so the client asks for the password and approves again.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("pid", "Proposal ID (aap_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ProposalAnswerRequest>("Optional reason and the basis that was read", false))
                .WithResponse(200, OpenApiJson.For<Proposal>("The decided proposal"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired or AccountHeld")));

            app.Post("/api/v1/conversations/{id}/proposals/{pid}/deny", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ProposalAnswerRequest? answer = Body<ProposalAnswerRequest>(req);
                AskProposalDecision decision = await actions.Decisions.DenyAsync(ctx, req.Parameters["id"], req.Parameters["pid"], answer?.Reason).ConfigureAwait(false);
                if (decision.StatusCode != 200) return Refused(req, decision);
                return decision.Proposal;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Deny a proposal")
                .WithDescription("Denies the proposal; it never runs. Reason goes back to the executive. 409 when it is no longer pending.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("pid", "Proposal ID (aap_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ProposalAnswerRequest>("Optional reason", false))
                .WithResponse(200, OpenApiJson.For<Proposal>("The denied proposal")));

            app.Get("/api/v1/conversations/{id}/work/{workId}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                TrackedWorkSnapshot? snapshot = await conversations.GetWorkSnapshotAsync(ctx, req.Parameters["id"], req.Parameters["workId"]).ConfigureAwait(false);
                if (snapshot == null) return Error(req, 404, ApiResultEnum.NotFound, "Tracked work not found");
                return snapshot;
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Read a work snapshot")
                .WithDescription("Builds the current snapshot (work card data: status and counts, with MissionCount and TargetCount) of one tracked item of the conversation. Its rows are paged with POST .../work/{workId}/missions/enumerate and .../targets/enumerate.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("workId", "Tracked work ID (atw_ prefix)"))
                .WithResponse(200, OpenApiJson.For<TrackedWorkSnapshot>("The snapshot"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/work/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _BodyJsonOptions);
                try
                {
                    EnumerationResult<TrackedWork>? page = await conversations.EnumerateTrackedWorkAsync(ctx, req.Parameters["id"], query).ConfigureAwait(false);
                    if (page == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                    return page;
                }
                catch (ArgumentException ex) when (!(ex is PagingException))
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate a conversation's tracked work")
                .WithDescription("One page of the work the conversation tracks, paged in the database: newest first (CreatedDescending, the default) or oldest first, id as the tie-break. Each item carries a counts-only snapshot. Status filters by state (Active, Succeeded, Failed, Cancelled). Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order, status).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging, order, and state filter", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<TrackedWork>>("One page of tracked work"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/work/{workId}/missions/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _BodyJsonOptions);
                try
                {
                    EnumerationResult<TrackedWorkMissionSnapshot>? page = await conversations.EnumerateWorkMissionsAsync(ctx, req.Parameters["id"], req.Parameters["workId"], query).ConfigureAwait(false);
                    if (page == null) return Error(req, 404, ApiResultEnum.NotFound, "Tracked work not found");
                    return page;
                }
                catch (ArgumentException ex) when (!(ex is PagingException))
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate a tracked work item's missions")
                .WithDescription("One page of the mission rows of tracked work (a voyage's missions, or the one mission of mission work), paged in the database: newest first (CreatedDescending, the default) or creation order (CreatedAscending). A fleet action run has targets instead (400 here). Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("workId", "Tracked work ID (atw_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and order", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<TrackedWorkMissionSnapshot>>("One page of mission rows"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/work/{workId}/targets/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _BodyJsonOptions);
                try
                {
                    EnumerationResult<TrackedWorkTargetSnapshot>? page = await conversations.EnumerateWorkTargetsAsync(ctx, req.Parameters["id"], req.Parameters["workId"], query).ConfigureAwait(false);
                    if (page == null) return Error(req, 404, ApiResultEnum.NotFound, "Tracked work not found");
                    return page;
                }
                catch (ArgumentException ex) when (!(ex is PagingException))
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate a tracked fleet action run's targets")
                .WithDescription("One page of the target rows of a tracked fleet action run (one per vessel, by vessel name then id), paged in the database. Other work types are 400. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("workId", "Tracked work ID (atw_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<TrackedWorkTargetSnapshot>>("One page of target rows"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/proposals/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _BodyJsonOptions);
                try
                {
                    EnumerationResult<Proposal>? page = await conversations.EnumerateProposalsAsync(ctx, req.Parameters["id"], query).ConfigureAwait(false);
                    if (page == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation not found");
                    await actions.Decisions.NameApproversAsync(page.Objects).ConfigureAwait(false);
                    return page;
                }
                catch (ArgumentException ex) when (!(ex is PagingException))
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate a conversation's proposals")
                .WithDescription("One page of the conversation's action proposals, a pending one with the people who may approve it (Approvers), paged in the database: newest first (CreatedDescending, the default) or oldest first, id as the tie-break. Status filters by proposal status (for example Pending). Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order, status).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging, order, and status filter", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Proposal>>("One page of proposals"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/conversations/{id}/tool-calls/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                ConversationToolCallQuery query = Body<ConversationToolCallQuery>(req) ?? new ConversationToolCallQuery();
                query.ApplyToolCallQuerystring(key => QueryValueReader.Read(req.Query, key));
                try
                {
                    EnumerationResult<ConversationToolCall>? page = await conversations.EnumerateToolCallsAsync(ctx, req.Parameters["id"], query).ConfigureAwait(false);
                    if (page == null) return Error(req, 404, ApiResultEnum.NotFound, "Conversation or message not found");
                    return page;
                }
                catch (ArgumentException ex) when (!(ex is PagingException))
                {
                    return Error(req, 400, ApiResultEnum.BadRequest, UserFacingExceptionMessage.For(ex));
                }
            },
            api => api
                .WithTag("Conversations")
                .WithSummary("Enumerate tool calls")
                .WithDescription("One page of the tool calls the captain made: while writing one message (MessageId), or in the running turn so far (TurnId; they are stored with the reply when the turn ends, and a turn that is not running returns an empty page). Name one of the two. Newest first (CreatedDescending, the default) or the order they were made in (CreatedAscending), id as the tie-break. Paging comes from the JSON body or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken, order).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationToolCallQuery>("The message or the turn, paging and order", true))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ConversationToolCall>>("One page of tool calls"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private static ApiErrorResponse? Deny(ApiRequest req, AuthContext ctx, IAuthorizationService authz)
        {
            if (authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return null;
            req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
            return new ApiErrorResponse
            {
                Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
            };
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum result, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = result, Message = message };
        }

        private static ApiErrorResponse Refused(ApiRequest req, AskProposalDecision decision)
        {
            string message = decision.Message ?? "Request failed";
            if (decision.Code != null) return ActRefusalResponse.For(req.Http, new ActRefusal(decision.Code, message), decision.StatusCode);
            return Error(req, decision.StatusCode, ToResult(decision.StatusCode), message);
        }

        private static ApiResultEnum ToResult(int status)
        {
            if (status == 401) return ApiResultEnum.NotAuthorized;
            if (status == 403) return ApiResultEnum.Forbidden;
            if (status == 404) return ApiResultEnum.NotFound;
            if (status == 409) return ApiResultEnum.Conflict;
            if (status >= 500) return ApiResultEnum.InternalError;
            return ApiResultEnum.BadRequest;
        }

        private static T? Body<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            return JsonSerializer.Deserialize<T>(body, _BodyJsonOptions);
        }

        private static ConversationUpdateRequest ParseUpdate(string? body)
        {
            if (String.IsNullOrWhiteSpace(body)) return new ConversationUpdateRequest();
            ConversationUpdateRequest request = JsonSerializer.Deserialize<ConversationUpdateRequest>(body, _BodyJsonOptions) ?? new ConversationUpdateRequest();

            // An explicit null clears the captain or the policy. An absent field keeps it.
            request.CaptainIdSpecified = HasField(body, "CaptainId");
            request.CliPermissionPolicySpecified = HasField(body, "CliPermissionPolicy");
            return request;
        }

        private static bool HasField(string body, string name)
        {
            return JsonNode.Parse(body) is JsonObject obj && obj.Any(kvp => String.Equals(kvp.Key, name, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
