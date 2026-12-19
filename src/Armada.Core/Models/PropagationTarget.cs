namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One repository of a propagation: a vessel that uses what was released (AG-8.16).
    /// </summary>
    public class PropagationTarget
    {
        /// <summary>
        /// The propagation.
        /// </summary>
        public string PropagationId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Its name when the propagation opened.
        /// </summary>
        public string VesselName { get; set; } = "";

        /// <summary>
        /// Place in the order, from 0. A repository comes after the ones it depends on.
        /// </summary>
        public int Position { get; set; } = 0;

        /// <summary>
        /// The batch it belongs to, from 0. A batch starts when the one before it has finished.
        /// </summary>
        public int Batch { get; set; } = 0;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public PropagationTargetStateEnum State { get; set; } = PropagationTargetStateEnum.Waiting;

        /// <summary>
        /// Why it was left for a person, or null.
        /// </summary>
        public PropagationHoldReasonEnum? HoldReason { get; set; } = null;

        /// <summary>
        /// What happened, or what holds it, in a sentence.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// What it uses of the release, with the version each manifest asks for.
        /// </summary>
        public string Uses { get; set; } = "";

        /// <summary>
        /// The lineage of its update, caused by the release, or null while it has none.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The fleet action run that dispatched it, or null.
        /// </summary>
        public string? FleetActionRunId { get; set; } = null;

        /// <summary>
        /// The voyage of its update, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it finished, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
