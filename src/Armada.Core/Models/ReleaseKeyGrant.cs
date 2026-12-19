namespace Armada.Core.Models
{
    /// <summary>
    /// How an employee gets the key of a registry (AG-8.12). It holds names and never a value.
    /// </summary>
    public class ReleaseKeyGrant
    {
        /// <summary>
        /// What is missing, or null when a grant reaches the registry and the vessel.
        /// </summary>
        public string? Problem { get; set; } = null;

        /// <summary>
        /// Whether the only problem is that the key expired. The grant itself is in order then.
        /// </summary>
        public bool KeyExpired { get; set; } = false;

        /// <summary>
        /// The grant.
        /// </summary>
        public string? GrantId { get; set; } = null;

        /// <summary>
        /// Name of the secret.
        /// </summary>
        public string? SecretName { get; set; } = null;

        /// <summary>
        /// The environment variable the value is delivered in, or null when Armada pushes itself.
        /// </summary>
        public string? Variable { get; set; } = null;

        /// <summary>
        /// Whether the variable holds the path of a file with the value.
        /// </summary>
        public bool FilePath { get; set; } = false;

        /// <summary>
        /// Whether Armada pushes itself, so the captain never holds the key.
        /// </summary>
        public bool Brokered { get; set; } = false;

        /// <summary>
        /// What else the key could touch at the registry, as the person who granted it entered it.
        /// </summary>
        public string? KeyReach { get; set; } = null;
    }
}
