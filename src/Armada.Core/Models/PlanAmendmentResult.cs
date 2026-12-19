namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What an amendment changed.
    /// </summary>
    public class PlanAmendmentResult
    {
        /// <summary>
        /// The finding, now answered as Fixed.
        /// </summary>
        public Finding Finding { get; set; } = new Finding();

        /// <summary>
        /// Missions whose instructions changed (msn_), every stage of each slice.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> ChangedMissionIds { get; set; } = new List<string>();
    }
}
