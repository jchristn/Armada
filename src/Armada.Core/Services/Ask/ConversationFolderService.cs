namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// The folders in which a person keeps conversations with an executive: reading, changing, moving conversations and
    /// deleting. Every method works on the caller's own folders only; anyone else's reads as not found. Each change is
    /// announced to the owner, and to nobody else, as conversation.folders.changed.
    /// </summary>
    /// <remarks>Thread safety: stateless apart from injected services; safe for concurrent use. Changes to the folders of one
    /// person with one executive are put in order by the database methods.</remarks>
    public class ConversationFolderService
    {
        /// <summary>
        /// Event that tells the owner's clients to read the folders of an executive again.
        /// </summary>
        public const string ChangedEvent = "conversation.folders.changed";

        private readonly string _Header = "[ConversationFolderService] ";
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service, which knows the executives and sends the event.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationFolderService(DatabaseDriver database, ConversationService conversations, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// One page of the caller's folders in tree order, each followed by what is below it.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="request">Paging and executive; null for every folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        public async Task<EnumerationResult<ConversationFolder>> EnumerateAsync(AuthContext auth, ConversationFolderEnumerateRequest? request, CancellationToken token = default)
        {
            ConversationService.RequireOwner(auth);
            request ??= new ConversationFolderEnumerateRequest();
            request.BindTo(auth.TenantId, auth.UserId);
            List<ConversationFolder> folders = await _Database.ConversationFolders.EnumerateAsync(auth.TenantId!, auth.UserId!, request.EmployeeId, token).ConfigureAwait(false);
            return CollectionLimits.Page(request, folders);
        }

        /// <summary>
        /// Read one of the caller's folders with its counts.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="folderId">Folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder, or null when the caller has no such folder.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        public async Task<ConversationFolder?> ReadAsync(AuthContext auth, string folderId, CancellationToken token = default)
        {
            ConversationService.RequireOwner(auth);
            ConversationFolder? stored = await _Database.ConversationFolders.ReadAsync(auth.TenantId!, auth.UserId!, folderId, token).ConfigureAwait(false);
            if (stored == null) return null;
            List<ConversationFolder> folders = await _Database.ConversationFolders.EnumerateAsync(auth.TenantId!, auth.UserId!, stored.EmployeeId, token).ConfigureAwait(false);
            return folders.FirstOrDefault(f => String.Equals(f.Id, stored.Id, StringComparison.Ordinal));
        }

        /// <summary>
        /// Create a folder at the top of its parent.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="request">Name, executive and parent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is missing or too long, or the executive is unknown or not the parent's.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such parent folder.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when a limit is reached.</exception>
        public async Task<ConversationFolder> CreateAsync(AuthContext auth, ConversationFolderCreateRequest? request, CancellationToken token = default)
        {
            ConversationService.RequireOwner(auth);
            request ??= new ConversationFolderCreateRequest();
            ConversationFolder folder = new ConversationFolder { TenantId = auth.TenantId, UserId = auth.UserId, Name = RequireName(request.Name) };
            ConversationFolder? parent = null;
            if (!String.IsNullOrWhiteSpace(request.ParentFolderId))
            {
                parent = await _Database.ConversationFolders.ReadAsync(auth.TenantId!, auth.UserId!, request.ParentFolderId, token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Folder not found: " + request.ParentFolderId);
            }

            string? employeeId = request.EmployeeId;
            if (parent == null || !String.IsNullOrWhiteSpace(employeeId)) employeeId = (await _Conversations.RequireExecutiveAsync(auth, employeeId, token).ConfigureAwait(false))?.Id;
            if (parent != null)
            {
                if (!String.IsNullOrWhiteSpace(employeeId) && !String.Equals(employeeId, parent.EmployeeId, StringComparison.Ordinal)) throw new ArgumentException("The parent folder is for another executive.");
                employeeId = parent.EmployeeId;
            }

            folder.EmployeeId = employeeId ?? throw new ArgumentException("Name an executive: this tenant has no built-in one.");
            folder.ParentFolderId = parent?.Id;
            folder = await _Database.ConversationFolders.CreateAsync(folder, token).ConfigureAwait(false);
            Announce(auth, folder.EmployeeId);
            return folder;
        }

        /// <summary>
        /// Rename, collapse or expand, and move one of the caller's folders.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="folderId">Folder.</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder with its counts, or null when the caller has no such folder.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is empty or too long, or BeforeFolderId has another parent.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such parent folder for the executive.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the move would make a loop or a tree that is too deep.</exception>
        public async Task<ConversationFolder?> UpdateAsync(AuthContext auth, string folderId, ConversationFolderUpdateRequest? request, CancellationToken token = default)
        {
            ConversationService.RequireOwner(auth);
            request ??= new ConversationFolderUpdateRequest();
            if (request.Name != null) request.Name = RequireName(request.Name);
            if (!await _Database.ConversationFolders.UpdateAsync(auth.TenantId!, auth.UserId!, folderId, request, token).ConfigureAwait(false)) return null;
            ConversationFolder? folder = await ReadAsync(auth, folderId, token).ConfigureAwait(false);
            if (folder != null) Announce(auth, folder.EmployeeId);
            return folder;
        }

        /// <summary>
        /// Put conversations of the caller in a folder, change their order there, or take them out of their folder.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="request">Conversations, folder and place.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What moved.</returns>
        /// <exception cref="ArgumentException">Thrown when the request names no conversation or no folder field, a place without a
        /// folder or outside it, or a conversation with another executive.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such folder or conversation.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when more than 1000 conversations are named.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the folder would hold too many.</exception>
        public async Task<ConversationMoveResult> MoveConversationsAsync(AuthContext auth, ConversationMoveRequest? request, CancellationToken token = default)
        {
            ConversationService.RequireOwner(auth);
            if (request?.ConversationIds == null || request.ConversationIds.Count == 0) throw new ArgumentException("ConversationIds is required and must not be empty.");
            CollectionLimits.RequireRequestItems(request.ConversationIds, "ConversationIds");
            if (request.ConversationIds.Any(String.IsNullOrWhiteSpace)) throw new ArgumentException("ConversationIds must not contain an empty ID.");
            if (!request.FolderIdSpecified) throw new ArgumentException("FolderId is required; null takes the conversations out of their folder.");
            string? folderId = String.IsNullOrWhiteSpace(request.FolderId) ? null : request.FolderId.Trim();
            if (folderId == null && !String.IsNullOrEmpty(request.BeforeConversationId)) throw new ArgumentException("BeforeConversationId needs a FolderId: conversations outside folders are ordered by date.");
            List<string> employees = await _Database.ConversationFolders.MoveConversationsAsync(auth.TenantId!, auth.UserId!, request.ConversationIds, folderId, request.BeforeConversationId, token).ConfigureAwait(false);
            foreach (string employee in employees) Announce(auth, employee);
            return new ConversationMoveResult { FolderId = folderId, Moved = request.ConversationIds.Distinct(StringComparer.Ordinal).Count() };
        }

        /// <summary>
        /// Delete one of the caller's folders. Its subfolders and all conversations in them go too, at most 1000 conversations at a
        /// time and the deepest folders first, so that what remains is always a whole tree. With
        /// <paramref name="keepConversations"/> only the folder goes, and what it holds moves up one level.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="folderId">Folder.</param>
        /// <param name="keepConversations">Whether the contents stay.</param>
        /// <param name="remover">Deletes the conversations.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was deleted and what remains, or null when the caller has no such folder.</returns>
        /// <exception cref="ArgumentNullException">Thrown when remover is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not a signed-in user.</exception>
        /// <exception cref="ConversationFolderRefusedException">Thrown when the folder above cannot take the kept conversations.</exception>
        public async Task<ConversationFolderDeleteResult?> DeleteAsync(AuthContext auth, string folderId, bool keepConversations, IConversationRemover remover, CancellationToken token = default)
        {
            ConversationService.RequireOwner(auth);
            ArgumentNullException.ThrowIfNull(remover);
            ConversationFolder? stored = await _Database.ConversationFolders.ReadAsync(auth.TenantId!, auth.UserId!, folderId, token).ConfigureAwait(false);
            if (stored == null) return null;
            ConversationFolderDeleteResult result = new ConversationFolderDeleteResult();
            if (keepConversations)
            {
                if (!await _Database.ConversationFolders.DissolveAsync(auth.TenantId!, auth.UserId!, folderId, token).ConfigureAwait(false)) return null;
                result.Complete = true;
                result.DeletedFolders = 1;
                Announce(auth, stored.EmployeeId);
                return result;
            }

            ConversationFolderTree tree = new ConversationFolderTree(await _Database.ConversationFolders.EnumerateAsync(auth.TenantId!, auth.UserId!, stored.EmployeeId, token).ConfigureAwait(false));
            ConversationFolder? top = tree.Find(folderId);
            if (top == null) return null;
            try
            {
                await DeleteBranchAsync(auth, tree.BranchDeepestFirst(top), remover, result, token).ConfigureAwait(false);
            }
            finally
            {
                Announce(auth, stored.EmployeeId);
            }

            ConversationFolder? left = await ReadAsync(auth, folderId, token).ConfigureAwait(false);
            result.Complete = left == null;
            result.RemainingConversations = left == null ? 0 : left.TotalConversations + left.TotalArchived;
            _Logging.Info(_Header + "folder " + folderId + " of " + auth.UserId + ": deleted " + result.DeletedFolders + " folder(s) and " + result.DeletedConversations + " conversation(s), " + result.RemainingConversations + " left");
            return result;
        }

        private async Task DeleteBranchAsync(AuthContext auth, List<ConversationFolder> branch, IConversationRemover remover, ConversationFolderDeleteResult result, CancellationToken token)
        {
            int tried = 0;
            foreach (ConversationFolder folder in branch)
            {
                foreach (string id in await _Database.ConversationFolders.EnumerateConversationIdsAsync(auth.TenantId!, auth.UserId!, folder.Id, token).ConfigureAwait(false))
                {
                    if (tried++ >= CollectionLimits.MaxRequestItems) return;
                    try
                    {
                        if (await remover.RemoveAsync(auth, id, token).ConfigureAwait(false)) result.DeletedConversations++;
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        _Logging.Warn(_Header + "conversation " + id + " could not be deleted with its folder: " + ex.Message);
                        result.Skipped.Add(new DeleteMultipleSkipped(id, "Could not be deleted"));
                    }
                }

                if (await _Database.ConversationFolders.DeleteEmptyAsync(auth.TenantId!, auth.UserId!, folder.Id, token).ConfigureAwait(false)) result.DeletedFolders++;
            }
        }

        private void Announce(AuthContext auth, string? employeeId)
        {
            _Conversations.EmitToOwner(auth.TenantId!, auth.UserId!, ChangedEvent, new { employeeId });
        }

        private static string RequireName(string? name)
        {
            string trimmed = name?.Trim() ?? String.Empty;
            if (trimmed.Length == 0) throw new ArgumentException("Name is required.");
            if (trimmed.Length > ConversationFolder.MaxNameLength) throw new ArgumentException("Name can be " + ConversationFolder.MaxNameLength + " characters long.");
            return trimmed;
        }
    }
}
