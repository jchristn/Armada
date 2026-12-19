namespace Armada.Core.Services.Remote
{
    /// <summary>
    /// What an agent can do, from its Agent Card.
    /// </summary>
    public class RemoteCardCapabilities
    {
        /// <summary>
        /// Whether it streams.
        /// </summary>
        public bool? Streaming { get; set; } = null;

        /// <summary>
        /// Whether it pushes.
        /// </summary>
        public bool? PushNotifications { get; set; } = null;
    }
}
