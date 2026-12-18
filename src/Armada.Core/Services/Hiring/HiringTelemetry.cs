namespace Armada.Core.Services.Hiring
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// The hiring instrument: armada.hires.total, by who hired (a person or an executive) and what came of it.
    /// </summary>
    public static class HiringTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Hires = _Meter.CreateCounter<long>("armada.hires.total", null, "Hires, by origin (person or executive) and outcome (created, requested, refused)");

        /// <summary>
        /// Count one hire.
        /// </summary>
        /// <param name="byEmployee">Whether an employee hired, rather than a person.</param>
        /// <param name="outcome">What came of it.</param>
        public static void Hired(bool byEmployee, HireOutcomeEnum outcome)
        {
            string label = outcome == HireOutcomeEnum.Hired ? "created" : outcome == HireOutcomeEnum.Requested ? "requested" : "refused";
            _Hires.Add(1, new TagList { { "origin", byEmployee ? "executive" : "person" }, { "outcome", label } });
        }
    }
}
