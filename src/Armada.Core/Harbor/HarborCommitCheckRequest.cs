namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Asks a Harbor to look through commits, before they are pushed or merged, for the values of secrets that it can read. The
    /// request names the secrets and never carries a value, and neither does the answer.
    /// </summary>
    public class HarborCommitCheckRequest : HarborMessage
    {
        /// <summary>Identifier of the request.</summary>
        public string RequestId { get; set; } = Guid.NewGuid().ToString("N");

        /// <summary>Tenant of the secrets.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>The commits, in a repository on the Harbor.</summary>
        public CommitSecretRange Range { get; set; } = new CommitSecretRange();

        /// <summary>The secrets, by reference.</summary>
        public List<SecretReference> Secrets { get; set; } = new List<SecretReference>();
    }
}
