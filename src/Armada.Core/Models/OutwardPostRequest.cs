namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A post where outsiders read (AG-8.18).
    /// </summary>
    public class OutwardPostRequest
    {
        /// <summary>
        /// What it is.
        /// </summary>
        public OutwardPostKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// The vessel whose repository it goes to.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The number of the issue, pull request or discussion, or the tag of the release.
        /// </summary>
        public string? Target { get; set; } = null;

        /// <summary>
        /// What it says, in Markdown.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// The release it is made for, or null.
        /// </summary>
        public string? ReleaseId { get; set; } = null;
    }
}
