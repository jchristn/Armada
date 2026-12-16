namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A new credential with its bearer token, returned once.
    /// </summary>
    public class CredentialCreated
    {
        /// <summary>
        /// Credential id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Bearer token. Shown once; never emailed or stored by the onboarding service.
        /// </summary>
        public string BearerToken { get; set; } = "";
    }
}
