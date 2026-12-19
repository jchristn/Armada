namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The runs of a reviewer battery. Each is an ordinary battery run; read it with GET /api/v1/battery/runs/{id}.
    /// </summary>
    public class ReviewerBatteryResult
    {
        /// <summary>
        /// Whether this is only a preview, in which case nothing runs.
        /// </summary>
        public bool Preview { get; set; } = false;

        /// <summary>
        /// Reviews each run makes: the review tasks of the packs times the run count.
        /// </summary>
        public int ReviewsPerRun { get; set; } = 0;

        /// <summary>
        /// Each employee on each captain.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ReviewerBatteryRun> Runs { get; set; } = new List<ReviewerBatteryRun>();
    }
}
