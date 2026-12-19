namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// One version of an extension at the Marketplace.
    /// </summary>
    internal sealed class MarketplaceVersion
    {
        /// <summary>
        /// The version.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// Its files.
        /// </summary>
        public List<MarketplaceFile>? Files { get; set; } = null;
    }
}
