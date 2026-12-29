namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// MCP tools for the folders in which a person keeps conversations, matching the REST <c>/api/v1/conversation-folders</c>
    /// routes and <c>/api/v1/conversations/move</c>. The enumerate tool lists the folders. Every tool works on the caller's own.
    /// </summary>
    public static class McpConversationFolderTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Registers the folder tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="folders">Folder service, or null when only the names of the tools are read.</param>
        /// <param name="remover">Deletes the conversations of a deleted folder, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="register"/> is null.</exception>
        public static void Register(RegisterToolDelegate register, ConversationFolderService? folders, IConversationRemover? remover)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            object folderId = new { type = "string", description = "Folder ID (cfl_ prefix)" };

            register(
                "create_conversation_folder",
                "Create a folder for your conversations with one executive, at the top of its parent. Only you see your folders. They nest at most 5 levels deep.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string", description = "Name, 1 to 100 characters" },
                        employeeId = new { type = "string", description = "Executive (emp_ prefix) whose conversations it holds (optional; the parent's, or the built-in executive)" },
                        parentFolderId = new { type = "string", description = "Folder to create it in (optional; the top level otherwise)" }
                    },
                    required = new[] { "name" }
                },
                args => RunAsync(folders, async service => await service.CreateAsync(McpToolHelpers.ResolveCallerContext(), Parse<ConversationFolderCreateRequest>(args)).ConfigureAwait(false)));

            register(
                "update_conversation_folder",
                "Rename one of your conversation folders, collapse or expand it, or move it with everything in it. Only supplied fields change. A folder cannot move into itself or a folder below it.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        folderId,
                        name = new { type = "string", description = "New name, 1 to 100 characters" },
                        collapsed = new { type = "boolean", description = "Whether it is shown closed" },
                        parentFolderId = new { type = "string", description = "Folder to move it into; an empty string moves it to the top level" },
                        beforeFolderId = new { type = "string", description = "Folder with the same parent to put it in front of; an empty string puts it last" }
                    },
                    required = new[] { "folderId" }
                },
                args => RunAsync(folders, async service =>
                {
                    ConversationFolderToolArgs a = Parse<ConversationFolderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(a.FolderId)) return McpToolError.InvalidArgument("folderId is required.");
                    ConversationFolderUpdateRequest change = new ConversationFolderUpdateRequest { Name = a.Name, Collapsed = a.Collapsed, ParentFolderId = a.ParentFolderId, BeforeFolderId = a.BeforeFolderId };
                    return await service.UpdateAsync(McpToolHelpers.ResolveCallerContext(), a.FolderId, change).ConfigureAwait(false) ?? (object)McpToolError.NotFound("folder not found");
                }));

            register(
                "delete_conversation_folder",
                "Delete a conversation folder with all of its subfolders and every conversation in them, pinned and archived ones too. With keepConversations true only the folder goes, and what it holds moves up one level. One call deletes at most 1000 conversations: call again until Complete is true, or until it deletes nothing more. Read the folder's totals first with enumerate conversation_folders.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        folderId,
                        keepConversations = new { type = "boolean", description = "True to keep the conversations and subfolders (default false: they are deleted)" }
                    },
                    required = new[] { "folderId" }
                },
                args => RunAsync(folders, async service =>
                {
                    ConversationFolderToolArgs a = Parse<ConversationFolderToolArgs>(args);
                    if (String.IsNullOrWhiteSpace(a.FolderId)) return McpToolError.InvalidArgument("folderId is required.");
                    return await service.DeleteAsync(McpToolHelpers.ResolveCallerContext(), a.FolderId, a.KeepConversations == true, remover!).ConfigureAwait(false) ?? (object)McpToolError.NotFound("folder not found");
                }));

            register(
                "move_conversations",
                "Put your conversations in a folder, change their order in it, or take them out of their folder. They go to the top in the order given, unless beforeConversationId names a place. All of them move, or none.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        conversationIds = new { type = "array", items = new { type = "string" }, description = "Conversations (ath_ prefix), at most 1000" },
                        folderId = new { type = "string", description = "Folder (cfl_ prefix) for the same executive; an empty string takes them out of their folder" },
                        beforeConversationId = new { type = "string", description = "Conversation in that folder to put them in front of; an empty string puts them last (optional)" }
                    },
                    required = new[] { "conversationIds", "folderId" }
                },
                args => RunAsync(folders, async service => await service.MoveConversationsAsync(McpToolHelpers.ResolveCallerContext(), Parse<ConversationMoveRequest>(args)).ConfigureAwait(false)));
        }

        private static async Task<object> RunAsync(ConversationFolderService? folders, Func<ConversationFolderService, Task<object>> act)
        {
            if (folders == null) return McpToolError.Unavailable(McpConversationTools.UnavailableMessage);
            try
            {
                return await act(folders).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                return McpConversationTools.FromArgumentException(ex);
            }
            catch (Exception ex) when (ex is ConversationFolderRefusedException || ex is System.Collections.Generic.KeyNotFoundException)
            {
                return McpToolError.FromException(ex);
            }
        }

        private static T Parse<T>(JsonElement? args) where T : class, new()
        {
            return args.HasValue ? JsonSerializer.Deserialize<T>(args.Value, _JsonOptions) ?? new T() : new T();
        }
    }
}
