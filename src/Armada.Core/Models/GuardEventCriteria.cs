namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the guard event list.
    /// </summary>
    public class GuardEventCriteria
    {
        /// <summary>
        /// Trips of this guard.
        /// </summary>
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// Trips in this lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Trips under this root.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Trips of this organization.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The trip that placed this freeze, or null for any.
        /// </summary>
        public string? FreezeId { get; set; } = null;
    }
}
