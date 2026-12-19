namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments of the release tools.
    /// </summary>
    public class ReleaseToolArgs
    {
        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// The release.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// The employee that would publish.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The version.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// Why.
        /// </summary>
        public string Reason { get; set; } = "";

        /// <summary>
        /// The publish intent.
        /// </summary>
        public string IntentId { get; set; } = "";
    }
}
