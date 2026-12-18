namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The secrets a personal token may reveal: GET and PUT /api/v1/credentials/{id}/reveal-scope (AG-4.2).
    /// </summary>
    public class RevealScope
    {
        /// <summary>
        /// The token.
        /// </summary>
        public string CredentialId { get; set; } = "";

        /// <summary>
        /// One row for each secret it may reveal.
        /// </summary>
        [CollectionBound(RevealScopeRequest.MaxSecrets)]
        public List<SecretRevealScope> Secrets { get; set; } = new List<SecretRevealScope>();
    }
}
