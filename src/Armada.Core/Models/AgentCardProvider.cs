namespace Armada.Core.Models
{
    /// <summary>
    /// Who provides an agent (A2A 1.0 AgentProvider).
    /// </summary>
    public class AgentCardProvider
    {
        /// <summary>
        /// Name of the organization.
        /// </summary>
        public string Organization { get; set; } = "";

        /// <summary>
        /// Its web site, or the Admiral's address.
        /// </summary>
        public string Url { get; set; } = "";
    }
}
