namespace Armada.Onboarding.Admiral
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A successful Admiral sign-in.
    /// </summary>
    public class AdmiralSignIn
    {
        /// <summary>
        /// Admiral session token (X-Token).
        /// </summary>
        public string Token { get; set; } = "";

        /// <summary>
        /// Token expiry.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// True when the password was right but the tenant is suspended or pending deletion, so the Admiral issued no
        /// token (its 403 answer).
        /// </summary>
        public bool TenantBlocked { get; set; } = false;

        /// <summary>
        /// The tenant's state when <see cref="TenantBlocked"/>.
        /// </summary>
        public AdmiralTenantStateEnum? AccountState { get; set; } = null;

        /// <summary>
        /// The tenant's state reason when <see cref="TenantBlocked"/>.
        /// </summary>
        public string? StateReason { get; set; } = null;
    }
}
