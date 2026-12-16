namespace Armada.Core.Models
{
    /// <summary>
    /// Body of POST /api/v1/users/verify-password (1.8.0, sysadmin only).
    /// </summary>
    public class PasswordVerifyRequest
    {
        /// <summary>Tenant id.</summary>
        public string? TenantId { get; set; } = null;

        /// <summary>Email.</summary>
        public string? Email { get; set; } = null;

        /// <summary>Password to check.</summary>
        public string? Password { get; set; } = null;
    }
}
