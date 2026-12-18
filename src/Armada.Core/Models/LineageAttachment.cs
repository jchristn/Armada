namespace Armada.Core.Models
{
    /// <summary>
    /// New missions that need a place in a lineage.
    /// </summary>
    public class LineageAttachment
    {
        /// <summary>
        /// Who dispatches them, or null for Armada itself.
        /// </summary>
        public AuthContext? Caller { get; set; } = null;

        /// <summary>
        /// Tenant of the missions.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The person they run for, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The objective they serve, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Where the voyage they join stands, or null.
        /// </summary>
        public LineagePosition? Voyage { get; set; } = null;

        /// <summary>
        /// How many there are.
        /// </summary>
        public int Missions { get; set; } = 1;
    }
}
