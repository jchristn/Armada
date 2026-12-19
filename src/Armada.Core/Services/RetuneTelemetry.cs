namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// Telemetry of retunes and trials on the Armada meter (AG-3.6, AG-3.7). No id or reason becomes a label.
    /// </summary>
    public static class RetuneTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Retunes = _Meter.CreateCounter<long>("armada.retunes.total", null, "Retunes by origin, class and outcome");
        private static readonly Counter<long> _Trials = _Meter.CreateCounter<long>("armada.trials.total", null, "Trials and shadow runs that ended, by kind and outcome");

        /// <summary>
        /// Count a retune: outcome activated, trial, rolled_back or refused.
        /// </summary>
        /// <param name="origin">Origin of the retune.</param>
        /// <param name="retuneClass">Its first class.</param>
        /// <param name="outcome">activated, trial, rolled_back or refused.</param>
        /// <exception cref="ArgumentNullException">Thrown when outcome is null.</exception>
        public static void Retuned(EmployeeRevisionOriginEnum origin, RetuneClassEnum retuneClass, string outcome)
        {
            ArgumentNullException.ThrowIfNull(outcome);
            string originLabel = origin switch
            {
                EmployeeRevisionOriginEnum.Person => "person",
                EmployeeRevisionOriginEnum.PersonDirected => "person_directed",
                EmployeeRevisionOriginEnum.SelfInitiated => "self_initiated",
                _ => TelemetryLabel.Other
            };
            _Retunes.Add(1, new TagList { { "origin", originLabel }, { "class", TelemetryLabel.Of<RetuneClassEnum>(retuneClass) }, { "outcome", TelemetryLabel.Known(outcome, "activated", "trial", "rolled_back", "refused") } });
        }

        /// <summary>
        /// Count a trial or shadow run that ended.
        /// </summary>
        /// <param name="kind">Trial or Shadow.</param>
        /// <param name="outcome">What it showed.</param>
        public static void TrialEnded(RetuneTrialKindEnum kind, RetuneTrialOutcomeEnum outcome)
        {
            _Trials.Add(1, new TagList { { "kind", TelemetryLabel.Of<RetuneTrialKindEnum>(kind) }, { "outcome", TelemetryLabel.Of<RetuneTrialOutcomeEnum>(outcome) } });
        }
    }
}
