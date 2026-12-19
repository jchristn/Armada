namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What scaffolding a vessel did.
    /// </summary>
    public class VesselScaffoldResult
    {
        /// <summary>
        /// Registered, Scaffolding, Proposed or Refused.
        /// </summary>
        public VesselScaffoldOutcomeEnum Outcome { get; set; } = VesselScaffoldOutcomeEnum.Refused;

        /// <summary>
        /// The scaffold record, unless the request was refused or proposed.
        /// </summary>
        public VesselScaffold? Scaffold { get; set; } = null;

        /// <summary>
        /// The registered vessel, when it is registered.
        /// </summary>
        public Vessel? Vessel { get; set; } = null;

        /// <summary>
        /// The proposal a person decides on, when the caller's authority did not cover it.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// The authority decision, for an employee, or null.
        /// </summary>
        public AuthorityDecision? Decision { get; set; } = null;

        /// <summary>
        /// Why it was refused.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Problems { get; set; } = new List<string>();

        /// <summary>
        /// One sentence that says what happened.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
