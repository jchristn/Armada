namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;
    /// <summary>Capture union: queued receipt, or the original paged passive observations.</summary>
    public class UsageCaptureResult : UsageCaptureReceipt
    {
        /// <summary>Initialize the passive variant; active receipts deserialize Status as Queued.</summary>
        public UsageCaptureResult() { Status = "Passive"; }

        /// <summary>Passive observations; null for queued active captures.</summary>
        [CollectionBound(100)]
        public List<UsageSnapshotView>? Objects { get; set; }
        /// <summary>Most groups the passive page could hold.</summary>
        public int? MaxResults { get; set; }
        /// <summary>Passive groups passed over, or null when a token placed the page.</summary>
        public int? Skip { get; set; }
        /// <summary>Token of the next passive page, or null when no group follows.</summary>
        public string? ContinuationToken { get; set; }
        /// <summary>Passive matching group count.</summary>
        public long TotalRecords { get; set; }
    }
}
