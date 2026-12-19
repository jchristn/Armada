namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A linked person that a post calls by name, so that the chat service notifies them (AG-16.6).
    /// </summary>
    public sealed class ChatMention
    {
        /// <summary>
        /// The person's account at the chat service.
        /// </summary>
        public string AccountId { get; set; } = String.Empty;

        /// <summary>
        /// Name the service shows.
        /// </summary>
        public string Name { get; set; } = String.Empty;
    }
}
