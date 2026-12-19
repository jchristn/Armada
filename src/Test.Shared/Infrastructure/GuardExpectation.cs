namespace Test.Shared.Infrastructure
{
    using Armada.Core.Enums;

    /// <summary>
    /// What the plan's table says of one guard.
    /// </summary>
    internal sealed class GuardExpectation
    {
        internal GuardEnum Guard { get; }

        internal string Limits { get; }

        internal long FirstTrip { get; }

        internal GuardActionEnum Action { get; }

        internal bool Escalates { get; }

        internal GuardExpectation(GuardEnum guard, string limits, long firstTrip, GuardActionEnum action, bool escalates = false)
        {
            Guard = guard;
            Limits = limits;
            FirstTrip = firstTrip;
            Action = action;
            Escalates = escalates;
        }
    }
}
