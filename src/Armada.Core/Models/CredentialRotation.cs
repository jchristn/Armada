namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What replacing the tokens of a 1.x release did. One call replaces at most
    /// <see cref="CollectionLimits.MaxRequestItems"/>.
    /// </summary>
    public class CredentialRotation
    {
        /// <summary>
        /// Credentials whose old value stopped working. The new values are read with reveal.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<Credential> Rotated { get; set; } = new List<Credential>();

        /// <summary>
        /// Tokens that still have their old value. Call again while it is not zero.
        /// </summary>
        public int Remaining { get; set; } = 0;
    }
}
