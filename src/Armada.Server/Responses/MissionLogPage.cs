namespace Armada.Server.Responses
{
    /// <summary>
    /// One page of the log of a mission.
    /// </summary>
    public class MissionLogPage
    {
        /// <summary>
        /// The mission.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// The lines, joined with line feeds. Empty when the mission has no log.
        /// </summary>
        public string Log { get; set; } = "";

        /// <summary>
        /// Lines in this page.
        /// </summary>
        public int Lines { get; set; } = 0;

        /// <summary>
        /// Lines in the log.
        /// </summary>
        public int TotalLines { get; set; } = 0;
    }
}
