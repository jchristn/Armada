namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What became of a dismissal.
    /// </summary>
    public sealed class InboxDismissResult
    {
        /// <summary>
        /// Ids of the notices that were dismissed.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page of the inbox")]
        public List<string> Dismissed { get; set; } = new List<string>();

        /// <summary>
        /// Ids that stay: items that are no notice and need an answer, and items that are gone.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page of the inbox")]
        public List<string> Kept { get; set; } = new List<string>();
    }
}
