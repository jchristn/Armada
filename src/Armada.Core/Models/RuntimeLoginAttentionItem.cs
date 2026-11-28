namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One runtime login that needs an operator, with the reason, for the summary route. Not thread safe.
    /// </summary>
    public class RuntimeLoginAttentionItem
    {
        /// <summary>
        /// The login (account email per <c>RuntimeLogins.IdentityDisplay</c>; never a credential).
        /// </summary>
        public RuntimeLoginSummary Login { get; set; } = new RuntimeLoginSummary();

        /// <summary>
        /// Why it needs attention.
        /// </summary>
        public RuntimeLoginAttentionEnum Reason { get; set; } = RuntimeLoginAttentionEnum.SignedOut;

        /// <summary>
        /// When the sign-in expires (UTC), or null when unknown.
        /// </summary>
        public DateTime? LoginExpiresUtc { get; set; } = null;
    }
}
