namespace Armada.Core.Services.Pricing
{
    /// <summary>
    /// One priced model in the rate catalog: its Weathertop provider and model id and the rate version in effect when the
    /// catalog was fetched.
    /// </summary>
    public class PricingModelEntry
    {
        #region Public-Members

        /// <summary>
        /// Weathertop provider id, lower case.
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// Weathertop model id.
        /// </summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// Whether the provider deprecated the model.
        /// </summary>
        public bool Deprecated { get; set; } = false;

        /// <summary>
        /// The rate version in effect when the catalog was fetched.
        /// </summary>
        public PricingRateVersion Current { get; set; } = new PricingRateVersion();

        #endregion
    }
}
