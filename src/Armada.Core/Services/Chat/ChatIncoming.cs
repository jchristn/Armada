namespace Armada.Core.Services.Chat
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// An event of a chat as a connector read it. Everything in it is text from outside.
    /// </summary>
    public sealed class ChatIncoming
    {
        /// <summary>
        /// What happened.
        /// </summary>
        public ChatEventKindEnum Kind { get; set; } = ChatEventKindEnum.Message;

        /// <summary>
        /// The channel.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// The first message of the thread, or null outside a thread.
        /// </summary>
        public string? ThreadId { get; set; } = null;

        /// <summary>
        /// The message.
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// Whether it is a direct message to the app.
        /// </summary>
        public bool IsDirect { get; set; } = false;

        /// <summary>
        /// Who wrote it.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Their name, when the provider tells it.
        /// </summary>
        public string? AccountName { get; set; } = null;

        /// <summary>
        /// What they wrote, as plain text and without the mention of the app.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// Whether it mentions the app.
        /// </summary>
        public bool Mentioned { get; set; } = false;

        /// <summary>
        /// Whether files came with it.
        /// </summary>
        public bool HasFiles { get; set; } = false;

        /// <summary>
        /// Whether Armada wrote it.
        /// </summary>
        public bool IsOwn { get; set; } = false;

        /// <summary>
        /// Whether another app wrote it.
        /// </summary>
        public bool IsBot { get; set; } = false;

        /// <summary>
        /// Teams: where its answers go.
        /// </summary>
        public string? ServiceUrl { get; set; } = null;

        /// <summary>
        /// The provider's id of a click, so that it counts once. Its Text is the value of the button.
        /// </summary>
        public string? ActionId { get; set; } = null;
    }
}
