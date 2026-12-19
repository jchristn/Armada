namespace Armada.Core.Models
{
    /// <summary>
    /// Body of a check of a channel before it is linked.
    /// </summary>
    public class ChatChannelCheckRequest
    {
        /// <summary>
        /// The channel: its id at the service, the link that the service copies for it, or the #name of a Slack channel.
        /// </summary>
        public string? ChannelId { get; set; } = null;
    }
}
