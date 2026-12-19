namespace Armada.Core.Harbor
{
    using System.Collections.Generic;

    /// <summary>
    /// The file a Harbor keeps its secrets in (AG-8.33).
    /// </summary>
    public class HostSecretFile
    {
        /// <summary>
        /// The secrets, with ciphertext values.
        /// </summary>
        public List<HostSecretRecord> Secrets { get; set; } = new List<HostSecretRecord>();

        /// <summary>
        /// Reveals the Admiral has not recorded yet.
        /// </summary>
        public List<HarborHeldSecretReveal> Reveals { get; set; } = new List<HarborHeldSecretReveal>();
    }
}
