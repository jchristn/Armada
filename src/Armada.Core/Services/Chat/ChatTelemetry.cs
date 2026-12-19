namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The numbers of chat (AG-16.19): messages in and out with their delay, failures, and the turns that messages started. Labels are
    /// the provider, an outcome and a fixed list of codes. No text, name, channel or id becomes one.
    /// </summary>
    public static class ChatTelemetry
    {
        /// <summary>
        /// A connection that could not be opened or ended.
        /// </summary>
        public const string ConnectionPart = "connection";

        /// <summary>
        /// A post that was given up.
        /// </summary>
        public const string PostPart = "post";

        /// <summary>
        /// A call of Teams that did not pass the check.
        /// </summary>
        public const string CallPart = "call";

        // A provider may answer any word, so only the codes that docs/CHAT.md explains are kept.
        private static readonly HashSet<string> _Codes = new HashSet<string>(StringComparer.Ordinal)
        {
            ChatConnectorException.Limited, ChatConnectorException.Unreachable, "error", "address_refused", "answer_too_large", "app_in_use", "bad_answer", "closed", "insecure_address", "no_credentials",
            "not_ready", "protocol_version", "socket_mode_disabled", "unsupported", "expired", "frozen", "no_thread", nameof(GuardEnum.ChatReplies), "invalid_auth", "not_authed", "token_revoked", "token_expired",
            "account_inactive", "not_allowed_token_type", "missing_scope", "no_permission", "link_disabled", "not_in_channel", "channel_not_found", "is_archived", "restricted_action",
            "restricted_action_read_only_channel", "restricted_action_thread_only_channel", "access_denied", "msg_too_long", "http_400", "http_401", "http_403", "http_404", "http_500", "http_502", "http_503", "http_504"
        };

        // Most take less than a second, and a post waits up to four hours. The usual limits begin at five seconds.
        private static readonly InstrumentAdvice<double> _DelayBuckets = new InstrumentAdvice<double> { HistogramBucketBoundaries = new double[] { 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 300, 900, 3600, 14400 } };
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Received = _Meter.CreateCounter<long>("armada.chat.received.total", null, "Messages from chat services, by what became of them");
        private static readonly Histogram<double> _ReceivedDelay = _Meter.CreateHistogram<double>("armada.chat.received.delay", "s", "Time from the arrival of a chat message until Armada had handled it", null, _DelayBuckets);
        private static readonly Counter<long> _Posts = _Meter.CreateCounter<long>("armada.chat.posts.total", null, "Posts to chat services, sent or given up");
        private static readonly Histogram<double> _PostsDelay = _Meter.CreateHistogram<double>("armada.chat.posts.delay", "s", "Time from queueing a chat post until the service took it or it was given up", null, _DelayBuckets);
        private static readonly Counter<long> _Failures = _Meter.CreateCounter<long>("armada.chat.failures.total", null, "Failures of chat connections, posts and calls, by code");
        private static readonly Counter<long> _Wakes = _Meter.CreateCounter<long>("armada.chat.wakes.total", null, "Chat messages that started a turn of an employee");

        /// <summary>
        /// Count a message that came to its end, with the time it took.
        /// </summary>
        /// <param name="provider">Chat service.</param>
        /// <param name="chatEvent">The message, with its state and HandledUtc.</param>
        /// <exception cref="ArgumentNullException">Thrown when the message is null.</exception>
        public static void Received(ChatProviderEnum provider, ChatEvent chatEvent)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            TagList tags = Tags(provider, TelemetryLabel.Of<ChatEventStateEnum>(chatEvent.State));
            _Received.Add(1, tags);
            if (chatEvent.HandledUtc != null) _ReceivedDelay.Record(Math.Max(0, (chatEvent.HandledUtc.Value - chatEvent.ReceivedUtc).TotalSeconds), tags);
        }

        /// <summary>
        /// Count a post that was sent or given up, with the time it waited.
        /// </summary>
        /// <param name="provider">Chat service.</param>
        /// <param name="post">The post, with its state.</param>
        /// <param name="nowUtc">Now, in UTC.</param>
        /// <exception cref="ArgumentNullException">Thrown when the post is null.</exception>
        public static void Posted(ChatProviderEnum provider, ChatPost post, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(post);
            TagList tags = Tags(provider, TelemetryLabel.Of<ChatPostStateEnum>(post.State));
            _Posts.Add(1, tags);
            _PostsDelay.Record(Math.Max(0, (nowUtc - post.CreatedUtc).TotalSeconds), tags);
            if (post.State == ChatPostStateEnum.Undelivered) Failed(provider, PostPart, post.ErrorCode);
        }

        /// <summary>
        /// Count a failure.
        /// </summary>
        /// <param name="provider">Chat service.</param>
        /// <param name="part">One of the parts of this class.</param>
        /// <param name="code">The code Armada or the service gave.</param>
        public static void Failed(ChatProviderEnum provider, string part, string? code)
        {
            _Failures.Add(1, new TagList
            {
                { "provider", TelemetryLabel.Of<ChatProviderEnum>(provider) }, { "part", TelemetryLabel.Known(part, ConnectionPart, PostPart, CallPart) },
                { "code", code != null && _Codes.Contains(code) ? code : TelemetryLabel.Other }
            });
        }

        /// <summary>
        /// Count a message that started a turn of an employee.
        /// </summary>
        /// <param name="provider">Chat service.</param>
        public static void Woke(ChatProviderEnum provider)
        {
            _Wakes.Add(1, new TagList { { "provider", TelemetryLabel.Of<ChatProviderEnum>(provider) } });
        }

        private static TagList Tags(ChatProviderEnum provider, string outcome)
        {
            return new TagList { { "provider", TelemetryLabel.Of<ChatProviderEnum>(provider) }, { "outcome", outcome } };
        }
    }
}
