namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One row of the guard decision table.
    /// </summary>
    public class GuardRule
    {
        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; }

        /// <summary>
        /// What it counts and where.
        /// </summary>
        public string Counts { get; }

        /// <summary>
        /// What it does when it trips.
        /// </summary>
        public GuardActionEnum Action { get; }

        /// <summary>
        /// Whether a trip also asks the common manager, or a person when there is none.
        /// </summary>
        public bool Escalates { get; init; } = false;

        /// <summary>
        /// Whether reaching the limit trips it. Otherwise going over the limit does.
        /// </summary>
        public bool TripsAtLimit { get; init; } = false;

        /// <summary>
        /// What to do about a trip, for whoever was refused.
        /// </summary>
        public string Advice { get; init; } = "";

        /// <summary>
        /// Names of its limits under guards in settings.json, the main one first. Empty for the one guard that has no default.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The settings of one guard")]
        public IReadOnlyList<string> Settings { get; init; } = Array.Empty<string>();

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <param name="counts">What it counts and where.</param>
        /// <param name="action">What it does when it trips.</param>
        public GuardRule(GuardEnum guard, string counts, GuardActionEnum action)
        {
            Guard = guard;
            Counts = counts;
            Action = action;
        }

        /// <summary>
        /// Whether a count trips the guard at a limit.
        /// </summary>
        /// <param name="limit">The limit in force.</param>
        /// <param name="used">The count, with the act that is checked.</param>
        /// <returns>True when it trips.</returns>
        public bool Trips(long limit, long used)
        {
            return TripsAtLimit ? used >= limit : used > limit;
        }
    }
}
