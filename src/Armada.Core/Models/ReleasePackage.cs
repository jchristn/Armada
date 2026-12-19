namespace Armada.Core.Models
{
    /// <summary>
    /// One file a release publishes (AG-8.10): what was built, its hashes and the registry it goes to.
    /// </summary>
    public class ReleasePackage
    {
        /// <summary>
        /// The release.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// Order, which is the order of the pushes.
        /// </summary>
        public int Ordinal { get; set; } = 0;

        /// <summary>
        /// The registry.
        /// </summary>
        public string RegistryId { get; set; } = "";

        /// <summary>
        /// The package.
        /// </summary>
        public string Package { get; set; } = "";

        /// <summary>
        /// File that was built.
        /// </summary>
        public string FileName { get; set; } = "";

        /// <summary>
        /// The stored file (<c>atf_</c>).
        /// </summary>
        public string? ArtifactId { get; set; } = null;

        /// <summary>
        /// SHA-256 of the file.
        /// </summary>
        public string? Sha256 { get; set; } = null;

        /// <summary>
        /// Digest in the form the registry reports.
        /// </summary>
        public string? Digest { get; set; } = null;

        /// <summary>
        /// Size in bytes.
        /// </summary>
        public int SizeBytes { get; set; } = 0;

        /// <summary>
        /// The publish intent.
        /// </summary>
        public string? PublishIntentId { get; set; } = null;

        /// <summary>
        /// Whether the Judge passed this file.
        /// </summary>
        public bool Verified { get; set; } = false;
    }
}
