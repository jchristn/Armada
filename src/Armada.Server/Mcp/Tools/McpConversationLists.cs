namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// The conversation lists of the enumerate tool.
    /// </summary>
    internal static class McpConversationLists
    {
        /// <summary>
        /// Read one page of conversations, or of the messages, tool calls or proposals of one.
        /// </summary>
        /// <param name="conversations">Conversation service, or null where conversations do not run.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="entityType">conversations, conversation_messages, conversation_tool_calls or proposals.</param>
        /// <param name="request">Tool arguments.</param>
        /// <param name="query">The same arguments as a query.</param>
        /// <returns>The page, or an error.</returns>
        internal static async Task<object> EnumerateAsync(ConversationService? conversations, AuthContext caller, string entityType, EnumerateArgs request, EnumerationQuery query)
        {
            if (conversations == null) return McpToolError.Unavailable(McpConversationTools.UnavailableMessage);
            if (entityType == "conversations")
            {
                ConversationEnumerateRequest list = request.ApplyTo(new ConversationEnumerateRequest());
                list.Search = request.Search;
                list.EmployeeId = request.EmployeeId;
                list.VesselId = request.VesselId;
                list.ObjectiveId = request.ObjectiveId;
                list.FolderId = request.FolderId;
                list.Unfiled = request.Unfiled == true;
                list.SharedWithMe = request.SharedWithMe == true;
                list.IncludeArchived = request.IncludeArchived == true;
                return await conversations.EnumerateConversationsAsync(caller, list).ConfigureAwait(false);
            }

            if (String.IsNullOrWhiteSpace(request.ConversationId)) return McpToolError.InvalidArgument("conversationId is required.");
            object? page;
            switch (entityType)
            {
                case "conversation_messages":
                    page = await conversations.EnumerateMessagesAsync(caller, request.ConversationId, new ConversationMessageEnumerateRequest
                    {
                        BeforeSequence = request.BeforeSequence, MaxResults = request.MaxResults, ContinuationToken = request.ContinuationToken
                    }).ConfigureAwait(false);
                    break;
                case "conversation_tool_calls":
                    ConversationToolCallQuery calls = new ConversationToolCallQuery { MessageId = request.MessageId, TurnId = request.TurnId, Order = query.Order };
                    calls.CopyPagingFrom(query);
                    page = await conversations.EnumerateToolCallsAsync(caller, request.ConversationId, calls).ConfigureAwait(false);
                    break;
                default:
                    page = await conversations.EnumerateProposalsAsync(caller, request.ConversationId, query).ConfigureAwait(false);
                    break;
            }

            return page ?? McpToolError.NotFound(entityType == "conversation_tool_calls" ? "conversation or message not found" : "conversation not found");
        }
    }
}
