namespace Armada.Server.Responses
{
    using Armada.Core.Enums;

    /// <summary>
    /// Reply to a landing that was retried and succeeded.
    /// </summary>
    public class MissionLandingResult
    {
        /// <summary>
        /// landed, pull_request_open when the pull request waits to be merged, queued when the merge queue lands the work,
        /// or in_progress when a status transition has started landing but has not reached the requested status.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The mission.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Status of the mission after the landing.
        /// </summary>
        public MissionStatusEnum? MissionStatus { get; set; } = null;
    }
}
