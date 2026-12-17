namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to purging, repairing or unsticking a dock.
    /// </summary>
    public class DockOperationResult
    {
        /// <summary>
        /// purged, repaired or unstuck.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The dock.
        /// </summary>
        public string DockId { get; set; } = "";
    }
}
