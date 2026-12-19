namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using System.Threading;
    using Armada.Core.Enums;

    /// <summary>
    /// Metrics of escalations and disputes (AG-7.29). Labels are closed sets.
    /// </summary>
    public static class EscalationTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Escalations = _Meter.CreateCounter<long>("armada.escalations.total", null, "Escalations by kind, the level that acted or was reached, and what happened");
        private static readonly Histogram<double> _TimeToAnswer = _Meter.CreateHistogram<double>("armada.escalations.time_to_answer", "s", "Time from raising an escalation to its answer", null, TelemetryBuckets.Answer);
        private static readonly Counter<long> _Disputes = _Meter.CreateCounter<long>("armada.disputes.total", null, "Disputes over findings by outcome");
        private static readonly ObservableGauge<long> _Open = _Meter.CreateObservableGauge<long>("armada.escalations.open", () => Interlocked.Read(ref _OpenCount), null, "Escalations that wait for an answer, at the last sweep");
        private static long _OpenCount = 0;

        /// <summary>
        /// Count a step of an escalation.
        /// </summary>
        /// <param name="blocking">Whether the work that raised it waits.</param>
        /// <param name="level">The level.</param>
        /// <param name="step">What happened.</param>
        public static void Count(bool blocking, EscalationLevelEnum level, EscalationStepEnum step)
        {
            _Escalations.Add(1, Tags(blocking, level, OutcomeOf(step)));
        }

        /// <summary>
        /// Record how long an answer took.
        /// </summary>
        /// <param name="blocking">Whether the work that raised it waited.</param>
        /// <param name="level">Who answered.</param>
        /// <param name="elapsed">Time since it was raised.</param>
        public static void Answered(bool blocking, EscalationLevelEnum level, TimeSpan elapsed)
        {
            _TimeToAnswer.Record(Math.Max(0, elapsed.TotalSeconds), Tags(blocking, level, "answered"));
        }

        /// <summary>
        /// Set how many wait for an answer.
        /// </summary>
        /// <param name="count">The count.</param>
        public static void SetOpen(long count)
        {
            Interlocked.Exchange(ref _OpenCount, count);
        }

        /// <summary>
        /// Count a dispute.
        /// </summary>
        /// <param name="outcome">Opened, a decision, or TimedOut or Cancelled.</param>
        public static void CountDispute(string outcome)
        {
            string label = outcome switch
            {
                "Opened" => "opened",
                nameof(DisputeDecisionEnum.Uphold) => "upheld",
                nameof(DisputeDecisionEnum.Overrule) => "overruled",
                nameof(DisputeDecisionEnum.AmendPlan) => "plan_amended",
                nameof(DisputeDecisionEnum.AmendSpecification) => "specification_amended",
                nameof(DisputeDecisionEnum.Escalate) => "escalated",
                nameof(EscalationStepEnum.TimedOut) => "timed_out",
                nameof(DisputeStateEnum.Cancelled) => "cancelled",
                _ => TelemetryLabel.Other
            };
            _Disputes.Add(1, new TagList { { "outcome", label } });
        }

        private static TagList Tags(bool blocking, EscalationLevelEnum level, string outcome)
        {
            return new TagList { { "kind", blocking ? "blocking" : "question" }, { "level", TelemetryLabel.Of<EscalationLevelEnum>(level) }, { "outcome", outcome } };
        }

        private static string OutcomeOf(EscalationStepEnum step)
        {
            switch (step)
            {
                case EscalationStepEnum.Raised: return "raised";
                case EscalationStepEnum.RaisedAgain: return "raised_again";
                case EscalationStepEnum.SkippedLevel: return "skipped_level";
                case EscalationStepEnum.PassedUp: return "passed_up";
                case EscalationStepEnum.TimedOut: return "timed_out";
                case EscalationStepEnum.Answered: return "answered";
                case EscalationStepEnum.Cancelled: return "cancelled";
                default: return TelemetryLabel.Other;
            }
        }
    }
}
