namespace Armada.Onboarding.Models
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// The signed-in state the portal renders from.
    /// </summary>
    public class SessionInfo
    {
        /// <summary>
        /// Whether a session exists.
        /// </summary>
        public bool SignedIn { get; set; } = false;

        /// <summary>
        /// Whether it is a staff session.
        /// </summary>
        public bool IsStaff { get; set; } = false;

        /// <summary>
        /// CSRF token to send as X-CSRF-Token on state-changing requests.
        /// </summary>
        public string? CsrfToken { get; set; } = null;

        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// First name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// Last name.
        /// </summary>
        public string? LastName { get; set; } = null;

        /// <summary>
        /// Admiral user id.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string? TenantName { get; set; } = null;

        /// <summary>
        /// Tenant admin.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Account id.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Account state.
        /// </summary>
        public AccountStateEnum? AccountState { get; set; } = null;

        /// <summary>
        /// URL of the Admiral to enter in the app and Harbor.
        /// </summary>
        public string? AdmiralUrl { get; set; } = null;

        /// <summary>
        /// Plan.
        /// </summary>
        public string? PlanName { get; set; } = null;

        /// <summary>
        /// Subscription status.
        /// </summary>
        public SubscriptionStatusEnum? SubscriptionStatus { get; set; } = null;

        /// <summary>
        /// Signed in while the tenant is not active: only billing, data, plans and support work.
        /// </summary>
        public bool Restricted { get; set; } = false;

        /// <summary>
        /// A payment failed and the account is in its grace period.
        /// </summary>
        public bool PaymentWarning { get; set; } = false;

        /// <summary>
        /// Why the tenant is suspended or pending deletion (the Admiral tenant's StateReason), when known.
        /// </summary>
        public string? StateReason { get; set; } = null;
    }
}
