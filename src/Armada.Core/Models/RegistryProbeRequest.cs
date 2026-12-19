namespace Armada.Core.Models
{
    /// <summary>
    /// Ask a registry about one version (AG-8.9).
    /// </summary>
    public class RegistryProbeRequest
    {
        /// <summary>
        /// The package.
        /// </summary>
        public string Package { get; set; } = "";

        /// <summary>
        /// The version.
        /// </summary>
        public string Version { get; set; } = "";
    }
}
