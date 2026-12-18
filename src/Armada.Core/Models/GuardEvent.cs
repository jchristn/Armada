namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One trip of a guard.
    /// </summary>
    public class GuardEvent
    {
        /// <summary>
        /// Guard event id (gev_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.GuardEventIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.LineageWork;

        /// <summary>
        /// What it did.
        /// </summary>
        public GuardActionEnum Action { get; set; } = GuardActionEnum.Refuse;

        /// <summary>
        /// Lineage that tripped it, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Root of that lineage, or null.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Executive of the organization that tripped it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Freeze it placed, or null.
        /// </summary>
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// The limit in force.
        /// </summary>
        public long Limit { get; set; } = 0;

        /// <summary>
        /// How much was used.
        /// </summary>
        public long Used { get; set; } = 0;

        /// <summary>
        /// What happened, in a sentence.
        /// </summary>
        public string Detail { get; set; } = "";

        /// <summary>
        /// When it tripped (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
