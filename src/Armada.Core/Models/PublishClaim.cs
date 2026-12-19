namespace Armada.Core.Models
{
    /// <summary>
    /// The answer to a claim on a version (AG-8.13).
    /// </summary>
    public class PublishClaim
    {
        /// <summary>
        /// Whether the release holds the version now.
        /// </summary>
        public bool Held { get; set; } = false;

        /// <summary>
        /// Whether this call made the claim. False when the release held it already.
        /// </summary>
        public bool Created { get; set; } = false;

        /// <summary>
        /// The intent that holds the version, whoever made it.
        /// </summary>
        public PublishIntent Intent { get; set; } = new PublishIntent();

        /// <summary>
        /// What the answer means, for a person.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
