namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What to preview. With nothing set, the preview covers every authority kind.
    /// </summary>
    public class AuthorityPreviewRequest
    {
        /// <summary>
        /// An MCP tool to judge as if the employee called it, or null.
        /// </summary>
        public string? Tool { get; set; } = null;

        /// <summary>
        /// Arguments of that call as JSON text, or null.
        /// </summary>
        public string? Arguments { get; set; } = null;

        /// <summary>
        /// Items to judge as if they were granted already.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityGrantRequest> Drafts { get; set; } = new List<AuthorityGrantRequest>();
    }
}
