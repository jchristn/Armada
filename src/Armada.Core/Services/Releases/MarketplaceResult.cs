namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// One result of a Marketplace query.
    /// </summary>
    internal sealed class MarketplaceResult
    {
        /// <summary>
        /// The extensions.
        /// </summary>
        public List<MarketplaceExtension>? Extensions { get; set; } = null;
    }
}
