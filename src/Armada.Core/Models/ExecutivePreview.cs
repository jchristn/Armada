namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What an executive that does not exist yet could do without asking, with the captains it could run on.
    /// </summary>
    public class ExecutivePreview : AuthorityPreview
    {
        /// <summary>
        /// The authority that creating it would grant, the starting point written out. Send it back as Authority, without a
        /// starting point, to change single items.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityGrantRequest> Authority { get; set; } = new List<AuthorityGrantRequest>();

        /// <summary>
        /// Captains it could run on.
        /// </summary>
        public ExecutiveCaptains Captains { get; set; } = new ExecutiveCaptains();
    }
}
