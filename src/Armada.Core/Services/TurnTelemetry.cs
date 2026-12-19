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
    /// Turn telemetry on the Armada meter (AG-2.43, AG-9.7): <c>armada.turns.total</c>, <c>armada.turns.duration</c> and
    /// <c>armada.turns.queue_wait</c>, and one span per turn in the trace of its lineage, from the moment it runs until it ends. The
    /// wait in the queue is a tag on the span. Ids go on the span and never on a metric. Neither carries what was said. Thread safe.
    /// </summary>
    public static class TurnTelemetry
    {
        /// <summary>
        /// Name of the span of a turn.
        /// </summary>
        public const string SpanName = "armada.turn";

        /// <summary>
        /// A turn that answers a person in an employee's office.
        /// </summary>
        public const string Office = "office";

        /// <summary>
        /// A turn in which an employee handles what its organization sent it.
        /// </summary>
        public const string Management = "management";

        /// <summary>
        /// A turn in which an employee answers another one's question.
        /// </summary>
        public const string Consult = "consult";

        /// <summary>
        /// A turn that a standing order or a trigger started.
        /// </summary>
        public const string Wake = "wake";

        private const int _MaxKinds = 10000;
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Total = _Meter.CreateCounter<long>("armada.turns.total", null, "Turns that ended, by kind and outcome");
        private static readonly Histogram<double> _Duration = _Meter.CreateHistogram<double>("armada.turns.duration", "s", "Time from the start of a turn to its end", null, TelemetryBuckets.Work);
        private static readonly Histogram<double> _QueueWait = _Meter.CreateHistogram<double>("armada.turns.queue_wait", "s", "Time a turn waited before it started", null, TelemetryBuckets.Work);
        private static readonly ConcurrentDictionary<string, string> _Kinds = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Start and hold the span of a turn that begins to run. Call after <see cref="LineageTrace.EnsureAsync"/>. Does nothing when
        /// no one listens to traces.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public static void Started(Turn turn)
        {
            ArgumentNullException.ThrowIfNull(turn);
            Activity? ambient = Activity.Current;
            try
            {
                // The pass that admits the turn serves every turn, and is not its parent.
                Activity.Current = null;
                Activity? span = LineageTrace.Start(SpanName, RunWork.Of(turn));
                if (span == null) return;
                span.SetTag("armada.turn.kind", KindOf(turn));
                span.SetTag("armada.turn.queue_wait_seconds", Math.Max(0, (DateTime.UtcNow - UtcClock.ToUtc(turn.CreatedUtc)).TotalSeconds));
                HeldSpans.Hold(turn.Id, span);
            }
            finally
            {
                Activity.Current = ambient;
            }
        }

        /// <summary>
        /// Say what a turn turned out to be, once it has read what waits for it.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="kind">One of the kinds above.</param>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public static void Is(Turn turn, string kind)
        {
            ArgumentNullException.ThrowIfNull(turn);
            string label = TelemetryLabel.Known(kind, Office, Management, Consult, Wake);
            // A turn that never ends leaves its entry, so there is a most.
            if (_Kinds.Count < _MaxKinds) _Kinds[turn.Id] = label;
            HeldSpans.Find(turn.Id)?.SetTag("armada.turn.kind", label);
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
            TagList tags = new TagList { { "kind", KindOf(turn) }, { "outcome", outcome } };
            _Total.Add(1, tags);
            DateTime queued = UtcClock.ToUtc(turn.CreatedUtc);
            if (turn.StartedUtc.HasValue)
            {
                DateTime started = UtcClock.ToUtc(turn.StartedUtc.Value);
                _QueueWait.Record(Math.Max(0, (started - queued).TotalSeconds), tags);
                _Duration.Record(Math.Max(0, (nowUtc - started).TotalSeconds), tags);
            }

            // A turn that ended in the queue has no span, so it leaves a mark that it was there.
            if (!HeldSpans.End(turn.Id, outcome, state == TurnStateEnum.Failed) && !turn.StartedUtc.HasValue)
                LineageTrace.Record(SpanName, RunWork.Of(turn), nowUtc, nowUtc, outcome, "armada.turn.kind", KindOf(turn));
            _Kinds.TryRemove(turn.Id, out _);
        }

        private static string KindOf(Turn turn)
        {
            if (_Kinds.TryGetValue(turn.Id, out string? known)) return known;
            return turn.Kind == TurnKindEnum.Consult ? Consult : turn.Kind == TurnKindEnum.Report ? Management : Office;
        }
    }
}
