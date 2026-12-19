namespace Armada.Core.Models
{
    /// <summary>
    /// A person's answer to a release approval (AG-8.11, AG-8.15).
    /// </summary>
    public class ReleaseAnswerRequest
    {
        /// <summary>
        /// Whether it is approved.
        /// </summary>
        public bool Approve { get; set; } = false;

        /// <summary>
        /// The version picked or typed. Null takes the proposed one. Ignored for a withdrawal.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// What the person wants to say.
        /// </summary>
        public string? Comment { get; set; } = null;
    }
}
