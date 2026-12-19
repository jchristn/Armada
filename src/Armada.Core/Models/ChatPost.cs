namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// A message Armada posts to a chat (AG-16.13): stored first, sent within the provider's limits, tried again, and shown as
    /// undelivered when it was given up.
    /// </summary>
    public class ChatPost
    {
        /// <summary>
        /// ID (cho_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatPostIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The connection.
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// The channel link, or null for an answer in a direct message without one.
        /// </summary>
        public string? LinkId { get; set; } = null;

        /// <summary>
        /// The channel, by the provider's id.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// The thread it answers in, or null.
        /// </summary>
        public string? ThreadId { get; set; } = null;

        /// <summary>
        /// What it says, once: the same key is never posted twice.
        /// </summary>
        public string? SourceKey { get; set; } = null;

        /// <summary>
        /// The text, with secrets removed.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// The people it calls by name, before its text.
        /// </summary>
        [CollectionBound(ChatVoice.MaxMentions, Reason = "ChatVoice refuses more")]
        public List<ChatMention> Mentions { get; set; } = new List<ChatMention>();

        /// <summary>
        /// The post (cho_ prefix) that opens its thread, when that was not sent yet. ThreadId is filled in when it was.
        /// </summary>
        public string? ThreadPostId { get; set; } = null;

        /// <summary>
        /// The message thread (mth_ prefix) between employees that was started here, whose answers come back here too.
        /// </summary>
        public string? MessageThreadId { get; set; } = null;

        /// <summary>
        /// The Needs You item that the post shows as a card, or null.
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// The card, or null.
        /// </summary>
        public ChatCard? Card { get; set; } = null;

        /// <summary>
        /// Counts the changes of the card. A button of an older version counts for nothing.
        /// </summary>
        public int CardVersion { get; set; } = 0;

        /// <summary>
        /// Whether the item of the card still waits.
        /// </summary>
        public bool CardOpen { get; set; } = false;

        /// <summary>
        /// When the sent card is to be changed in the channel (UTC), or null when the channel shows its last version.
        /// </summary>
        public DateTime? UpdateDueUtc { get; set; } = null;

        /// <summary>
        /// The employee who says it, or null for Armada itself.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee's name.
        /// </summary>
        public string? AuthorName { get; set; } = null;

        /// <summary>
        /// The lineage it belongs to.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The conversation it answers in.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Where it is.
        /// </summary>
        public ChatPostStateEnum State { get; set; } = ChatPostStateEnum.Waiting;

        /// <summary>
        /// How many times it was tried.
        /// </summary>
        public int Attempts { get; set; } = 0;

        /// <summary>
        /// When it is tried next (UTC).
        /// </summary>
        public DateTime NextAttemptUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The message at the provider.
        /// </summary>
        public string? ProviderMessageId { get; set; } = null;

        /// <summary>
        /// The code of the last error.
        /// </summary>
        public string? ErrorCode { get; set; } = null;

        /// <summary>
        /// The last error, in words for a person.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the provider took it (UTC).
        /// </summary>
        public DateTime? SentUtc { get; set; } = null;
    }
}
