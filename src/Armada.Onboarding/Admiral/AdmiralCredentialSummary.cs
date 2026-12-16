namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// Credential returned by tenant creation.
    /// </summary>
    public class AdmiralCredentialSummary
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
        /// Bearer token.
        /// </summary>
        public string? BearerToken { get; set; } = null;
    }
}
