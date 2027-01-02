namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to purging, repairing or unsticking a dock.
    /// </summary>
    public class DockOperationResult
    {
        /// <summary>
        /// purged, repaired or unstuck; reclaiming when an unstuck dock's worktree is not confirmed removed yet.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The dock.
        /// </summary>
        public string DockId { get; set; } = "";
    }
}
