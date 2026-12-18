namespace Armada.Core.Services
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;

    /// <summary>
    /// <c>armada.assignments.total</c> on the Armada meter (AG-3.28): assignments accepted and refused, and how the accepted
    /// ones ended. No id becomes a label.
    /// </summary>
    public static class AgentTaskTelemetry
    {
        /// <summary>
        /// An assignment that made a task.
        /// </summary>
        public const string Accepted = "accepted";

        /// <summary>
        /// An assignment that was refused.
        /// </summary>
        public const string Refused = "refused";

        /// <summary>
        /// An assigned task that completed.
        /// </summary>
        public const string Completed = "completed";

        /// <summary>
        /// An assigned task that failed, was cancelled or was rejected after it was made.
        /// </summary>
        public const string Failed = "failed";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Assignments = _Meter.CreateCounter<long>("armada.assignments.total", null, "Assignments from managers to their direct reports, by outcome");

        /// <summary>
        /// Count an assignment.
        /// </summary>
        /// <param name="outcome">One of the outcome constants.</param>
        public static void Count(string outcome)
        {
            string label = outcome == Accepted || outcome == Refused || outcome == Completed || outcome == Failed ? outcome : TelemetryLabel.Other;
            _Assignments.Add(1, new TagList { { "outcome", label } });
        }
    }
}
