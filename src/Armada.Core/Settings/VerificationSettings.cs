namespace Armada.Core.Settings
{
    /// <summary>
    /// What Armada asks of the employees that verify work (AG-7.15).
    /// </summary>
    public class VerificationSettings
    {
        /// <summary>
        /// For each tier of reviewed work, the share of seeded defects a reviewer must find, 0 to 1. A reviewer whose measured rate
        /// is below it does not meet the Judge strength rule. Every tier is unset until a person sets it, and an unset tier
        /// refuses nothing.
        /// </summary>
        public TierRateSettings MinDetectionRate
        {
            get => _MinDetectionRate;
            set => _MinDetectionRate = value ?? new TierRateSettings();
        }

        private TierRateSettings _MinDetectionRate = new TierRateSettings();
    }
}
