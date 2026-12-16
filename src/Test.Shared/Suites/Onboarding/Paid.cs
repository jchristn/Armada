namespace Test.Shared.Suites.Onboarding
{
    using Armada.Onboarding.Models;

    /// <summary>
    /// An account on a paid plan, for the billing suite.
    /// </summary>
    public sealed class Paid
    {
        /// <summary>Account.</summary>
        public Account Account { get; set; } = new Account();

        /// <summary>Owner session.</summary>
        public PortalSession Session { get; set; } = new PortalSession();

        /// <summary>Owner cookie token.</summary>
        public string Token { get; set; } = "";

        /// <summary>Provider subscription id.</summary>
        public string SubscriptionId { get; set; } = "";

        /// <summary>Provider customer id.</summary>
        public string CustomerId { get; set; } = "";
    }
}
