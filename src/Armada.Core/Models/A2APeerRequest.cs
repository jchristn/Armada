namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Register a peer, or change one. A field left null keeps its value on a change.
    /// </summary>
    public class A2APeerRequest
    {
        /// <summary>
        /// Name, unique in the tenant.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// What it is.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// The employees it may ask for, by id or name.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Employees { get; set; } = null;

        /// <summary>
        /// The duties it may ask for.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Tasks an hour, 1 to 10000.
        /// </summary>
        public int? TasksPerHour { get; set; } = null;

        /// <summary>
        /// Unfinished tasks at once, 1 to 1000.
        /// </summary>
        public int? TasksAtOnce { get; set; } = null;

        /// <summary>
        /// Tasks a day, 1 to 100000.
        /// </summary>
        public int? TasksPerDay { get; set; } = null;

        /// <summary>
        /// Active or Suspended, on a change.
        /// </summary>
        public A2APeerStateEnum? State { get; set; } = null;

        /// <summary>
        /// Why, for the audit.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
