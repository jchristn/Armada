namespace Test.Shared.Suites.Onboarding
{
    using Armada.Onboarding.Admiral;

    /// <summary>
    /// A user held by <see cref="FakeAdmiralGateway"/>, with the password it signs in with.
    /// </summary>
    public sealed class FakeAdmiralUser
    {
        /// <summary>
        /// The user.
        /// </summary>
        public AdmiralUser User { get; set; } = new AdmiralUser();

        /// <summary>
        /// The password.
        /// </summary>
        public string Password { get; set; } = "";
    }
}
