namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What the fit check of one slice reads (AG-6.3).
    /// </summary>
    public class SliceFitInput
    {
        /// <summary>
        /// The slice's estimate, or null.
        /// </summary>
        public SliceEstimate? Estimate { get; set; } = null;

        /// <summary>
        /// The employee's envelope that applies, or null.
        /// </summary>
        public EmployeeEnvelope? EmployeeEnvelope { get; set; } = null;

        /// <summary>
        /// The vessel's worker envelope, the repository's ceiling, or null.
        /// </summary>
        public WorkerEnvelope? VesselEnvelope { get; set; } = null;

        /// <summary>
        /// The mission's own envelope, or null.
        /// </summary>
        public WorkerEnvelope? MissionEnvelope { get; set; } = null;

        /// <summary>
        /// Captains the slice may run on, after its target, tier and the employee's routing. Null when they were not read
        /// (a draft checked without captains), which leaves the captain part of the check out.
        /// </summary>
        public List<SliceFitCandidate>? Candidates { get; set; } = null;

        /// <summary>
        /// Why no captain was a candidate, for the reason line, or null.
        /// </summary>
        public string? CandidateNote { get; set; } = null;
    }
}
