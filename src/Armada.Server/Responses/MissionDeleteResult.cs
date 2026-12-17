namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to deleting a mission for good.
    /// </summary>
    public class MissionDeleteResult
    {
        /// <summary>
        /// Always deleted.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The mission.
        /// </summary>
        public string MissionId { get; set; } = "";
    }
}
