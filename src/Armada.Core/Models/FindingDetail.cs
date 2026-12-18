namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A finding with its history, oldest step first.
    /// </summary>
    public class FindingDetail
    {
        /// <summary>
        /// The finding.
        /// </summary>
        public Finding Finding { get; set; } = new Finding();

        /// <summary>
        /// Its history, at most 200 steps, oldest first.
        /// </summary>
        [CollectionBound(FindingService.MaxEvents)]
        public List<FindingEvent> Events { get; set; } = new List<FindingEvent>();
    }
}
