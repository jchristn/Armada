namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to deleting a voyage for good.
    /// </summary>
    public class VoyageDeleteResult
    {
        /// <summary>
        /// Always deleted.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The voyage.
        /// </summary>
        public string VoyageId { get; set; } = "";

        /// <summary>
        /// Missions deleted with it.
        /// </summary>
        public int MissionsDeleted { get; set; } = 0;
    }
}
