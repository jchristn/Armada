namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// Telemetry of the fit check and of envelopes on the Armada meter (AG-6.29). No id, name or reason becomes a label.
    /// </summary>
    public static class PlanFitTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Fits = _Meter.CreateCounter<long>("armada.plans.fit.total", null, "Plans checked for fit, by result and where the check ran");
        private static readonly Histogram<long> _Slices = _Meter.CreateHistogram<long>("armada.plans.slices", null, "Slices per plan checked for fit, by where the check ran");
        private static readonly Counter<long> _Envelopes = _Meter.CreateCounter<long>("armada.envelopes.set.total", null, "Employee envelopes set, by outcome");

        /// <summary>
        /// Count a plan whose fit was checked.
        /// </summary>
        /// <param name="result">The worst slice result.</param>
        /// <param name="fits">Whether the plan may be dispatched.</param>
        /// <param name="where">plan (a Plan stage), voyage (a dispatch with slices) or preview.</param>
        /// <param name="slices">Slices in the plan.</param>
        /// <exception cref="ArgumentNullException">Thrown when where is null.</exception>
        public static void Checked(SliceFitResultEnum result, bool fits, string where, int slices)
        {
            ArgumentNullException.ThrowIfNull(where);
            _Fits.Add(1, new TagList { { "result", TelemetryLabel.Of<SliceFitResultEnum>(result) }, { "fits", fits ? "true" : "false" }, { "where", Where(where) } });
            _Slices.Record(slices, new TagList { { "where", Where(where) } });
        }

        /// <summary>
        /// Count an envelope written: configured, accepted or cleared.
        /// </summary>
        /// <param name="outcome">configured, accepted or cleared.</param>
        /// <exception cref="ArgumentNullException">Thrown when outcome is null.</exception>
        public static void EnvelopeSet(string outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            _Envelopes.Add(1, new TagList { { "outcome", TelemetryLabel.Known(outcome, "cleared", "accepted", "configured") } });
        }

        private static string Where(string where)
        {
            return TelemetryLabel.Known(where, "preview", "plan", "voyage");
        }
    }
}
