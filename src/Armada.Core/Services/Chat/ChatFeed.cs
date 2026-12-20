namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Shows in a team feed and in the channel of a lineage what employees say to each other (AG-16.7): messages, consults,
    /// assignments, findings and escalations, one thread for each piece of work. It also brings the answers of an exchange that began in
    /// a channel back to it (AG-16.9). Each thing is shown once, whoever of two Admirals sees it first.
    /// </summary>
    public sealed class ChatFeed
    {
        /// <summary>
        /// How far back a pass looks for what the events missed.
        /// </summary>
        public static readonly TimeSpan CatchUpOver = TimeSpan.FromMinutes(30);

        internal const string KeyPrefix = "feed:";
        private const string _Header = "[ChatFeed] ";
        private const int _Recent = 100;
        private static readonly AsyncLocal<string?> _Quiet = new AsyncLocal<string?>();
        private readonly DatabaseDriver _Database;
        private readonly ChatOutbox _Outbox;
        private readonly ChatFeedReader _Reader;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="outbox">Queue of posts.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatFeed(DatabaseDriver database, ChatOutbox outbox, TimeProvider? time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
            _Time = time ?? TimeProvider.System;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Reader = new ChatFeedReader(database);
        }

        /// <summary>
        /// Show a message between employees, or between a person and employees.
        /// </summary>
        /// <param name="change">The message that was sent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the change is null.</exception>
        public async Task<int> OnMessageAsync(AgentMessageChange change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            string? quiet = _Quiet.Value;
            ChatFeedItem? item = await _Reader.MessageAsync(change.Id, token).ConfigureAwait(false);
            return item == null ? 0 : await ShowAsync(new List<ChatFeedItem> { item }, quiet, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Show a consult and its answer.
        /// </summary>
        /// <param name="change">The consult that changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the change is null.</exception>
        public async Task<int> OnConsultAsync(ConsultChange change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return await ShowAsync(await _Reader.ConsultAsync(change.Id, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Show an assignment and its end.
        /// </summary>
        /// <param name="change">The task that changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the change is null.</exception>
        public async Task<int> OnTaskAsync(AgentTaskChange change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return await ShowAsync(await _Reader.TaskAsync(change.Id, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Show a finding and what came of it.
        /// </summary>
        /// <param name="change">The finding that changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the change is null.</exception>
        public async Task<int> OnFindingAsync(FindingChange change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return await ShowAsync(await _Reader.FindingAsync(change.Id, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Show an escalation and its answer.
        /// </summary>
        /// <param name="change">The escalation that changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the change is null.</exception>
        public async Task<int> OnEscalationAsync(EscalationChange change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return await ShowAsync(await _Reader.EscalationAsync(change.Id, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Show a review that passed the work with no finding in the feeds of its team.
        /// </summary>
        /// <param name="change">The change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        public async Task<int> OnReviewPassedAsync(ReviewPassedChange change, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(change);
            return await ShowAsync(await _Reader.ReviewPassedAsync(change, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Show what was said lately and is not shown, such as while the Admiral was down.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many posts were queued.</returns>
        public async Task<int> CatchUpAsync(CancellationToken token = default)
        {
            int shown = 0;
            DateTime since = _Time.GetUtcNow().UtcDateTime - CatchUpOver;
            foreach (IGrouping<string, ChatConnection> tenant in (await _Database.ChatConnections.EnumerateEnabledAsync(token).ConfigureAwait(false)).GroupBy(c => c.TenantId, StringComparer.Ordinal))
            {
                if ((await FeedsAsync(tenant.Key, token).ConfigureAwait(false)).Count == 0) continue;
                shown += await ShowAsync(await _Reader.RecentAsync(tenant.Key, since, _Recent, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
            }

            return shown;
        }

        /// <summary>
        /// Keep the feed of a link quiet about what the calling code sends, because it is in that channel already.
        /// </summary>
        /// <param name="linkId">Link.</param>
        /// <returns>Ends the quiet when disposed.</returns>
        internal static IDisposable Quiet(string linkId)
        {
            return new ChatFeedQuiet(_Quiet, linkId);
        }

        private async Task<List<ChatLink>> FeedsAsync(string tenantId, CancellationToken token)
        {
            return (await _Database.ChatLinks.EnumerateAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxConfigItems }, tenantId, null, null, token).ConfigureAwait(false)).Objects
                .Where(l => l.Enabled && !l.HasOutsidePeople && (l.Kind == ChatLinkKindEnum.TeamFeed || l.Kind == ChatLinkKindEnum.Lineage)).ToList();
        }

        private async Task<int> ShowAsync(List<ChatFeedItem> items, string? quietLinkId, CancellationToken token)
        {
            if (items.Count == 0) return 0;
            int shown = 0;
            List<ChatLink> feeds = await FeedsAsync(items[0].TenantId, token).ConfigureAwait(false);
            Dictionary<string, HashSet<string>> teams = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (ChatLink feed in feeds.Where(f => f.Kind == ChatLinkKindEnum.TeamFeed))
                teams[feed.Id] = (await _Database.Employees.EnumerateSubtreeAsync(feed.TenantId, feed.EmployeeId!, token).ConfigureAwait(false)).Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
            foreach (ChatFeedItem item in items)
            {
                try
                {
                    HashSet<string> channels = new HashSet<string>(StringComparer.Ordinal);
                    foreach (ChatLink feed in feeds)
                    {
                        bool shows = feed.Id != quietLinkId && item.CreatedUtc >= feed.CreatedUtc && (feed.Kind == ChatLinkKindEnum.Lineage ? feed.LineageId == item.LineageId : item.Concerns.Any(c => c != null && teams[feed.Id].Contains(c)));
                        if (!shows || await IsThereAsync(feed.ConnectionId, item, token).ConfigureAwait(false)) continue;
                        if (await PostAsync(feed, item, token).ConfigureAwait(false)) shown++;
                        channels.Add(feed.ConnectionId + "/" + feed.ChannelId);
                    }

                    if (await AnswerAsync(item, channels, quietLinkId, token).ConfigureAwait(false)) shown++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + item.Key + " was not shown: " + ex.Message);
                }
            }

            return shown;
        }

        // What somebody said in the channel itself is there already, under the key of who said it.
        private async Task<bool> IsThereAsync(string connectionId, ChatFeedItem item, CancellationToken token)
        {
            return item.MessageThreadId != null && await _Database.ChatPosts.ReadBySourceAsync(connectionId, ChatVoice.KeyPrefix + item.Key, token).ConfigureAwait(false) != null;
        }

        private async Task<bool> PostAsync(ChatLink feed, ChatFeedItem item, CancellationToken token)
        {
            string? opening = null;
            if (feed.Kind == ChatLinkKindEnum.TeamFeed && item.LineageId != null)
            {
                string key = KeyPrefix + feed.Id + ":work:" + item.LineageId;
                ChatPost? first = await _Database.ChatPosts.ReadBySourceAsync(feed.ConnectionId, key, token).ConfigureAwait(false);
                if (first == null)
                {
                    await _Outbox.QueueAsync(new ChatPost
                    {
                        TenantId = feed.TenantId, ConnectionId = feed.ConnectionId, LinkId = feed.Id, ChannelId = feed.ChannelId, SourceKey = key, LineageId = item.LineageId,
                        Text = "**Work: " + ChatFeedReader.Short(await WorkTitleAsync(item.LineageId, token).ConfigureAwait(false) ?? item.Subject) + "**"
                    }, ChatShowEnum.Full, token).ConfigureAwait(false);
                    first = await _Database.ChatPosts.ReadBySourceAsync(feed.ConnectionId, key, token).ConfigureAwait(false);
                }

                if (first != null && first.State != ChatPostStateEnum.Undelivered) opening = first.Id;
            }

            return await QueueAsync(feed, item, KeyPrefix + feed.Id + ":" + item.Key, opening, token).ConfigureAwait(false);
        }

        // The title of the work, from its first mission: what was asked, where the first item may be a finding about it.
        private async Task<string?> WorkTitleAsync(string lineageId, CancellationToken token)
        {
            Lineage? lineage = await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            if (lineage == null) return null;
            await _Database.Lineages.ReadTitlesAsync(new List<Lineage> { lineage }, token).ConfigureAwait(false);
            return String.IsNullOrWhiteSpace(lineage.Title) ? null : lineage.Title;
        }

        // An exchange that an employee began in a channel goes on there. Where strangers read, each answer is the choice of who writes it.
        private async Task<bool> AnswerAsync(ChatFeedItem item, HashSet<string> shown, string? quietLinkId, CancellationToken token)
        {
            ChatPost? first = item.MessageThreadId == null ? null : await _Database.ChatPosts.ReadFirstOfMessageThreadAsync(item.MessageThreadId, token).ConfigureAwait(false);
            if (first?.LinkId == null || first.LinkId == quietLinkId || shown.Contains(first.ConnectionId + "/" + first.ChannelId) || await IsThereAsync(first.ConnectionId, item, token).ConfigureAwait(false)) return false;
            ChatLink? link = await _Database.ChatLinks.ReadAsync(first.TenantId, first.LinkId, token).ConfigureAwait(false);
            if (link == null || !link.Enabled || link.HasOutsidePeople || link.Kind == ChatLinkKindEnum.TeamFeed || link.Kind == ChatLinkKindEnum.Lineage) return false;
            return await QueueAsync(link, item, KeyPrefix + link.Id + ":" + item.Key, first.ThreadPostId ?? first.Id, token).ConfigureAwait(false);
        }

        private async Task<bool> QueueAsync(ChatLink link, ChatFeedItem item, string key, string? threadPostId, CancellationToken token)
        {
            Employee? employee = item.EmployeeId == null ? null : await _Database.Employees.ReadAsync(item.EmployeeId, token).ConfigureAwait(false);
            List<ChatPost> posts = await _Outbox.QueueAsync(new ChatPost
            {
                TenantId = link.TenantId, ConnectionId = link.ConnectionId, LinkId = link.Id, ChannelId = link.ChannelId, ThreadPostId = threadPostId, SourceKey = key, EmployeeId = employee?.Id, AuthorName = employee?.Name,
                LineageId = item.LineageId, Text = employee == null && item.PersonName != null ? item.PersonName + ": " + item.Text : item.Text
            }, link.Show, token).ConfigureAwait(false);
            return posts.Count > 0;
        }
    }
}
