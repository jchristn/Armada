namespace Armada.Core.Models
{
    /// <summary>
    /// A started mission an employee asked for: one unit of its Dispatch parallel limit, with its voyage.
    /// </summary>
    public sealed class DispatchRunningMission
    {
        /// <summary>
        /// Mission id.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Voyage id, or null for a mission outside a voyage.
        /// </summary>
        public string? VoyageId { get; set; } = null;
    }
}
