namespace Armada.Server.Mcp
{
    using System;

    /// <summary>
    /// Arguments for approve_mission_review and deny_mission_review.
    /// </summary>
    public class MissionReviewArgs
    {
        #region Public-Members

        /// <summary>Mission ID (msn_ prefix).</summary>
        public string MissionId { get; set; } = "";

        /// <summary>Reviewer comment; on a deny it is added to the retried stage's instructions.</summary>
        public string? Comment { get; set; } = null;

        /// <summary>
        /// When the review that was read was asked for, the ReviewRequestedUtc of the mission, or null. When the stage ran
        /// again since, the decision is refused with the code Stale and nothing is applied.
        /// </summary>
        public DateTime? SeenReviewUtc { get; set; } = null;

        /// <summary>Approve with conditions: the comment becomes guidance for the following stages.</summary>
        public bool Conditional { get; set; } = false;

        /// <summary>Deny action override: RetryStage or FailPipeline; null uses the stage's configured action.</summary>
        public string? Action { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public MissionReviewArgs()
        {
        }

        #endregion
    }
}
