namespace Armada.Core.Models
{
    /// <summary>
    /// Where Agent Cards say the Admiral is, compared with where the tunnel puts it.
    /// </summary>
    public class A2APublicAddress
    {
        /// <summary>
        /// The address cards name: a2a.publicBaseUrl, or null when it is not set.
        /// </summary>
        public string? Configured { get; set; } = null;

        /// <summary>
        /// The address the proxy gives the Admiral, or null without a tunnel.
        /// </summary>
        public string? Tunnel { get; set; } = null;

        /// <summary>
        /// Whether both are set and differ.
        /// </summary>
        public bool Mismatch { get; set; } = false;

        /// <summary>
        /// The finding in a sentence or two, with what to set.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
