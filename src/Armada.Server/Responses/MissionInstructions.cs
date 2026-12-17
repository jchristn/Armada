namespace Armada.Server.Responses
{
    /// <summary>
    /// The instruction file written for the captain of a mission.
    /// </summary>
    public class MissionInstructions
    {
        /// <summary>
        /// The mission.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Name of the file, which depends on the runtime.
        /// </summary>
        public string FileName { get; set; } = "";

        /// <summary>
        /// Text of the file.
        /// </summary>
        public string Content { get; set; } = "";
    }
}
