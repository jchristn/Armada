namespace Armada.Client.Models
{
    using System;

    /// <summary>
    /// Request to approve a mission review.
    /// </summary>
    public class MissionReviewApproveRequest
    {
        #region Public-Members

        /// <summary>
        /// Reviewer comment, or null.
        /// </summary>
        public string? Comment { get; set; } = null;

        /// <summary>
        /// When the review that was read was asked for, the ReviewRequestedUtc of the mission, or null. When the stage ran
        /// again since, the decision is refused with the code Stale and nothing is applied.
        /// </summary>
        public DateTime? SeenReviewUtc { get; set; } = null;

        /// <summary>
        /// True for a conditional approval.
        /// </summary>
        public bool? Conditional { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public MissionReviewApproveRequest()
        {
        }

        #endregion
    }
}
