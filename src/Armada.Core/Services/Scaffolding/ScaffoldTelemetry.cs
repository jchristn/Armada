namespace Armada.Core.Services.Scaffolding
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// <c>armada.vessels.scaffolds.total</c> on the Armada meter (AG-6.16): requests for new repositories, by outcome.
    /// </summary>
    public static class ScaffoldTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Scaffolds = _Meter.CreateCounter<long>("armada.vessels.scaffolds.total", null, "Requests for new repositories, by outcome");

        /// <summary>
        /// Count a request.
        /// </summary>
        /// <param name="outcome">What it did.</param>
        public static void Count(VesselScaffoldOutcomeEnum outcome)
        {
            _Scaffolds.Add(1, new TagList { { "outcome", TelemetryLabel.Of<VesselScaffoldOutcomeEnum>(outcome) } });
        }
    }
}
