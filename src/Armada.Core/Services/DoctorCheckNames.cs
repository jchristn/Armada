namespace Armada.Core.Services
{
    /// <summary>
    /// Names of the rows of GET /api/v1/doctor that <c>armada doctor</c> repeats.
    /// </summary>
    public static class DoctorCheckNames
    {
        /// <summary>
        /// The tokens that may approve for their owner.
        /// </summary>
        public const string ApprovalTokens = "Tokens That Approve";

        /// <summary>
        /// The personal tokens that may reveal secrets, the secrets each names and when it last revealed one (AG-4.2).
        /// </summary>
        public const string RevealTokens = "Tokens That Reveal";

        /// <summary>
        /// Granted tool servers that do not answer their probe (AG-6.23).
        /// </summary>
        public const string ToolServers = "Tool Servers";

        /// <summary>
        /// Hosts that lack a tool which the release commands of a vessel name (AG-8.17).
        /// </summary>
        public const string Toolchains = "Toolchains";

        /// <summary>
        /// The address Agent Cards name, against the tunnel's, and whether the Admiral answers there (AG-4.26).
        /// </summary>
        public const string A2AAddress = "A2A Address";

        /// <summary>
        /// Who can read the master key and the database password.
        /// </summary>
        public const string KeyReaders = "Master Key";

        /// <summary>
        /// Whether every executive has a captain that supports approval gating.
        /// </summary>
        public const string ExecutiveCaptains = "Executive Captains";

        /// <summary>
        /// Scratch workspaces and tenant scratch storage near their limits (AG-6.8).
        /// </summary>
        public const string ScratchStorage = "Scratch Storage";

        /// <summary>
        /// Triggers without a signing secret, or whose last deliveries were all refused or could not start (AG-5.7).
        /// </summary>
        public const string Triggers = "Triggers";

        /// <summary>
        /// The budgets in force that the caller may see. There is no such row without one.
        /// </summary>
        public const string Budgets = "Budgets";

        /// <summary>
        /// Chat connections that are down or lack a permission.
        /// </summary>
        public const string ChatConnections = "Chat Connections";

        /// <summary>
        /// Client secrets of Teams connections that run out.
        /// </summary>
        public const string ChatSecrets = "Chat Secrets";

        /// <summary>
        /// Links to a channel that is gone, archived or without the app.
        /// </summary>
        public const string ChatChannels = "Chat Channels";
    }
}
