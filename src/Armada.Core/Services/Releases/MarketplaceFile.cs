namespace Armada.Core.Services.Releases
{
    /// <summary>
    /// One file of an extension at the Marketplace.
    /// </summary>
    internal sealed class MarketplaceFile
    {
        /// <summary>
        /// What the file is.
        /// </summary>
        public string AssetType { get; set; } = "";

        /// <summary>
        /// Its address.
        /// </summary>
        public string Source { get; set; } = "";
    }
}
