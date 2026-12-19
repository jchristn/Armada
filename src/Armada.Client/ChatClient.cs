namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Slack and Microsoft Teams (AG-16): connections, linked channels, linked accounts and posts.
    /// </summary>
    public sealed class ChatClient
    {
        private readonly ArmadaTransport _Transport;

        internal ChatClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// POST /api/v1/chat/connections/enumerate: one page of chat connections.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateChatConnections")]
        public Task<EnumerationResult<ChatConnection>?> EnumerateConnectionsAsync(ChatConnectionEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ChatConnection>>("/api/v1/chat/connections/enumerate", query ?? new ChatConnectionEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/chat/connections/{id}: a connection.
        /// </summary>
        /// <param name="id">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getChatConnection")]
        public Task<ChatConnection?> GetConnectionAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ChatConnection>($"/api/v1/chat/connections/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/connections: add a connection. A tenant admin's act from a signed-in session.
        /// </summary>
        /// <param name="request">What to add.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createChatConnection")]
        public Task<ChatConnection?> CreateConnectionAsync(ChatConnectionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<ChatConnection>("/api/v1/chat/connections", request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/chat/connections/{id}: change a connection; a field left out is kept.
        /// </summary>
        /// <param name="id">Id or name.</param>
        /// <param name="change">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateChatConnection")]
        public Task<ChatConnection?> UpdateConnectionAsync(string id, ChatConnectionRequest change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return _Transport.PutAsync<ChatConnection>($"/api/v1/chat/connections/{ArmadaQueryString.Escape(id)}", change, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/chat/connections/{id}: delete a connection.
        /// </summary>
        /// <param name="id">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteChatConnection")]
        public Task DeleteConnectionAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/chat/connections/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/connections/{id}/check-channel: what the service says about a channel before it is linked. Stores
        /// nothing.
        /// </summary>
        /// <param name="connectionId">Connection, by id or name.</param>
        /// <param name="channelId">The channel's id, the link to it, or the #name of a Slack channel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("checkChatChannel")]
        public Task<ChatChannelCheck?> CheckChannelAsync(string connectionId, string channelId, CancellationToken token = default)
        {
            return _Transport.PostAsync<ChatChannelCheck>($"/api/v1/chat/connections/{ArmadaQueryString.Escape(connectionId)}/check-channel", new ChatChannelCheckRequest { ChannelId = channelId }, null, token);
        }

        /// <summary>
        /// GET /api/v1/chat/manifests/{provider}: what creates Armada's app at Slack or Teams.
        /// </summary>
        /// <param name="provider">Chat service.</param>
        /// <param name="name">Name of the app, or null.</param>
        /// <param name="connectionId">Teams: the connection, or null.</param>
        /// <param name="appId">Teams, without a connection: the application (client) id.</param>
        /// <param name="address">Teams: the public address of the Admiral, or null for the configured one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getChatManifest")]
        public Task<ChatAppManifest?> GetManifestAsync(ChatProviderEnum provider, string? name = null, string? connectionId = null, string? appId = null, string? address = null, CancellationToken token = default)
        {
            string query = ArmadaQueryString.FromPairs(new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("name", name), new KeyValuePair<string, string?>("connectionId", connectionId),
                new KeyValuePair<string, string?>("appId", appId), new KeyValuePair<string, string?>("address", address)
            });
            return _Transport.GetAsync<ChatAppManifest>("/api/v1/chat/manifests/" + provider + query, null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/links/enumerate: one page of chat links.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateChatLinks")]
        public Task<EnumerationResult<ChatLink>?> EnumerateLinksAsync(ChatLinkEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ChatLink>>("/api/v1/chat/links/enumerate", query ?? new ChatLinkEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/chat/links/{id}: a link.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getChatLink")]
        public Task<ChatLink?> GetLinkAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<ChatLink>($"/api/v1/chat/links/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/links: add a link. A tenant admin's act from a signed-in session.
        /// </summary>
        /// <param name="request">What to add.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createChatLink")]
        public Task<ChatLink?> CreateLinkAsync(ChatLinkRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<ChatLink>("/api/v1/chat/links", request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/chat/links/{id}: change a link; a field left out is kept.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="change">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateChatLink")]
        public Task<ChatLink?> UpdateLinkAsync(string id, ChatLinkRequest change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return _Transport.PutAsync<ChatLink>($"/api/v1/chat/links/{ArmadaQueryString.Escape(id)}", change, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/chat/links/{id}: delete a link.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteChatLink")]
        public Task DeleteLinkAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/chat/links/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/links/{id}/test: post a short test in the link's channel.
        /// </summary>
        /// <param name="id">Link id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("testChatLink")]
        public Task<ChatPost?> TestLinkAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<ChatPost>($"/api/v1/chat/links/{ArmadaQueryString.Escape(id)}/test", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/connections/{id}/link-code: a code that links the caller's own chat account, once and within ten minutes.
        /// </summary>
        /// <param name="connectionId">Connection id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createChatLinkCode")]
        public Task<ChatLinkCodeResult?> CreateLinkCodeAsync(string connectionId, CancellationToken token = default)
        {
            return _Transport.PostAsync<ChatLinkCodeResult>($"/api/v1/chat/connections/{ArmadaQueryString.Escape(connectionId)}/link-code", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/people/enumerate: one page of linked chat accounts.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateChatPeople")]
        public Task<EnumerationResult<ChatPerson>?> EnumeratePeopleAsync(ChatPersonEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ChatPerson>>("/api/v1/chat/people/enumerate", query ?? new ChatPersonEnumerateRequest(), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/chat/people/{id}: unlink a chat account.
        /// </summary>
        /// <param name="id">Linked account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("unlinkChatPerson")]
        public Task UnlinkAccountAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/chat/people/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/chat/posts/enumerate: one page of what Armada posted or could not deliver. Tenant admins.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateChatPosts")]
        public Task<EnumerationResult<ChatPost>?> EnumeratePostsAsync(ChatPostEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ChatPost>>("/api/v1/chat/posts/enumerate", query ?? new ChatPostEnumerateRequest(), null, token);
        }
    }
}
