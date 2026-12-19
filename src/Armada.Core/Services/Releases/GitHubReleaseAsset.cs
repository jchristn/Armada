namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// One file of a GitHub release.
    /// </summary>
    internal sealed class GitHubReleaseAsset
    {
        /// <summary>
        /// Its name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Its digest.
        /// </summary>
        public string? Digest { get; set; } = null;

        /// <summary>
        /// Whether the upload completed.
        /// </summary>
        public string? State { get; set; } = null;
    }
}
