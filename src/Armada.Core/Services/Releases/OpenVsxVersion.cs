namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// One version of an extension at an Open VSX registry.
    /// </summary>
    internal sealed class OpenVsxVersion
    {
        /// <summary>
        /// Addresses of its files by kind.
        /// </summary>
        public Dictionary<string, string>? Files { get; set; } = null;
    }
}
