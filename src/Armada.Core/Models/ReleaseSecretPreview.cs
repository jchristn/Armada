namespace Armada.Core.Models
{
    /// <summary>
    /// One secret a release would deliver (AG-8.14), by name.
    /// </summary>
    public class ReleaseSecretPreview
    {
        /// <summary>
        /// The registry.
        /// </summary>
        public string RegistryId { get; set; } = "";

        /// <summary>
        /// Name of the secret.
        /// </summary>
        public string? SecretName { get; set; } = null;

        /// <summary>
        /// The variable it is delivered in, or null when Armada pushes itself.
        /// </summary>
        public string? Variable { get; set; } = null;

        /// <summary>
        /// What else the key could touch.
        /// </summary>
        public string? KeyReach { get; set; } = null;

        /// <summary>
        /// Whether the employee holds a grant for it.
        /// </summary>
        public bool Granted { get; set; } = false;
    }
}
