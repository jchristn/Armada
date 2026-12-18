namespace Armada.Helm.Infrastructure
{
    using System;

    /// <summary>
    /// The harness token this machine's harness entries act with, as kept in the credential store.
    /// </summary>
    public sealed class HarnessTokenRecord
    {
        /// <summary>
        /// Token value.
        /// </summary>
        public string Token { get; set; } = String.Empty;

        /// <summary>
        /// Id (crd_) of the credential, or null when the token was given with --token.
        /// </summary>
        public string? CredentialId { get; set; } = null;

        /// <summary>
        /// Id (usr_) of the person it acts as, or null when the token was given with --token.
        /// </summary>
        public string? UserId { get; set; } = null;
    }
}
