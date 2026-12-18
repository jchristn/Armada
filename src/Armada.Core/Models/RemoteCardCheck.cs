namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What a fetch of an Agent Card found.
    /// </summary>
    public class RemoteCardCheck
    {
        /// <summary>
        /// The card as served.
        /// </summary>
        public string Json { get; set; } = String.Empty;

        /// <summary>
        /// Its entity tag, or null.
        /// </summary>
        public string? ETag { get; set; } = null;

        /// <summary>
        /// Whether the agent answered that the card held now is unchanged.
        /// </summary>
        public bool NotModified { get; set; } = false;

        /// <summary>
        /// Whether it carries a signature.
        /// </summary>
        public bool Signed { get; set; } = false;

        /// <summary>
        /// Whether a signature was verified with a trusted key.
        /// </summary>
        public bool Verified { get; set; } = false;

        /// <summary>
        /// Why a signature did not verify, or null.
        /// </summary>
        public string? SignatureError { get; set; } = null;
    }
}
