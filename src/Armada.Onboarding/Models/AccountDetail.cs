namespace Armada.Onboarding.Models
{
    using System.Collections.Generic;
    using Armada.Onboarding.Admiral;

    /// <summary>
    /// Account with subscription, usage and recent audit entries.
    /// </summary>
    public class AccountDetail : Account
    {
        /// <summary>
        /// Subscription.
        /// </summary>
        public SubscriptionView? Subscription { get; set; } = null;

        /// <summary>
        /// Usage from the Admiral.
        /// </summary>
        public TenantUsage? Usage { get; set; } = null;

        /// <summary>
        /// Recent audit entries.
        /// </summary>
        public List<AuditEntry> AuditEntries { get; set; } = new List<AuditEntry>();
    }
}
