namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Body of PUT /api/v1/credentials/{id}/reveal-scope: the whole scope, by secret id or name. An empty list takes the
    /// right away. Setting it is a tenant admin's act from an elevated session, and setting it again confirms a scope that was
    /// suspended.
    /// </summary>
    public class RevealScopeRequest
    {
        /// <summary>
        /// Most secrets one token may name.
        /// </summary>
        public const int MaxSecrets = 100;

        /// <summary>
        /// The secrets, by id (sec_) or name.
        /// </summary>
        [CollectionBound(MaxSecrets)]
        public List<string> Secrets { get; set; } = new List<string>();
    }
}
