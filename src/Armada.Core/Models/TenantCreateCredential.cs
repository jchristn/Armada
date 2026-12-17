namespace Armada.Core.Models
{
    /// <summary>
    /// The owner's first credential, returned once by tenant creation (2.0.0).
    /// </summary>
    public class TenantCreateCredential
    {
        /// <summary>
        /// Credential id (crd_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Credential name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Bearer token.
        /// </summary>
        public string BearerToken { get; set; } = "";
    }
}
