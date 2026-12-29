namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// The caller's folders for conversations with executives. <see cref="ConversationsClient.MoveAsync"/> fills them.
    /// </summary>
    public sealed class ConversationFoldersClient
    {
        private readonly ArmadaTransport _Transport;

        internal ConversationFoldersClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// Dashboard <c>enumerateConversationFolders</c>: POST /api/v1/conversation-folders/enumerate (in tree order; one page holds every folder of an executive).
        /// </summary>
        /// <param name="query">Executive and paging, or null for the folders of every executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folders.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateConversationFolders")]
        public Task<EnumerationResult<ConversationFolder>?> EnumerateAsync(ConversationFolderEnumerateRequest? query = null, CancellationToken token = default)
        {
            ConversationFolderEnumerateRequest q = query ?? new ConversationFolderEnumerateRequest();
            Dictionary<string, object?> body = new Dictionary<string, object?>();
            body["MaxResults"] = q.MaxResults;
            if (q.Skip > 0) body["Skip"] = q.Skip;
            if (!String.IsNullOrEmpty(q.ContinuationToken)) body["ContinuationToken"] = q.ContinuationToken;
            if (!String.IsNullOrEmpty(q.EmployeeId)) body["EmployeeId"] = q.EmployeeId;
            return _Transport.PostAsync<EnumerationResult<ConversationFolder>>("/api/v1/conversation-folders/enumerate", body, null, token);
        }

        /// <summary>
        /// Dashboard <c>getConversationFolder</c>: GET /api/v1/conversation-folders/{id}.
        /// </summary>
        /// <param name="id">Folder id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder with its counts.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getConversationFolder")]
        public Task<ConversationFolder?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ConversationFolder>($"/api/v1/conversation-folders/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>createConversationFolder</c>: POST /api/v1/conversation-folders.
        /// </summary>
        /// <param name="data">Name, executive and parent folder.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new folder.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createConversationFolder")]
        public Task<ConversationFolder?> CreateAsync(ConversationFolderCreateRequest data, CancellationToken token = default)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return _Transport.PostAsync<ConversationFolder>("/api/v1/conversation-folders", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateConversationFolder</c>: PUT /api/v1/conversation-folders/{id}. Null fields stay as they are.
        /// </summary>
        /// <param name="id">Folder id.</param>
        /// <param name="data">Fields to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The folder as it is now.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateConversationFolder")]
        public Task<ConversationFolder?> UpdateAsync(string id, ConversationFolderUpdateRequest data, CancellationToken token = default)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return _Transport.PutAsync<ConversationFolder>($"/api/v1/conversation-folders/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteConversationFolder</c>: DELETE /api/v1/conversation-folders/{id}. One call deletes at most 1000 conversations: call it again until Complete is true, or until it deletes nothing more.
        /// </summary>
        /// <param name="id">Folder id.</param>
        /// <param name="keepConversations">Delete only the folder, and move what it holds up one level.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was deleted and what remains.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteConversationFolder")]
        public Task<ConversationFolderDeleteResult?> DeleteAsync(string id, bool keepConversations = false, CancellationToken token = default)
        {
            return _Transport.DeleteAsync<ConversationFolderDeleteResult>($"/api/v1/conversation-folders/{ArmadaQueryString.Escape(id)}" + (keepConversations ? "?keepConversations=true" : ""), null, token);
        }
    }
}
