namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Which memories a read may return (AG-5.1): tenant memories, and the notes of the employees named per scope. Built by
    /// <see cref="Armada.Core.Services.EmployeeMemoryService"/>, never taken from a request.
    /// </summary>
    public sealed class MemoryReach
    {
        /// <summary>
        /// Whether tenant memories are included, under their own visibility.
        /// </summary>
        public bool Tenant { get; set; } = false;

        /// <summary>
        /// Employees whose own notes are included.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "A filter built by the server")]
        public List<string> Employee { get; set; } = new List<string>();

        /// <summary>
        /// Managers whose team notes are included.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "A filter built by the server: one per level of management")]
        public List<string> Team { get; set; } = new List<string>();

        /// <summary>
        /// Root executives whose organization notes are included.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "A filter built by the server: the roots of the tree")]
        public List<string> Organization { get; set; } = new List<string>();

        /// <summary>
        /// Only tenant memories, as the 1.x routes return.
        /// </summary>
        public static MemoryReach TenantOnly => new MemoryReach { Tenant = true };
    }
}
