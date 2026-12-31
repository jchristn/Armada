namespace Armada.Core.Services.Routing
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Where a mission goes after <see cref="DispatchRouter"/> read it.
    /// </summary>
    public class DispatchRoute
    {
        /// <summary>
        /// What to tell the caller, or null when there is nothing to say.
        /// </summary>
        public RoutingAdvice? Advice { get; set; } = null;

        /// <summary>
        /// The duty the mission is dispatched with instead of its default, or null to leave it alone.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The stages of a rerouted mission that needs a review: the work, then a Judge. Empty for one stage.
        /// </summary>
        public List<PipelineStage> Stages { get; set; } = new List<PipelineStage>();

        /// <summary>
        /// The review stage, or null.
        /// </summary>
        public PipelineStage? Review
        {
            get { return Stages.Count < 2 ? null : Stages.Last(); }
        }
    }
}
