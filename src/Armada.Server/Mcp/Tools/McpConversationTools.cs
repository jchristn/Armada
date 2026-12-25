namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;

    /// <summary>
    /// MCP tools for conversations with executives, matching the REST <c>/api/v1/conversations</c> routes: create, read,
    /// change and delete a conversation; send a message (optionally waiting for the reply); cancel or summarize a turn; mark
    /// read; run an action; approve or deny a proposal. The enumerate tool lists conversations, messages, tool calls and
    /// proposals. Every tool acts as the caller, who reads their own conversations and those shared in their offices.
    /// </summary>
    public static class McpConversationTools
    {
        #region Private-Members

        internal const string UnavailableMessage = "Conversations are not available on this MCP server; use the Admiral's HTTP MCP endpoint.";
        private const int _MaxWaitSeconds = 600;

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Registers the conversation tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="conversations">Conversation service, or null when only the names of the tools are read.</param>
        /// <param name="turns">Turn coordinator (sending, cancelling, summarizing), or null.</param>
        /// <param name="actions">Action service (actions and proposals), or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="register"/> is null.</exception>
        public static void Register(RegisterToolDelegate register, ConversationService? conversations, AskTurnCoordinator? turns, AskActionService? actions)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            if (conversations == null || turns == null || actions == null)
            {
                // The tool catalog reads the names only; without the services each tool answers Unavailable.
                RegisterToolDelegate outer = register;
                register = (name, description, inputSchema, handler) => outer(name, description, inputSchema,
                    _ => Task.FromResult<object>(McpToolError.Unavailable(UnavailableMessage)));
            }

            RegisterTools(register, conversations!, turns!, actions!);
        }

        #endregion

        #region Private-Methods

        private static void RegisterTools(RegisterToolDelegate register, ConversationService conversations, AskTurnCoordinator turns, AskActionService actions)
        {

            object conversationId = new { type = "string", description = "Conversation ID (ath_ prefix)" };

            register(
                "get_conversation",
                "Get one conversation with its executive, vessel and objective, whether its office may read it, counts of its tracked work, pending proposals and pending CLI permission requests, and the running turn's progress (with its tool call count). Read its messages, tool calls and proposals with enumerate (conversation_messages, conversation_tool_calls, proposals), and the work it started with enumerate lineages and get_lineage.",
                new { type = "object", properties = new { conversationId }, required = new[] { "conversationId" } },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    ConversationDetail? detail = await conversations.GetConversationDetailAsync(McpToolHelpers.ResolveCallerContext(), a.ConversationId).ConfigureAwait(false);
                    return detail == null ? (object)McpToolError.NotFound("conversation not found") : detail;
                });

            register(
                "create_conversation",
                "Start a conversation with an executive: the built-in one, or the one employeeId names (enumerate executives lists them). Only you read it unless shared is true. Optionally say what it is about (vesselId, objectiveId), give it a title, choose the captain that answers, and choose where its turns run (harborId, workingDirectory).",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = new { type = "string", description = "Executive (emp_ prefix) to talk to (optional; the built-in executive otherwise)" },
                        vesselId = new { type = "string", description = "Vessel the conversation is about (optional)" },
                        objectiveId = new { type = "string", description = "Objective the conversation is focused on (optional)" },
                        shared = new { type = "boolean", description = "Let the executive's owner and the members of its office read the conversation (default false)" },
                        title = new { type = "string", description = "Conversation title (optional; Armada names it from the first message otherwise)" },
                        captainId = new { type = "string", description = "Captain that answers (optional; a message without a captain gets no reply)" },
                        harborId = new { type = "string", description = "Harbor (hbr_ prefix) in your tenant that runs every turn, so the captain works on that Harbor's machine (optional; turns run on the Armada server otherwise, and fail while the Harbor is not connected)" },
                        workingDirectory = new { type = "string", description = "Folder the captain runs in, on the machine that runs the turn; a leading ~ is that machine's home directory, at most 1024 characters (optional; a temporary scratch folder otherwise)" }
                    }
                },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    try
                    {
                        ConversationCreateRequest request = new ConversationCreateRequest { EmployeeId = a.EmployeeId, VesselId = a.VesselId, ObjectiveId = a.ObjectiveId, Shared = a.Shared, Title = a.Title, CaptainId = a.CaptainId, HarborId = a.HarborId, WorkingDirectory = a.WorkingDirectory };
                        return (object)await conversations.CreateConversationAsync(McpToolHelpers.ResolveCallerContext(), request).ConfigureAwait(false);
                    }
                    catch (ArgumentException ex) when (!(ex is PagingException))
                    {
                        return (object)FromArgumentException(ex);
                    }
                });

            register(
                "update_conversation",
                "Rename, pin or unpin, archive or unarchive one of your conversations, share it with its office or stop sharing it, change its captain (or clearCaptain), vessel, objective or command policy, or change where its turns run. An empty string clears vesselId, objectiveId, harborId or workingDirectory. Only supplied fields change.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        conversationId,
                        title = new { type = "string", description = "New title" },
                        captainId = new { type = "string", description = "Captain that answers from now on" },
                        clearCaptain = new { type = "boolean", description = "True to take the captain away" },
                        cliPermissionPolicy = new { type = "string", description = "Command policy of the captain's own tools: " + McpToolHelpers.EnumNames<CliPermissionPolicyEnum>() + ", or an empty string to inherit one. Bypass needs an admin" },
                        shared = new { type = "boolean", description = "Whether the executive's owner and the members of its office may read the conversation" },
                        vesselId = new { type = "string", description = "Vessel the conversation is about" },
                        objectiveId = new { type = "string", description = "Objective the conversation is focused on" },
                        pinned = new { type = "boolean", description = "Pin or unpin" },
                        archived = new { type = "boolean", description = "Archive or unarchive" },
                        harborId = new { type = "string", description = "Harbor (hbr_ prefix) in your tenant that runs every turn from now on; an empty string clears it (turns run on the Armada server)" },
                        workingDirectory = new { type = "string", description = "Folder the captain runs in, on the machine that runs the turn (~ is that machine's home directory, at most 1024 characters); an empty string clears it (a temporary scratch folder)" }
                    },
                    required = new[] { "conversationId" }
                },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    ConversationUpdateRequest request = new ConversationUpdateRequest
                    {
                        Title = a.Title,
                        Shared = a.Shared,
                        VesselId = a.VesselId,
                        ObjectiveId = a.ObjectiveId,
                        Pinned = a.Pinned,
                        Archived = a.Archived,
                        HarborId = a.HarborId,
                        WorkingDirectory = a.WorkingDirectory
                    };
                    if (a.CliPermissionPolicy != null)
                    {
                        request.CliPermissionPolicySpecified = true;
                        if (a.CliPermissionPolicy.Length > 0)
                        {
                            if (!Enum.TryParse(a.CliPermissionPolicy, true, out CliPermissionPolicyEnum policy) || !Enum.IsDefined(policy)) return (object)McpToolError.InvalidArgument("cliPermissionPolicy must be one of " + McpToolHelpers.EnumNames<CliPermissionPolicyEnum>() + ".");
                            request.CliPermissionPolicy = policy;
                        }
                    }

                    if (a.ClearCaptain == true)
                    {
                        request.CaptainId = null;
                        request.CaptainIdSpecified = true;
                    }
                    else if (a.CaptainId != null)
                    {
                        request.CaptainId = a.CaptainId;
                        request.CaptainIdSpecified = true;
                    }

                    try
                    {
                        Conversation? conversation = await conversations.UpdateConversationAsync(McpToolHelpers.ResolveCallerContext(), a.ConversationId, request).ConfigureAwait(false);
                        return conversation == null ? (object)McpToolError.NotFound("conversation not found") : conversation;
                    }
                    catch (ArgumentException ex) when (!(ex is PagingException))
                    {
                        return (object)FromArgumentException(ex);
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        return (object)McpToolError.Forbidden(ex.Message);
                    }
                });

            register(
                "delete_conversation",
                "Permanently delete a conversation and its messages, cancelling its turn if one is running. This cannot be undone.",
                new { type = "object", properties = new { conversationId }, required = new[] { "conversationId" } },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    bool deleted = await DeleteAsync(conversations, turns, a.ConversationId).ConfigureAwait(false);
                    return deleted ? (object)new { status = "Deleted", conversationId = a.ConversationId } : McpToolError.NotFound("conversation not found");
                });

            register(
                "send_conversation_message",
                "Send a message in a conversation; its captain answers in the background. Set waitSeconds (up to 600) to wait for the reply and get the latest messages back; otherwise read the reply later with enumerate conversation_messages. While a turn runs the message waits in the queue: turnId is null, queuePosition is its place, and the next turn answers everything that waits.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        conversationId,
                        content = new { type = "string", description = "Message text" },
                        showThinking = new { type = "boolean", description = "Include the captain's reasoning in the reply (optional)" },
                        waitSeconds = new { type = "integer", description = "Seconds to wait for the reply (0 to 600, default 0)" }
                    },
                    required = new[] { "conversationId", "content" }
                },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    if (String.IsNullOrWhiteSpace(a.Content)) return (object)McpToolError.InvalidArgument("content is required.");
                    AuthContext caller = McpToolHelpers.ResolveCallerContext();
                    AskTurnStart start = await turns.SendMessageAsync(caller, a.ConversationId, new ConversationMessageSendRequest { Content = a.Content, ShowThinking = a.ShowThinking }).ConfigureAwait(false);
                    if (start.StatusCode != 202) return (object)ToError(start.StatusCode, start.Message);
                    int wait = Math.Clamp(a.WaitSeconds ?? 0, 0, _MaxWaitSeconds);
                    if (wait == 0) return (object)start.Response!;

                    DateTime deadline = DateTime.UtcNow.AddSeconds(wait);
                    // A queued message is answered by the turn after the one under way, so the wait ends when nothing runs or waits.
                    while (await PendingAsync(turns, conversations, caller, a.ConversationId).ConfigureAwait(false) && DateTime.UtcNow < deadline)
                        await Task.Delay(1000).ConfigureAwait(false);
                    ConversationMessagePage? page = await conversations.EnumerateMessagesAsync(caller, a.ConversationId, new ConversationMessageEnumerateRequest { MaxResults = 10 }).ConfigureAwait(false);
                    return (object)new { completed = !await PendingAsync(turns, conversations, caller, a.ConversationId).ConfigureAwait(false), turn = start.Response, recentMessages = page };
                });

            register(
                "cancel_turn",
                "Stop the turn running in a conversation.",
                new { type = "object", properties = new { conversationId }, required = new[] { "conversationId" } },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    int status = await turns.CancelAsync(McpToolHelpers.ResolveCallerContext(), a.ConversationId).ConfigureAwait(false);
                    if (status == 404) return (object)McpToolError.NotFound("conversation not found");
                    if (status == 409) return (object)McpToolError.Conflict("No turn is running in this conversation");
                    return (object)new { cancelled = true };
                });

            register(
                "summarize_conversation",
                "Ask the conversation's captain to summarize the conversation so far (runs as a turn in the background).",
                new { type = "object", properties = new { conversationId }, required = new[] { "conversationId" } },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    AskTurnStart start = await turns.SummarizeAsync(McpToolHelpers.ResolveCallerContext(), a.ConversationId).ConfigureAwait(false);
                    return start.StatusCode == 202 ? (object)start.Response! : ToError(start.StatusCode, start.Message);
                });

            register(
                "mark_conversation_read",
                "Mark a conversation as read (clears its unread count).",
                new { type = "object", properties = new { conversationId }, required = new[] { "conversationId" } },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    Conversation? conversation = await conversations.MarkReadAsync(McpToolHelpers.ResolveCallerContext(), a.ConversationId).ConfigureAwait(false);
                    return conversation == null ? (object)McpToolError.NotFound("conversation not found") : conversation;
                });

            register(
                "run_conversation_action",
                "Run one of Armada's tools as yourself and record it in a conversation, with the work it starts. toolName is the tool and arguments are its arguments. The usual actions: " + ActionNames(),
                new
                {
                    type = "object",
                    properties = new
                    {
                        conversationId,
                        toolName = new { type = "string", description = "Tool to run" },
                        arguments = new { type = "object", description = "The tool's arguments" }
                    },
                    required = new[] { "conversationId", "toolName" }
                },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ConversationId)) return (object)McpToolError.InvalidArgument("conversationId is required.");
                    if (String.IsNullOrWhiteSpace(a.ToolName)) return (object)McpToolError.InvalidArgument("toolName is required.");
                    AskProposalDecision decision = await actions.SubmitQuickActionAsync(McpToolHelpers.ResolveCallerContext(), a.ConversationId, new ConversationActionRequest { ToolName = a.ToolName, Arguments = a.Arguments }).ConfigureAwait(false);
                    return decision.StatusCode == 200 ? (object)decision.Proposal! : ToError(decision.StatusCode, decision.Message, decision.Code);
                });

            register(
                "approve_proposal",
                "Approve an action that Armada or an executive proposed, so it runs now as you.",
                new
                {
                    type = "object",
                    properties = new { conversationId, proposalId = new { type = "string", description = "Proposal ID" }, reason = new { type = "string", description = "What the executive should know (optional)" }, argumentsBasis = new { type = "string", description = "ArgumentsBasis of the proposal as you read it. When the proposal asks for something else by now, the approval is refused with ProposalChanged and nothing runs (optional)" } },
                    required = new[] { "proposalId" }
                },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ProposalId)) return (object)McpToolError.InvalidArgument("proposalId is required.");
                    AskProposalDecision decision = await actions.Decisions.ApproveAsync(McpToolHelpers.ResolveCallerContext(), String.IsNullOrWhiteSpace(a.ConversationId) ? null : a.ConversationId, a.ProposalId, a.Reason, a.ArgumentsBasis).ConfigureAwait(false);
                    return decision.StatusCode == 200 ? (object)decision.Proposal! : ToError(decision.StatusCode, decision.Message, decision.Code);
                });

            register(
                "deny_proposal",
                "Deny an action that Armada or an executive proposed. It does not run, and your reason goes back to the one that asked.",
                new
                {
                    type = "object",
                    properties = new { conversationId, proposalId = new { type = "string", description = "Proposal ID" }, reason = new { type = "string", description = "Why (optional)" } },
                    required = new[] { "proposalId" }
                },
                async (args) =>
                {
                    ConversationToolArgs a = Parse(args);
                    if (String.IsNullOrWhiteSpace(a.ProposalId)) return (object)McpToolError.InvalidArgument("proposalId is required.");
                    AskProposalDecision decision = await actions.Decisions.DenyAsync(McpToolHelpers.ResolveCallerContext(), String.IsNullOrWhiteSpace(a.ConversationId) ? null : a.ConversationId, a.ProposalId, a.Reason).ConfigureAwait(false);
                    return decision.StatusCode == 200 ? (object)decision.Proposal! : ToError(decision.StatusCode, decision.Message, decision.Code);
                });

        }

        private static McpToolError FromArgumentException(ArgumentException ex)
        {
            // A captain the caller cannot see is reported the same way as one that does not exist.
            if (ex is Armada.Core.Services.Ask.AskReferenceNotFoundException)
                return McpToolError.NotFound(ex.Message.Split(" (Parameter", StringSplitOptions.None)[0]);
            return McpToolError.FromException(ex);
        }

        private static string ActionNames()
        {
            return String.Join(" ", ConversationActionCatalog.All().Select(a => a.ToolName + " (" + String.Join(", ", a.Arguments.Where(p => p.Required).Select(p => p.Name)) + "): " + a.Description)).Replace(" ():", ":");
        }

        private static ConversationToolArgs Parse(JsonElement? args)
        {
            if (!args.HasValue) return new ConversationToolArgs();
            return JsonSerializer.Deserialize<ConversationToolArgs>(args.Value, _JsonOptions) ?? new ConversationToolArgs();
        }

        private static async Task<bool> DeleteAsync(ConversationService conversations, AskTurnCoordinator turns, string conversationId)
        {
            AuthContext caller = McpToolHelpers.ResolveCallerContext();
            if (turns.ActiveTurnId(conversationId) != null) await turns.CancelAsync(caller, conversationId).ConfigureAwait(false);
            return await conversations.DeleteConversationAsync(caller, conversationId).ConfigureAwait(false);
        }

        private static async Task<bool> PendingAsync(AskTurnCoordinator turns, ConversationService conversations, AuthContext caller, string conversationId)
        {
            if (turns.ActiveTurnId(conversationId) != null) return true;
            ConversationDetail? detail = await conversations.GetConversationDetailAsync(caller, conversationId).ConfigureAwait(false);
            return detail?.Queue.Count > 0;
        }

        private static McpToolError ToError(int statusCode, string? message, string? code = null)
        {
            string text = String.IsNullOrWhiteSpace(message) ? "Request failed" : message!;
            switch (statusCode)
            {
                case 400: return McpToolError.InvalidArgument(text, code);
                case 403: return McpToolError.Forbidden(text, code);
                case 404: return McpToolError.NotFound(text, code);
                case 409: return McpToolError.Conflict(text, code);
                case 503: return McpToolError.Unavailable(text, code);
                default: return McpToolError.Failed(text, code);
            }
        }

        #endregion
    }
}
