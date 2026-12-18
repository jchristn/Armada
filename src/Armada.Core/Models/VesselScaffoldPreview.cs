namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What scaffolding a vessel would do, without doing it.
    /// </summary>
    public class VesselScaffoldPreview
    {
        /// <summary>
        /// Registered, Scaffolding, Proposed or Refused.
        /// </summary>
        public VesselScaffoldOutcomeEnum Outcome { get; set; } = VesselScaffoldOutcomeEnum.Refused;

        /// <summary>
        /// The request as it would run: trimmed, with its defaults.
        /// </summary>
        public VesselScaffoldRequest Request { get; set; } = new VesselScaffoldRequest();

        /// <summary>
        /// Where the repository would be created: GitHub, or Local for bare repositories on the Admiral.
        /// </summary>
        public string? Host { get; set; } = null;

        /// <summary>
        /// The remote the repository would have.
        /// </summary>
        public string? RemoteUrl { get; set; } = null;

        /// <summary>
        /// The CreateVessel item that allows it, for an employee, or null.
        /// </summary>
        public string? AuthorityItemId { get; set; } = null;

        /// <summary>
        /// The authority decision, for an employee, or null.
        /// </summary>
        public AuthorityDecision? Decision { get; set; } = null;

        /// <summary>
        /// Why it would be refused, or why it would become a proposal.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Problems { get; set; } = new List<string>();

        /// <summary>
        /// One sentence that says what would happen.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
