namespace Test.Shared.Suites.Onboarding
{
    using Armada.Onboarding.Admiral;

    /// <summary>
    /// A tenant held by <see cref="FakeAdmiralGateway"/>.
    /// </summary>
    public sealed class FakeAdmiralTenant
    {
        /// <summary>
        /// The tenant.
        /// </summary>
        public AdmiralTenant Tenant { get; set; } = new AdmiralTenant();

        /// <summary>
        /// Entitlements last set, or null.
        /// </summary>
        public TenantEntitlements? Entitlements { get; set; } = null;
    }
}
