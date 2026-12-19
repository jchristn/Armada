namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// One extension at the Marketplace.
    /// </summary>
    internal sealed class MarketplaceExtension
    {
        /// <summary>
        /// Its versions.
        /// </summary>
        public List<MarketplaceVersion>? Versions { get; set; } = null;
    }
}
