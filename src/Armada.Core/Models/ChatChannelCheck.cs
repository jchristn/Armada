namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What the chat service says about a channel before it is linked.
    /// </summary>
    public class ChatChannelCheck
    {
        /// <summary>
        /// The channel's id, read from the link or looked up from the #name when one of those was given. This is what a link to the channel takes.
        /// </summary>
        public string ChannelId { get; set; } = String.Empty;

        /// <summary>
        /// Whether the channel can be linked as it is now: the service knows it and the app is in it.
        /// </summary>
        public bool Ready { get; set; } = false;

        /// <summary>
        /// Whether the service knows the channel, or null when it did not say.
        /// </summary>
        public bool? Exists { get; set; } = null;

        /// <summary>
        /// Whether the app is in it, or null when the service did not say.
        /// </summary>
        public bool? AppIsIn { get; set; } = null;

        /// <summary>
        /// Its name, or null when the service did not say. Teams does not tell a bot the name of a channel.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Whether people from outside the organization read it, or null when the service did not say.
        /// </summary>
        public bool? HasOutsidePeople { get; set; } = null;

        /// <summary>
        /// The link that the channel has already, or null.
        /// </summary>
        public string? LinkId { get; set; } = null;

        /// <summary>
        /// Code of what is in the way, or null: linked, not_found, not_in_channel, archived, or a code of the service.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// The result in words, with what to do.
        /// </summary>
        public string Message { get; set; } = String.Empty;
    }
}
