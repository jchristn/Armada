namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// What an npm registry holds of a package.
    /// </summary>
    internal sealed class NpmPackument
    {
        /// <summary>
        /// The versions.
        /// </summary>
        public Dictionary<string, NpmVersion>? Versions { get; set; } = null;

        /// <summary>
        /// When each version was published. It keeps versions that were unpublished.
        /// </summary>
        public Dictionary<string, object?>? Time { get; set; } = null;
    }
}
