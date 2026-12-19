namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/battery/reviewer-runs (run_reviewer_battery): measure which seeded defects the verifying employees catch,
    /// on each captain they use.
    /// </summary>
    public class ReviewerBatteryRequest
    {
        /// <summary>
        /// Verifying employees to measure, by id or name. Empty measures every one of the tenant.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Employees { get; set; } = new List<string>();

        /// <summary>
        /// Captains to measure them on. Empty takes the captains each employee uses: its default captain, the captains its priorities
        /// name, and the captains in its track record.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> CaptainIds { get; set; } = new List<string>();

        /// <summary>
        /// Packs with review tasks. Empty takes the pack review.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Packs { get; set; } = new List<string>();

        /// <summary>
        /// Runs of each task, 1 to 10. Default 3.
        /// </summary>
        public int? RunCount { get; set; } = null;

        /// <summary>
        /// Create the fixture vessel of a pack when there is none.
        /// </summary>
        public bool CreateFixtureVessel { get; set; } = false;

        /// <summary>
        /// Only say which runs it would start. Nothing runs.
        /// </summary>
        public bool Preview { get; set; } = false;
    }
}
