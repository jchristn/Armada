namespace Armada.Core.Services.Pricing
{
    /// <summary>
    /// A recorded model id matched to a Weathertop model.
    /// </summary>
    public class PricingModelMatch
    {
        #region Public-Members

        /// <summary>
        /// Weathertop model id.
        /// </summary>
        public string Model { get; set; } = string.Empty;

        /// <summary>
        /// Rule that matched.
        /// </summary>
        public PricingModelMatchRuleEnum Rule { get; set; } = PricingModelMatchRuleEnum.Exact;

        #endregion
    }
}
