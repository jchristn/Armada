namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One guard as it applies to an employee or a lineage: what it counts, the limits in force, how much is used and what a trip does.
    /// </summary>
    public class GuardExplanation
    {
        /// <summary>
        /// The guard. A refusal carries this name in its Guard field.
        /// </summary>
        public GuardEnum Guard { get; set; } = GuardEnum.LineageWork;

        /// <summary>
        /// What it counts.
        /// </summary>
        public string Counts { get; set; } = "";

        /// <summary>
        /// What it does when it trips.
        /// </summary>
        public GuardActionEnum Action { get; set; } = GuardActionEnum.Refuse;

        /// <summary>
        /// Whether a trip also asks the common manager, or a person when there is none.
        /// </summary>
        public bool Escalates { get; set; } = false;

        /// <summary>
        /// Whether reaching the limit trips it. Otherwise going over the limit does.
        /// </summary>
        public bool TripsAtLimit { get; set; } = false;

        /// <summary>
        /// What to do after a trip.
        /// </summary>
        public string Advice { get; set; } = "";

        /// <summary>
        /// Its limits. Empty for Budget until a person sets one.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The limits of one guard")]
        public List<GuardLimitInForce> Limits { get; set; } = new List<GuardLimitInForce>();
    }
}
