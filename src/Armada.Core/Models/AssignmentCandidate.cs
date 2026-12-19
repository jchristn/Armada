namespace Armada.Core.Models
{
    /// <summary>
    /// A captain the assignment passed over, and why.
    /// </summary>
    public sealed class AssignmentCandidate
    {
        /// <summary>
        /// Captain id.
        /// </summary>
        public string CaptainId { get; set; } = "";

        /// <summary>
        /// Captain name, when the caller may see it.
        /// </summary>
        public string? CaptainName { get; set; } = null;

        /// <summary>
        /// Model the captain runs.
        /// </summary>
        public string? Model { get; set; } = null;

        /// <summary>
        /// Why it was passed over, as a selection reason code (for example LessRemainingAllowance, NotInAllowedSet, AtCapacity).
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// Whether it could have taken the work.
        /// </summary>
        public bool Eligible { get; set; } = false;
    }
}
