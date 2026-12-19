namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Lets an employee write first in a linked channel (AG-16.6): to report, to ask or to warn. It needs UseChat for the channel,
    /// or PostOutward where people from outside the organization read along.
    /// </summary>
    public sealed class ChatVoice : IDisposable
    {
        /// <summary>
        /// The tool an employee writes with.
        /// </summary>
        public const string Tool = "post_to_chat";

        /// <summary>
        /// Most people one post calls by name.
        /// </summary>
        public const int MaxMentions = 5;

        /// <summary>
        /// Longest text of a post.
        /// </summary>
        public const int MaxTextLength = 16000;

        /// <summary>
        /// Carries what is said to employees, or null when this Admiral has no messages.
        /// </summary>
        public AgentMessageService? Messages { get; set; } = null;

        internal const string KeyPrefix = "voice:";
        private const int _MaxSeconds = 20;
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly ChatOutbox _Outbox;
        private readonly SemaphoreSlim _Claim = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="authority">Decides who may write where.</param>
        /// <param name="outbox">Queue of posts.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatVoice(DatabaseDriver database, AuthorityService authority, ChatOutbox outbox)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
        }

        /// <summary>
        /// Queue a post. Its state says whether it was sent.
        /// </summary>
        /// <param name="caller">A run of an employee, or an admin.</param>
        /// <param name="request">What and where.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The first part of the post.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request names no channel or person, or has no text.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when the employee may not write there, or has no line to whom it speaks.</exception>
        public async Task<ChatPost> SpeakAsync(AuthContext caller, ChatSpeakRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            string text = (request.Text ?? String.Empty).Trim();
            if (text.Length == 0) throw new ArgumentException("text is required.", nameof(request));
            if (text.Length > MaxTextLength) throw new ArgumentException("text is longer than " + MaxTextLength + " characters.", nameof(request));
            ChatLink link = await FindLinkAsync(_Database, tenantId, request.Channel, token).ConfigureAwait(false)
                ?? throw new ArgumentException("No linked channel " + request.Channel + ". Use enumerate with chat_links to see the channels; a name must be of one channel only.", nameof(request));
            if (link.ChannelId == ChatLink.Direct) throw new ArgumentException("This link is for direct messages, which a person starts. Name a channel.", nameof(request));
            if (!link.Enabled) throw new ArgumentException("The link of this channel is turned off.", nameof(request));
            AuthorityActor actor = await _Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
            Employee? employee = actor.Employee;
            if (employee == null && !CallerKinds.IsRun(caller) && !String.IsNullOrEmpty(request.ParentEmployeeId)) employee = await _Database.Employees.ReadAsync(tenantId, request.ParentEmployeeId, token).ConfigureAwait(false);
            ChatPost post = new ChatPost
            {
                TenantId = tenantId, ConnectionId = link.ConnectionId, LinkId = link.Id, ChannelId = link.ChannelId, SourceKey = KeyPrefix + Guid.NewGuid().ToString("N"), Text = text,
                EmployeeId = employee?.Id, AuthorName = employee?.Name, LineageId = caller.LineageId ?? actor.Mission?.LineageId, ConversationId = caller.ConversationId,
                Mentions = await MentionsAsync(tenantId, link.ConnectionId, request.Mention, token).ConfigureAwait(false)
            };
            if (!String.IsNullOrWhiteSpace(request.ReplyTo))
            {
                string replyTo = request.ReplyTo.Trim();
                if (replyTo.StartsWith(Constants.ChatEventIdPrefix, StringComparison.Ordinal))
                {
                    ChatEvent? message = await _Database.ChatEvents.ReadAsync(tenantId, replyTo, token).ConfigureAwait(false);
                    if (message == null || message.ConnectionId != link.ConnectionId || message.ChannelId != link.ChannelId) throw new ArgumentException("No message " + replyTo + " in this channel.", nameof(request));
                    post.ThreadId = message.ThreadId ?? message.MessageId;
                }
                else
                {
                    ChatPost? first = await _Database.ChatPosts.ReadAsync(tenantId, replyTo, token).ConfigureAwait(false);
                    if (first == null || first.LinkId != link.Id) throw new ArgumentException("No post " + replyTo + " in this channel.", nameof(request));
                    post.ThreadPostId = first.Id;
                    post.ThreadId = first.ThreadId ?? first.ProviderMessageId;
                }
            }

            // One at a time counts and takes its place, so two at once cannot both be the last one that a rate allows.
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(_MaxSeconds));
            await _Claim.WaitAsync(limit.Token).ConfigureAwait(false);
            try
            {
                if (CallerKinds.Of(caller) == AuthorityCallerEnum.Employee)
                {
                    AuthorityDecision decision = await _Authority.EvaluateAsync(caller, AuthorityAct.ForTool(Tool, JsonSerializer.Serialize(request)), null, token).ConfigureAwait(false);
                    if (!decision.IsAllowed) throw new OrganizationRefusedException("AuthorityRequired", decision.Message ?? "Writing in this channel needs UseChat for it.");
                }

                List<string> to = (request.To ?? new List<string>()).Where(e => !String.IsNullOrWhiteSpace(e)).ToList();
                if (to.Count > 0) await CarryAsync(caller, link, post, to, token).ConfigureAwait(false);
                List<ChatPost> posts = await _Outbox.QueueAsync(post, ChatShowEnum.Full, token).ConfigureAwait(false);
                return posts.Count > 0 ? posts[0] : throw new ArgumentException("Nothing was left of the text.", nameof(request));
            }
            finally
            {
                _Claim.Release();
            }
        }

        /// <summary>
        /// The channel that the arguments of the tool name.
        /// </summary>
        /// <param name="json">Arguments as JSON.</param>
        /// <returns>The channel, or null when they name none or cannot be read.</returns>
        public static string? ChannelOf(string? json)
        {
            try
            {
                return String.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<ChatSpeakRequest>(json, _Json)?.Channel;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// The link that a reference names.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="reference">The link's id, or the name or id of the channel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link, or null when none or several have that name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public static async Task<ChatLink?> FindLinkAsync(DatabaseDriver database, string tenantId, string? reference, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            string key = (reference ?? String.Empty).Trim().TrimStart('#');
            if (key.Length == 0) return null;
            if (key.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal)) return await database.ChatLinks.ReadAsync(tenantId, key, token).ConfigureAwait(false);
            List<ChatLink> links = (await database.ChatLinks.EnumerateAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems }, tenantId, null, null, token).ConfigureAwait(false)).Objects
                .Where(l => l.ChannelId != ChatLink.Direct && (l.ChannelId == key || String.Equals(l.ChannelName, key, StringComparison.OrdinalIgnoreCase))).ToList();
            return links.Count == 1 ? links[0] : null;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Claim.Dispose();
        }

        // The message goes first: whoever it may not reach is not addressed in the channel either.
        private async Task CarryAsync(AuthContext caller, ChatLink link, ChatPost post, List<string> to, CancellationToken token)
        {
            if (Messages == null || !CallerKinds.IsRun(caller)) throw new ArgumentException("to is for an employee that speaks to other employees.");
            ChatPost? first = post.ThreadPostId == null ? null : await _Database.ChatPosts.ReadAsync(post.TenantId, post.ThreadPostId, token).ConfigureAwait(false);
            AgentMessage message;
            using (ChatFeed.Quiet(link.Id))
                message = await Messages.SendAsync(caller, new MessageSendRequest { To = to, MessageThreadId = first?.MessageThreadId, Body = post.Text }, token).ConfigureAwait(false);
            post.SourceKey = KeyPrefix + ChatFeedReader.MessageKey(message.Id);
            post.MessageThreadId = message.MessageThreadId;
            post.LineageId = message.LineageId;
            post.Text = "**To " + String.Join(", ", message.Recipients.Where(r => r.EmployeeId != null).Select(r => r.Name)) + ":** " + post.Text;
        }

        private async Task<List<ChatMention>> MentionsAsync(string tenantId, string connectionId, List<string>? people, CancellationToken token)
        {
            List<ChatMention> mentions = new List<ChatMention>();
            List<string> named = (people ?? new List<string>()).Where(p => !String.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (named.Count > MaxMentions) throw new ArgumentException("A post calls at most " + MaxMentions + " people by name.");
            foreach (string name in named)
            {
                UserMaster? user = await _Database.Users.ReadAsync(tenantId, name, token).ConfigureAwait(false) ?? await _Database.Users.ReadByEmailAsync(tenantId, name, token).ConfigureAwait(false);
                ChatPerson? person = user == null ? null : (await _Database.ChatPeople.EnumerateAsync(new EnumerationQuery { MaxResults = 1 }, tenantId, connectionId, user.Id, token).ConfigureAwait(false)).Objects.FirstOrDefault();
                if (person == null) throw new ArgumentException(name + " has no account linked in this workspace. Write the name in the text instead.");
                mentions.Add(new ChatMention { AccountId = person.AccountId, Name = person.AccountName ?? user!.Email });
            }

            return mentions;
        }
    }
}
