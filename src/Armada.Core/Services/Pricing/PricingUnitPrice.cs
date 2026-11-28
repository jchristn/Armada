namespace Armada.Core.Services.Pricing
{
    using System;

    /// <summary>
    /// A parsed price: <see cref="Price"/> US dollars per <see cref="Per"/> units.
    /// </summary>
    public class PricingUnitPrice
    {
        #region Public-Members

        /// <summary>
        /// Price in US dollars for <see cref="Per"/> units.
        /// </summary>
        public decimal Price { get; }

        /// <summary>
        /// Number of units the price is for (positive).
        /// </summary>
        public long Per { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="price">Price in US dollars, zero or more.</param>
        /// <param name="per">Units the price is for, positive.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when price is negative or per is not positive.</exception>
        public PricingUnitPrice(decimal price, long per)
        {
            if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
            if (per <= 0) throw new ArgumentOutOfRangeException(nameof(per));
            Price = price;
            Per = per;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Cost of a quantity of units, in US dollars, computed in decimal.
        /// </summary>
        /// <param name="quantity">Units; negative counts as zero.</param>
        /// <returns>Cost.</returns>
        public decimal CostOf(long quantity)
        {
            if (quantity <= 0) return 0m;
            return (decimal)quantity * Price / Per;
        }

        #endregion
    }
}
