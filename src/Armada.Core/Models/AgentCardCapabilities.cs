namespace Armada.Core.Models
{
    /// <summary>
    /// What the A2A endpoint of an employee offers (A2A 1.0 AgentCapabilities).
    /// </summary>
    public class AgentCardCapabilities
    {
        /// <summary>
        /// Whether a task's events can be streamed.
        /// </summary>
        public bool Streaming { get; set; } = true;

        /// <summary>
        /// Whether the endpoint pushes task updates to a webhook.
        /// </summary>
        public bool PushNotifications { get; set; } = true;

        /// <summary>
        /// Whether an authenticated caller gets an extended card.
        /// </summary>
        public bool ExtendedAgentCard { get; set; } = true;
    }
}
