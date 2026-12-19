namespace Armada.Core.Models
{
    /// <summary>
    /// One public Agent Card, as the portal of a proxy lists it.
    /// </summary>
    public class RemoteTunnelA2ACard
    {
        /// <summary>
        /// The name on the card.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Path of the agent on the Admiral: /a2a/{tenant}/{handle}.
        /// </summary>
        public string Path { get; set; } = "";
    }
}
