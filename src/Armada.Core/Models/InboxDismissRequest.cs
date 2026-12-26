namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Which items of the inbox to dismiss.
    /// </summary>
    public sealed class InboxDismissRequest
    {
        /// <summary>
        /// Ids of notices and failures (background tasks, merges, landings, missions, deployments), at most 1000. Empty dismisses every notice the caller has now, and no failure.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page of the inbox")]
        public List<string> Ids { get; set; } = new List<string>();
    }
}
