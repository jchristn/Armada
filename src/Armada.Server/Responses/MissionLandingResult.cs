namespace Armada.Server.Responses
{
    using Armada.Core.Enums;

    /// <summary>
    /// Reply to a landing that was retried and succeeded.
    /// </summary>
    public class MissionLandingResult
    {
        /// <summary>
        /// Always landed.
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
