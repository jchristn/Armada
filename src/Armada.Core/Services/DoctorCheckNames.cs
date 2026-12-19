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
        /// The budgets in force that the caller may see. There is no such row without one.
        /// </summary>
        public const string Budgets = "Budgets";
    }
}
