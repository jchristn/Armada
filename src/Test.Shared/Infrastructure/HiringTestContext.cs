namespace Test.Shared.Infrastructure
{
    using Armada.Core.Services.Hiring;
    using Armada.Core.Settings;

    /// <summary>
    /// What a hiring test works with: the authority fixture, the settings its guards read, and the hiring service.
    /// </summary>
    internal sealed class HiringTestContext
    {
        internal AuthorityFixture Fx { get; }

        internal ArmadaSettings Settings { get; }

        internal HiringService Hiring { get; }

        internal HiringTestContext(AuthorityFixture fx, ArmadaSettings settings, HiringService hiring)
        {
            Fx = fx;
            Settings = settings;
            Hiring = hiring;
        }
    }
}
