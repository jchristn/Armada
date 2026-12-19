namespace Armada.Core.Models
{
    /// <summary>
    /// Body of a check of a channel before it is linked.
    /// </summary>
    public class ChatChannelCheckRequest
    {
        /// <summary>
        /// The channel: its id at the service, or the link that the service copies for it.
        /// </summary>
        public string? ChannelId { get; set; } = null;
    }
}
