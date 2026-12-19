namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;

    /// <summary>
    /// What the Visual Studio Code Marketplace answered to a query.
    /// </summary>
    internal sealed class MarketplaceAnswer
    {
        /// <summary>
        /// The results.
        /// </summary>
        public List<MarketplaceResult>? Results { get; set; } = null;
    }
}
