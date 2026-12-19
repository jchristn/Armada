namespace Armada.Core.Models
{
    /// <summary>
    /// Propose a version for a release that is being prepared (AG-8.26).
    /// </summary>
    public class ReleaseVersionProposalRequest
    {
        /// <summary>
        /// The release (<c>rel_</c>).
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// The version.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// Why that version.
        /// </summary>
        public string Reason { get; set; } = "";
    }
}
