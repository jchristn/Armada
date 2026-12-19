namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// A release of a GitHub repository.
    /// </summary>
    internal sealed class GitHubReleaseAnswer
    {
        /// <summary>
        /// Its files.
        /// </summary>
        public List<GitHubReleaseAsset>? Assets { get; set; } = null;
    }
}
