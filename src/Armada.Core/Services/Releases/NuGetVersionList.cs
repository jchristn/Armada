namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// The versions of a NuGet package.
    /// </summary>
    internal sealed class NuGetVersionList
    {
        /// <summary>
        /// The versions, normalized.
        /// </summary>
        public List<string>? Versions { get; set; } = null;
    }
}
