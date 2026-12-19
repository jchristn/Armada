namespace Armada.Core.Services
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// <c>armada.assignments.fan_outs.total</c> on the Armada meter (AG-6.14): fan-outs as they close, by join policy and how they
    /// closed. No id becomes a label.
    /// </summary>
    public static class FanOutTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _FanOuts = _Meter.CreateCounter<long>("armada.assignments.fan_outs.total", null, "Fan-outs of assign_work as they close, by join policy and state");

        /// <summary>
        /// Count a fan-out that closed.
        /// </summary>
        /// <param name="join">Join policy.</param>
        /// <param name="state">How it closed.</param>
        public static void Closed(JoinPolicyEnum join, FanOutStateEnum state)
        {
            _FanOuts.Add(1, new TagList { { "join", TelemetryLabel.Of<JoinPolicyEnum>(join) }, { "state", TelemetryLabel.Of<FanOutStateEnum>(state) } });
        }
    }
}
