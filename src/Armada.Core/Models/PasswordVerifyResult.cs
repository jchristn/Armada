namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Result of POST /api/v1/users/verify-password (1.8.0). The password is checked whatever the tenant's state, so
    /// the onboarding portal can sign in the owner of a suspended tenant to pay or export.
    /// </summary>
    public class PasswordVerifyResult
    {
        /// <summary>Whether the user exists, is active, and the password matches.</summary>
        public bool Valid { get; set; } = false;

        /// <summary>User id when valid.</summary>
        public string? UserId { get; set; } = null;

        /// <summary>Email when valid.</summary>
        public string? Email { get; set; } = null;

        /// <summary>First name when valid.</summary>
        public string? FirstName { get; set; } = null;

        /// <summary>Last name when valid.</summary>
        public string? LastName { get; set; } = null;

        /// <summary>Whether the user is a tenant admin (or global admin).</summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>The tenant's lifecycle state when valid.</summary>
        public TenantStateEnum? TenantState { get; set; } = null;

        /// <summary>The tenant's Active flag when valid.</summary>
        public bool? TenantActive { get; set; } = null;
    }
}
