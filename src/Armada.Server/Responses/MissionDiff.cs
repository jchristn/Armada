namespace Armada.Server.Responses
{
    /// <summary>
    /// The changes of a mission.
    /// </summary>
    public class MissionDiff
    {
        /// <summary>
        /// The mission.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Branch of the mission, or empty.
        /// </summary>
        public string Branch { get; set; } = "";

        /// <summary>
        /// Unified diff.
        /// </summary>
        public string Diff { get; set; } = "";
    }
}
