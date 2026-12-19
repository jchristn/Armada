namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Something that happened in a linked channel (AG-16.13). The key is unique in its connection, so an event that a provider
    /// sends twice is handled once. The text is from outside until a linked person is named.
    /// </summary>
    public class ChatEvent
    {
        /// <summary>
        /// ID (che_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ChatEventIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The connection.
        /// </summary>
        public string ConnectionId { get; set; } = String.Empty;

        /// <summary>
        /// What makes it one event: its kind, channel and message.
        /// </summary>
        public string EventKey { get; set; } = String.Empty;

        /// <summary>
        /// What happened.
        /// </summary>
        public ChatEventKindEnum Kind { get; set; } = ChatEventKindEnum.Message;

        /// <summary>
        /// The channel, by the provider's id.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// The first message of the thread, or null outside a thread.
        /// </summary>
        public string? ThreadId { get; set; } = null;

        /// <summary>
        /// The message, by the provider's id.
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// Whether it is a direct message to the app.
        /// </summary>
        public bool IsDirect { get; set; } = false;

        /// <summary>
        /// Who wrote it, by the provider's id.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Their name, when the provider tells it.
        /// </summary>
        public string? AccountName { get; set; } = null;

        /// <summary>
        /// What they wrote, without the mention of the app.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// Whether it mentions the app.
        /// </summary>
        public bool Mentioned { get; set; } = false;

        /// <summary>
        /// Whether files came with it. Armada does not read them.
        /// </summary>
        public bool HasFiles { get; set; } = false;

        /// <summary>
        /// Where Armada is with it.
        /// </summary>
        public ChatEventStateEnum State { get; set; } = ChatEventStateEnum.Received;

        /// <summary>
        /// Why it was ignored or refused.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// The channel link it came through.
        /// </summary>
        public string? LinkId { get; set; } = null;

        /// <summary>
        /// The linked person, or null for somebody from outside.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The conversation it became a message of.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// That message.
        /// </summary>
        public string? ConversationMessageId { get; set; } = null;

        /// <summary>
        /// The wake whose employee read it (wak_ prefix), or null.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// When the writer changed it in the chat, after Armada took it (UTC).
        /// </summary>
        public DateTime? EditedUtc { get; set; } = null;

        /// <summary>
        /// When the writer deleted it in the chat (UTC). Armada keeps its record.
        /// </summary>
        public DateTime? DeletedUtc { get; set; } = null;

        /// <summary>
        /// When it arrived (UTC).
        /// </summary>
        public DateTime ReceivedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was settled (UTC).
        /// </summary>
        public DateTime? HandledUtc { get; set; } = null;
    }
}
