namespace Armada.Core.Models
{
    /// <summary>
    /// The first user of a tenant created by POST /api/v1/tenants with Owner (1.8.0). The owner is a tenant admin.
    /// </summary>
    public class TenantOwnerRequest
    {
        /// <summary>Email (required).</summary>
        public string? Email { get; set; } = null;

        /// <summary>First name.</summary>
        public string? FirstName { get; set; } = null;

        /// <summary>Last name.</summary>
        public string? LastName { get; set; } = null;

        /// <summary>Password, at least 8 characters, not the default password (required).</summary>
        public string? Password { get; set; } = null;
    }
}
