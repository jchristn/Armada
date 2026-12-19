namespace Armada.Core.Models
{
    /// <summary>
    /// One file, or one platform of a container image, that a registry holds for a version (AG-8.9).
    /// </summary>
    public class RegistryFile
    {
        /// <summary>
        /// Name of the file or of the platform.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Its digest in the form of the kind, or null when the registry reports none.
        /// </summary>
        public string? Digest { get; set; } = null;
    }
}
