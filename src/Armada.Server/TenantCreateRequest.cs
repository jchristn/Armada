namespace Armada.Server
{
    using Armada.Core.Models;

    /// <summary>
    /// Optional fields of a <c>POST /api/v1/tenants</c> body beyond <see cref="Armada.Core.Models.TenantMetadata"/>.
    /// </summary>
    public class TenantCreateRequest : TenantMetadata
    {
        /// <summary>
        /// Password for the tenant's seeded admin account (<c>admin@armada</c>). When omitted the server generates a
        /// random password and returns it once in the response. Must be at least
        /// <see cref="Armada.Core.Models.PasswordChangeRequest.MinimumLength"/> characters and not the default password.
        /// Ignored when <see cref="Owner"/> is set.
        /// </summary>
        public string? AdminPassword { get; set; }

        /// <summary>
        /// The tenant's first user, created as tenant admin instead of the seeded <c>admin@armada</c> (2.0.0).
        /// </summary>
        public TenantOwnerRequest? Owner { get; set; }

        /// <summary>
        /// With <see cref="Owner"/>, also create the owner's first credential and return its bearer token once (2.0.0).
        /// </summary>
        public bool CreateCredential { get; set; }

        /// <summary>
        /// Name of that credential (2.0.0); defaults to "Credential for &lt;email&gt;".
        /// </summary>
        public string? CredentialName { get; set; }
    }
}
