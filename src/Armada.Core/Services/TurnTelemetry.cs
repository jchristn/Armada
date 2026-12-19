namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Turn telemetry on the Armada meter (AG-2.43): <c>armada.turns.total</c>, <c>armada.turns.duration</c> and
    /// <c>armada.turns.queue_wait</c>, and one root span per turn from the moment it is queued until it ends. Ids go on the span
    /// and never on a metric. Neither carries what was said. Thread safe.
    /// </summary>
    public static class TurnTelemetry
    {
        /// <summary>
        /// Name of the span of a turn.
        /// </summary>
        public const string SpanName = "armada.turn";

        /// <summary>
        /// Environment variable that gives a captain process the span of its turn (W3C trace context).
        /// </summary>
        public const string TraceParentVariable = "TRACEPARENT";

        private const string _Office = "office";
        private const string _Consult = "consult";
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly ActivitySource _Source = new ActivitySource(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Total = _Meter.CreateCounter<long>("armada.turns.total", null, "Turns that ended, by kind and outcome");
        private static readonly Histogram<double> _Duration = _Meter.CreateHistogram<double>("armada.turns.duration", "s", "Time from the start of a turn to its end");
        private static readonly Histogram<double> _QueueWait = _Meter.CreateHistogram<double>("armada.turns.queue_wait", "s", "Time a turn waited before it started");
        private static readonly ConcurrentDictionary<string, Activity> _Spans = new ConcurrentDictionary<string, Activity>(StringComparer.Ordinal);

        /// <summary>
        /// Start the root span of a turn that was queued. Does nothing when no one listens to traces.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public static void Queued(Turn turn)
        {
            ArgumentNullException.ThrowIfNull(turn);
            if (!_Source.HasListeners()) return;
            Activity? ambient = Activity.Current;
            try
            {
                // The request that queued the turn ends long before it, so the turn starts a trace of its own. One that another
                // agent asked for over A2A stays in that agent's trace.
                ActivityContext parent = ambient != null && ambient.OperationName == A2ATrace.RequestSpan ? ambient.Context : default;
                Activity.Current = null;
                Activity? span = _Source.StartActivity(SpanName, ActivityKind.Internal, parent);
                if (span == null) return;
                span.SetTag("armada.turn.id", turn.Id);
                span.SetTag("armada.turn.kind", KindOf(turn));
                span.SetTag("armada.employee.id", turn.EmployeeId);
                span.SetTag("armada.lineage.id", turn.LineageId);
                _Spans[turn.Id] = span;
            }
            finally
            {
                Activity.Current = ambient;
            }
        }

        /// <summary>
        /// The span of a turn that has not ended.
        /// </summary>
        /// <param name="turnId">Turn, or null.</param>
        /// <returns>The span, or null when the turn has none.</returns>
        public static Activity? Find(string? turnId)
        {
            return turnId != null && _Spans.TryGetValue(turnId, out Activity? span) ? span : null;
        }

        /// <summary>
        /// Count a turn that ended and end its span.
        /// </summary>
        /// <param name="turn">The turn as it was before it ended.</param>
        /// <param name="state">How it ended.</param>
        /// <param name="nowUtc">When it ended.</param>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public static void Ended(Turn turn, TurnStateEnum state, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(turn);
            string outcome = TelemetryLabel.Of<TurnStateEnum>(state);
            // Management and wake turns arrive with the phases that add them.
            TagList tags = new TagList { { "kind", KindOf(turn) }, { "outcome", outcome } };
            _Total.Add(1, tags);
            DateTime queued = UtcClock.ToUtc(turn.CreatedUtc);
            if (turn.StartedUtc.HasValue)
            {
                DateTime started = UtcClock.ToUtc(turn.StartedUtc.Value);
                _QueueWait.Record(Math.Max(0, (started - queued).TotalSeconds), tags);
                _Duration.Record(Math.Max(0, (nowUtc - started).TotalSeconds), tags);
            }

            if (!_Spans.TryRemove(turn.Id, out Activity? span)) return;
            span.SetTag("outcome", outcome);
            if (state == TurnStateEnum.Failed) span.SetStatus(ActivityStatusCode.Error);
            Activity? ambient = Activity.Current;
            span.Stop();
            if (!ReferenceEquals(ambient, span)) Activity.Current = ambient;
        }

        private static string KindOf(Turn turn)
        {
            return turn.Kind == TurnKindEnum.Consult ? _Consult : _Office;
        }
    }
}
