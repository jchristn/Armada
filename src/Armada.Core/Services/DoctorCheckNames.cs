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
        /// Who can read the master key and the database password.
        /// </summary>
        public const string KeyReaders = "Master Key";

        /// <summary>
        /// Whether every executive has a captain that supports approval gating.
        /// </summary>
        public const string ExecutiveCaptains = "Executive Captains";
    }
}
