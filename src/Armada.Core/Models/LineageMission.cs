namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One mission of a lineage.
    /// </summary>
    public class LineageMission
    {
        /// <summary>
        /// Mission id (msn_).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Status.
        /// </summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.Pending;

        /// <summary>
        /// Employee that does it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Voyage id, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Hand-offs from the root.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Delegations from the root.
        /// </summary>
        public int Depth { get; set; } = 0;

        /// <summary>
        /// When it was created (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
