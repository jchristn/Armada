namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A freeze with the work it holds.
    /// </summary>
    public class FreezeDetail
    {
        /// <summary>
        /// The freeze.
        /// </summary>
        public Freeze Freeze { get; set; } = new Freeze();

        /// <summary>
        /// The work it holds. Empty once it is released.
        /// </summary>
        public FreezeWork Work { get; set; } = new FreezeWork();

        /// <summary>
        /// Runs that did not confirm they stopped. The health check tries them again while the freeze holds.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "At most one per run that did not stop")]
        public List<string> Failures { get; set; } = new List<string>();
    }
}
