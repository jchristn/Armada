namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The work in the reach of a freeze.
    /// </summary>
    public class FreezeWork
    {
        /// <summary>
        /// Pieces of work that do not start, or do not land, until the release.
        /// </summary>
        public int HeldCount { get; set; } = 0;

        /// <summary>
        /// Pieces of work that run now. A freeze with cancel stops them.
        /// </summary>
        public int RunningCount { get; set; } = 0;

        /// <summary>
        /// The held work, at most 100.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The first 100; the counts say how many there are")]
        public List<FreezableWorkItem> Held { get; set; } = new List<FreezableWorkItem>();

        /// <summary>
        /// The running work, at most 100.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The first 100; the counts say how many there are")]
        public List<FreezableWorkItem> Running { get; set; } = new List<FreezableWorkItem>();
    }
}
