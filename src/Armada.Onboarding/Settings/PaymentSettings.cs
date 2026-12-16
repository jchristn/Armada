namespace Armada.Onboarding.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Payment provider (Stripe) settings. With no secret key, billing is disabled and only free plans can be used.
    /// </summary>
    public class PaymentSettings
    {
        /// <summary>
        /// Stripe secret key (<c>sk_...</c>). Not written to the default settings file.
        /// </summary>
        public string? SecretKey { get; set; } = null;

        /// <summary>
        /// Stripe publishable key (<c>pk_...</c>), given to the portal for the hosted card fields.
        /// </summary>
        public string? PublishableKey { get; set; } = null;

        /// <summary>
        /// Stripe webhook signing secret (<c>whsec_...</c>). Not written to the default settings file.
        /// </summary>
        public string? WebhookSecret { get; set; } = null;

        /// <summary>
        /// Paid plans, seeded into the plans table when billing is enabled.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public List<PlanDefinition> PaidPlans
        {
            get { return _PaidPlans; }
            set { _PaidPlans = value ?? throw new ArgumentNullException(nameof(PaidPlans)); }
        }

        /// <summary>
        /// Whether billing is enabled (a secret key is set).
        /// </summary>
        [JsonIgnore]
        public bool Enabled
        {
            get { return !String.IsNullOrWhiteSpace(SecretKey); }
        }

        private List<PlanDefinition> _PaidPlans = new List<PlanDefinition>();
    }
}
