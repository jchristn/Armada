namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What an admin sees and does about posts: which are waiting or were not delivered, and a test of a link.
    /// </summary>
    public sealed class ChatPostService
    {
        private readonly DatabaseDriver _Database;
        private readonly ChatLinkService _Links;
        private readonly ChatOutbox _Outbox;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="links">Links.</param>
        /// <param name="outbox">Posts.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatPostService(DatabaseDriver database, ChatLinkService links, ChatOutbox outbox)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Links = links ?? throw new ArgumentNullException(nameof(links));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
        }

        /// <summary>
        /// One page of the posts of the caller's tenant. Their texts come from conversations that only some people may read, so
        /// only an admin lists them.
        /// </summary>
        /// <param name="caller">An admin of the tenant.</param>
        /// <param name="request">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        public Task<EnumerationResult<ChatPost>> EnumerateAsync(AuthContext caller, ChatPostEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequireReader(caller);
            return _Database.ChatPosts.EnumerateAsync(request, ChatAdmin.TenantOf(caller), request.ConnectionId, request.State, token);
        }

        /// <summary>
        /// Refuse a caller who may not read what was posted: posts quote conversations that are not everybody's.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown for a run, and for a person who is no admin of the tenant.</exception>
        public static void RequireReader(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if ((!caller.IsAdmin && !caller.IsTenantAdmin) || CallerKinds.IsRun(caller)) throw new UnauthorizedAccessException("Only an admin of the tenant may list chat posts.");
        }

        /// <summary>
        /// Post a short test in the channel of a link. The post says afterwards whether it arrived.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="linkId">Link (chl_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The post, which waits to be sent.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the link is for direct messages, which have no channel to post in.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such link.</exception>
        public async Task<ChatPost> TestAsync(AuthContext caller, string? linkId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ChatAdmin.RequireAdmin(caller, ChatAdmin.LinkAct);
            ChatLink link = await _Links.ReadAsync(caller, linkId, token).ConfigureAwait(false);
            if (link.ChannelId == ChatLink.Direct) throw new ArgumentException("This link is for direct messages. Write one to the app to test it.", nameof(linkId));
            List<ChatPost> posts = await _Outbox.QueueAsync(new ChatPost
            {
                TenantId = link.TenantId, ConnectionId = link.ConnectionId, LinkId = link.Id, ChannelId = link.ChannelId, Text = "This channel is linked to Armada. This is a test, and nothing needs an answer."
            }, ChatShowEnum.Full, token).ConfigureAwait(false);
            return posts.Single();
        }
    }
}
