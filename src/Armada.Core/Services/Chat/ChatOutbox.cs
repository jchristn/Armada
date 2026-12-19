namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Everything Armada posts to a chat (AG-16.13). A post is stored before it is sent, with its secrets removed, and a source
    /// key is posted once. Posts of one channel go out in their order and at the pace the providers allow. One that fails is
    /// tried again for a while and then shown as undelivered, and one that a freeze holds waits for its end. A post may appear
    /// twice in the one case that the provider took it and its answer was lost: an answer twice is better than none.
    /// </summary>
    public sealed class ChatOutbox
    {
        #region Public-Members

        /// <summary>
        /// How often one post is tried.
        /// </summary>
        public const int MaxAttempts = 8;

        /// <summary>
        /// How long a post waits for a connection, a freeze or the pace before it is given up.
        /// </summary>
        public static readonly TimeSpan MaxWait = TimeSpan.FromHours(4);

        /// <summary>
        /// The time between two posts in one channel. Slack allows about one a second, and Teams two.
        /// </summary>
        public static readonly TimeSpan Pace = TimeSpan.FromMilliseconds(1100);

        /// <summary>
        /// Says whether something freezes a post, or null when nothing can.
        /// </summary>
        public IFreezeGate? Freezes { get; set; } = null;

        /// <summary>
        /// Removes the values of the tenant's secrets, or null to remove only what looks like one.
        /// </summary>
        public IOutwardRedactor? Redactor { get; set; } = null;

        /// <summary>
        /// Called after a post was stored, so that it goes out at once.
        /// </summary>
        public Action<string>? OnQueued { get; set; } = null;

        /// <summary>
        /// Called after a post was sent or given up.
        /// </summary>
        public Action<ChatPost>? OnSettled { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[ChatOutbox] ";
        private const int _Batch = 200;
        private static readonly TimeSpan _HoldCheck = TimeSpan.FromSeconds(15);
        private readonly DatabaseDriver _Database;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, DateTime> _NextByChannel = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database or logging is null.</exception>
        public ChatOutbox(DatabaseDriver database, TimeProvider? time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? TimeProvider.System;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store a text to post. It is cut as the channel shows it, and each part is a post.
        /// </summary>
        /// <param name="template">Where it goes and who says it. Its text and key are the whole text and the key of all parts.</param>
        /// <param name="show">How much the channel shows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The posts stored; none when the key was posted before or the text is empty.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the template is null.</exception>
        public async Task<List<ChatPost>> QueueAsync(ChatPost template, ChatShowEnum show, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(template);
            string text = Redactor == null ? template.Text : await Redactor.RedactAsync(template.TenantId, null, template.Text, token).ConfigureAwait(false);
            // The whole text is cleaned before it is cut, so that no secret is split over two posts.
            List<string> parts = ChatText.Posts(SecretRedactor.Redact(text), show);
            List<ChatPost> stored = new List<ChatPost>();
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            for (int i = 0; i < parts.Count; i++)
            {
                ChatPost post = new ChatPost
                {
                    TenantId = template.TenantId, ConnectionId = template.ConnectionId, LinkId = template.LinkId, ChannelId = template.ChannelId, ThreadId = template.ThreadId,
                    SourceKey = template.SourceKey == null ? null : template.SourceKey + (i == 0 ? "" : "#" + (i + 1)), Text = parts[i],
                    EmployeeId = template.EmployeeId, AuthorName = template.AuthorName, LineageId = template.LineageId, ConversationId = template.ConversationId,
                    CreatedUtc = now.AddTicks(i * 10), NextAttemptUtc = now
                };
                if (await _Database.ChatPosts.TryCreateAsync(post, token).ConfigureAwait(false)) stored.Add(post);
            }

            if (stored.Count > 0) OnQueued?.Invoke(template.ConnectionId);
            return stored;
        }

        /// <summary>
        /// Send the posts of a connection that are due: the first of each channel.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="connector">Its open connector.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were sent or given up.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<int> PumpAsync(ChatConnection connection, IChatConnector connector, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(connector);
            int settled = 0;
            HashSet<string> channels = new HashSet<string>(StringComparer.Ordinal);
            foreach (ChatPost post in await _Database.ChatPosts.EnumerateByStateAsync(connection.Id, ChatPostStateEnum.Waiting, _Batch, token).ConfigureAwait(false))
            {
                if (!channels.Add(post.ChannelId)) continue;
                DateTime now = _Time.GetUtcNow().UtcDateTime;
                string channel = connection.Id + "/" + post.ChannelId;
                if (post.NextAttemptUtc > now || (_NextByChannel.TryGetValue(channel, out DateTime next) && next > now)) continue;
                if (await HoldAsync(post, now, token).ConfigureAwait(false))
                {
                    if (post.State == ChatPostStateEnum.Undelivered) settled++;
                    continue;
                }

                if (await SendAsync(connector, post, token).ConfigureAwait(false)) settled++;
                _NextByChannel[channel] = _Time.GetUtcNow().UtcDateTime + Pace;
            }

            return settled;
        }

        /// <summary>
        /// Put back the posts that were being sent when the Admiral that held the connection stopped.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many.</returns>
        public async Task<int> RecoverAsync(string connectionId, CancellationToken token = default)
        {
            List<ChatPost> cut = await _Database.ChatPosts.EnumerateByStateAsync(connectionId, ChatPostStateEnum.Sending, _Batch, token).ConfigureAwait(false);
            foreach (ChatPost post in cut)
            {
                post.State = ChatPostStateEnum.Waiting;
                await _Database.ChatPosts.UpdateAsync(post, token).ConfigureAwait(false);
            }

            return cut.Count;
        }

        #endregion

        #region Private-Methods

        // A freeze keeps the post waiting. One that waited too long is given up, because it answers nobody any more.
        private async Task<bool> HoldAsync(ChatPost post, DateTime now, CancellationToken token)
        {
            FreezeHold? hold = Freezes == null ? null : await Freezes.FindHoldAsync(post.TenantId, post.EmployeeId, post.LineageId, token).ConfigureAwait(false);
            if (now - post.CreatedUtc > MaxWait)
            {
                await GiveUpAsync(post, hold == null ? "expired" : "frozen", hold == null
                    ? "It waited for more than " + (int)MaxWait.TotalHours + " hours while the connection was down." : "A freeze held it for more than " + (int)MaxWait.TotalHours + " hours.", token).ConfigureAwait(false);
                return true;
            }

            if (hold == null) return false;
            post.ErrorCode = "frozen";
            post.Error = "A freeze holds it. It is posted when the freeze ends.";
            post.NextAttemptUtc = now + _HoldCheck;
            await _Database.ChatPosts.UpdateAsync(post, token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> SendAsync(IChatConnector connector, ChatPost post, CancellationToken token)
        {
            post.State = ChatPostStateEnum.Sending;
            post.Attempts++;
            await _Database.ChatPosts.UpdateAsync(post, token).ConfigureAwait(false);
            try
            {
                post.ProviderMessageId = await connector.SendAsync(new ChatOutgoing { ChannelId = post.ChannelId, ThreadId = post.ThreadId, Text = post.Text, AuthorName = post.AuthorName }, token).ConfigureAwait(false);
            }
            catch (ChatConnectorException ex)
            {
                DateTime now = _Time.GetUtcNow().UtcDateTime;
                bool limited = String.Equals(ex.Code, ChatConnectorException.Limited, StringComparison.Ordinal);
                // A pause that the provider asks for is its pace, and not a failure of the post.
                if (limited) post.Attempts--;
                if (ex.IsPermanent || post.Attempts >= MaxAttempts)
                {
                    await GiveUpAsync(post, ex.Code, ex.Message, token).ConfigureAwait(false);
                    return true;
                }

                post.State = ChatPostStateEnum.Waiting;
                post.ErrorCode = ex.Code;
                post.Error = ex.Message;
                post.NextAttemptUtc = now + (ex.RetryAfter ?? Backoff(post.Attempts));
                await _Database.ChatPosts.UpdateAsync(post, token).ConfigureAwait(false);
                return false;
            }

            post.State = ChatPostStateEnum.Sent;
            post.ErrorCode = null;
            post.Error = null;
            post.SentUtc = _Time.GetUtcNow().UtcDateTime;
            // The provider took it, so this is stored even while the Admiral stops.
            await _Database.ChatPosts.UpdateAsync(post, CancellationToken.None).ConfigureAwait(false);
            OnSettled?.Invoke(post);
            return true;
        }

        private async Task GiveUpAsync(ChatPost post, string code, string error, CancellationToken token)
        {
            post.State = ChatPostStateEnum.Undelivered;
            post.ErrorCode = code;
            post.Error = error;
            await _Database.ChatPosts.UpdateAsync(post, token).ConfigureAwait(false);
            _Logging.Warn(_Header + "post " + post.Id + " was not delivered (" + code + ") after " + post.Attempts + " attempt(s)");
            OnSettled?.Invoke(post);
        }

        private static TimeSpan Backoff(int attempts)
        {
            return TimeSpan.FromSeconds(Math.Min(300, 2 * Math.Pow(2, attempts)));
        }

        #endregion
    }
}
