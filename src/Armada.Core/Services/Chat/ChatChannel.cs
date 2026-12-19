namespace Armada.Core.Services.Chat
{
    using System;

    /// <summary>
    /// A channel as its provider describes it.
    /// </summary>
    public sealed class ChatChannel
    {
        /// <summary>
        /// The id.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// The name, when the provider tells it.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Whether it is shared with another organization.
        /// </summary>
        public bool HasOutsidePeople { get; set; } = false;

        /// <summary>
        /// Whether the app is in it, or null when the service did not say.
        /// </summary>
        public bool? AppIsIn { get; set; } = null;

        /// <summary>
        /// Whether it takes no more messages.
        /// </summary>
        public bool IsArchived { get; set; } = false;
    }
}
