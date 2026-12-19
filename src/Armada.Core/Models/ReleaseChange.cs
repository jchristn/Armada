namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One change since the last release (AG-8.11).
    /// </summary>
    public class ReleaseChange
    {
        /// <summary>
        /// Breaking, Feature, Fix or Other.
        /// </summary>
        public ReleaseApprovalLineKindEnum Kind { get; set; } = ReleaseApprovalLineKindEnum.Other;

        /// <summary>
        /// First line of the commit message.
        /// </summary>
        public string Subject { get; set; } = "";

        /// <summary>
        /// The commit.
        /// </summary>
        public string CommitHash { get; set; } = "";
    }
}
