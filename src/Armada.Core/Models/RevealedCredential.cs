namespace Armada.Core.Models
{
    /// <summary>
    /// The value of a stored token, read back once.
    /// </summary>
    public class RevealedCredential
    {
        /// <summary>
        /// Id of the reveal that was recorded.
        /// </summary>
        public string RevealId { get; set; } = "";

        /// <summary>
        /// Credential.
        /// </summary>
        public string CredentialId { get; set; } = "";

        /// <summary>
        /// Its value.
        /// </summary>
        public string BearerToken { get; set; } = "";
    }
}
