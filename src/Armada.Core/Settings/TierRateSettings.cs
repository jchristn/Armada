namespace Armada.Core.Settings
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A rate from 0 to 1 for each captain tier. Null is unset.
    /// </summary>
    public class TierRateSettings
    {
        /// <summary>
        /// Rate for the Economy tier, or null.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The rate is not from 0 to 1.</exception>
        public double? Economy
        {
            get => _Economy;
            set => _Economy = Checked(value, nameof(Economy));
        }

        /// <summary>
        /// Rate for the Standard tier, or null.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The rate is not from 0 to 1.</exception>
        public double? Standard
        {
            get => _Standard;
            set => _Standard = Checked(value, nameof(Standard));
        }

        /// <summary>
        /// Rate for the Premium tier, or null.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The rate is not from 0 to 1.</exception>
        public double? Premium
        {
            get => _Premium;
            set => _Premium = Checked(value, nameof(Premium));
        }

        private double? _Economy = null;
        private double? _Standard = null;
        private double? _Premium = null;

        /// <summary>
        /// The rate of a tier.
        /// </summary>
        /// <param name="tier">Tier.</param>
        /// <returns>The rate, or null when it is unset.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The tier is unknown.</exception>
        public double? For(CaptainTierEnum tier)
        {
            switch (tier)
            {
                case CaptainTierEnum.Economy: return _Economy;
                case CaptainTierEnum.Standard: return _Standard;
                case CaptainTierEnum.Premium: return _Premium;
                default: throw new ArgumentOutOfRangeException(nameof(tier));
            }
        }

        // A rate of 80 is a mistake for 0.8. Clamping it to 1 would refuse nearly every reviewer, so it is refused instead.
        private static double? Checked(double? value, string name)
        {
            if (value.HasValue && (Double.IsNaN(value.Value) || value.Value < 0 || value.Value > 1))
                throw new ArgumentOutOfRangeException(name, "A minimum detection rate is from 0 to 1, for example 0.8 for 80 percent.");
            return value;
        }
    }
}
