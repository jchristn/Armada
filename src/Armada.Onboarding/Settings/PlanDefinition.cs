namespace Armada.Onboarding.Settings
{
    using System;
    using Armada.Onboarding.Models;

    /// <summary>
    /// A plan configured in settings and seeded into the plans table at startup.
    /// </summary>
    public class PlanDefinition
    {
        /// <summary>
        /// Unique plan name (letters, digits, dash, underscore).
        /// </summary>
        /// <exception cref="ArgumentException">The value is empty or has other characters.</exception>
        public string Name
        {
            get { return _Name; }
            set
            {
                if (String.IsNullOrWhiteSpace(value) || value.Length > 64) throw new ArgumentException("Plan Name must be 1 to 64 characters.", nameof(Name));
                foreach (char c in value)
                {
                    if (!Char.IsLetterOrDigit(c) && c != '-' && c != '_') throw new ArgumentException("Plan Name may contain letters, digits, dash and underscore only.", nameof(Name));
                }
                _Name = value;
            }
        }

        /// <summary>
        /// Display name.
        /// </summary>
        public string? DisplayName { get; set; } = null;

        /// <summary>
        /// Description shown on the plans page.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Monthly price in cents. Default 0 (free). Minimum 0.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
        public long MonthlyPriceCents
        {
            get { return _MonthlyPriceCents; }
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(MonthlyPriceCents), "MonthlyPriceCents must not be negative.");
                _MonthlyPriceCents = value;
            }
        }

        /// <summary>
        /// ISO currency code. Default <c>usd</c>.
        /// </summary>
        public string Currency { get; set; } = "usd";

        /// <summary>
        /// Price id at the payment provider (for example a Stripe <c>price_</c> id). Required for a paid plan.
        /// </summary>
        public string? ProviderPriceId { get; set; } = null;

        /// <summary>
        /// Whether the plan is listed publicly and can be chosen by customers. Default true. A non-public plan can still
        /// be granted by a sign-up code or by staff.
        /// </summary>
        public bool Public { get; set; } = true;

        /// <summary>
        /// Limits the plan grants. Null limits are unlimited.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public PlanEntitlements Entitlements
        {
            get { return _Entitlements; }
            set { _Entitlements = value ?? throw new ArgumentNullException(nameof(Entitlements)); }
        }

        private string _Name = "Free";
        private long _MonthlyPriceCents = 0;
        private PlanEntitlements _Entitlements = new PlanEntitlements();
    }
}
