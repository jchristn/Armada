namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Why a freeze is released.
    /// </summary>
    public class FreezeReleaseRequest
    {
        /// <summary>
        /// Why, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// What to do with the lineage that a guard froze: let it go on, or close it and cancel its work.
        /// </summary>
        public FreezeReleaseActionEnum Action { get; set; } = FreezeReleaseActionEnum.Release;

        /// <summary>
        /// A higher limit of the guard for this lineage only, or null to allow as much again. Only for a lineage that a guard
        /// froze.
        /// </summary>
        public long? Limit { get; set; } = null;
    }
}
