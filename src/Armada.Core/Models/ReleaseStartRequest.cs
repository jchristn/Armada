namespace Armada.Core.Models
{
    /// <summary>
    /// Start the pipeline of a release (AG-8.10), or rehearse one (AG-8.14).
    /// </summary>
    public class ReleaseStartRequest
    {
        /// <summary>
        /// The vessel (<c>vsl_</c>).
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// The employee that prepares and publishes. It holds the Release duty. Null picks the one resolution finds.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Title of the release record.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Whether to stop before the push.
        /// </summary>
        public bool DryRun { get; set; } = false;
    }
}
