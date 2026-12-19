namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Telemetry of findings on the Armada meter (AG-7.29). No id, name or text becomes a label.
    /// </summary>
    public static class FindingTelemetry
    {
        private const string _Pending = "pending";
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Raised = _Meter.CreateCounter<long>("armada.findings.total", null, "Findings raised, by severity and what they are about");
        private static readonly Counter<long> _Dispositions = _Meter.CreateCounter<long>("armada.findings.dispositions.total", null, "Answers to findings, by answer and what the author said about it");
        private static readonly Histogram<double> _TimeToDisposition = _Meter.CreateHistogram<double>("armada.findings.time_to_disposition", "s", "Time from a finding being raised to its first answer", null, TelemetryBuckets.Answer);
        private static readonly Histogram<long> _Rounds = _Meter.CreateHistogram<long>("armada.review.rounds", null, "Review rounds a piece of work took until it passed");

        /// <summary>
        /// Count a finding that was raised.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public static void Raised(Finding finding)
        {
            ArgumentNullException.ThrowIfNull(finding);
            _Raised.Add(1, new TagList { { "severity", finding.Severity == HandoffFindingSeverityEnum.Blocking ? "blocking" : "non_blocking" }, { "target", TelemetryLabel.Of<FindingSubjectKindEnum>(finding.SubjectKind) } });
        }

        /// <summary>
        /// Count an answer. The time to it counts for the first answer only.
        /// </summary>
        /// <param name="finding">Finding as it is after the answer.</param>
        /// <param name="first">Whether nobody had answered it before.</param>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public static void Answered(Finding finding, bool first)
        {
            ArgumentNullException.ThrowIfNull(finding);
            if (finding.Disposition == null) return;
            string disposition = TelemetryLabel.Of<FindingDispositionEnum>(finding.Disposition.Value);
            _Dispositions.Add(1, new TagList { { "disposition", disposition }, { "verification", _Pending } });
            if (first && finding.DisposedUtc != null)
                _TimeToDisposition.Record(Math.Max(0, (finding.DisposedUtc.Value - finding.CreatedUtc).TotalSeconds), new TagList { { "disposition", disposition }, { "verification", _Pending } });
        }

        /// <summary>
        /// Count what the author said about an answer.
        /// </summary>
        /// <param name="finding">Finding as it is after the check.</param>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public static void Checked(Finding finding)
        {
            ArgumentNullException.ThrowIfNull(finding);
            if (finding.Disposition == null || finding.Verification == null) return;
            _Dispositions.Add(1, new TagList { { "disposition", TelemetryLabel.Of<FindingDispositionEnum>(finding.Disposition.Value) }, { "verification", TelemetryLabel.Of<FindingVerificationEnum>(finding.Verification.Value) } });
        }

        /// <summary>
        /// Record how many review rounds a piece of work took until it passed.
        /// </summary>
        /// <param name="rounds">Rounds, 1 when the first review passed.</param>
        public static void Passed(int rounds)
        {
            _Rounds.Record(Math.Max(1, rounds));
        }
    }
}
