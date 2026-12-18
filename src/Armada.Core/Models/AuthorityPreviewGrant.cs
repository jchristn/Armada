namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// One authority item of a preview line, with what it is limited to.
    /// </summary>
    public class AuthorityPreviewGrant
    {
        /// <summary>
        /// Authority item, or null for a draft.
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Limits, each a sentence of its own. Empty means no limit.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityPreviewLimit> Limits { get; set; } = new List<AuthorityPreviewLimit>();
    }
}
