namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;

    /// <summary>
    /// The spans of runs, which begin on one flow and end on another: a turn, or an attempt at a stage. A span lasts as long as its
    /// process does, and one whose end never came is closed by <see cref="CloseOlderThan"/>, so none stays open for days. Thread safe.
    /// </summary>
    public static class HeldSpans
    {
        /// <summary>
        /// Outcome of a span that was closed because it was open for too long.
        /// </summary>
        public const string TooLong = "too_long";

        /// <summary>
        /// The longest a span stays open.
        /// </summary>
        public static readonly TimeSpan Longest = TimeSpan.FromHours(12);

        private static readonly ConcurrentDictionary<string, Activity> _Spans = new ConcurrentDictionary<string, Activity>(StringComparer.Ordinal);

        /// <summary>
        /// Number of spans that are open.
        /// </summary>
        public static int Count => _Spans.Count;

        /// <summary>
        /// Hold the span of a run, in place of one left by an earlier attempt.
        /// </summary>
        /// <param name="runId">Turn or mission.</param>
        /// <param name="span">The span.</param>
        public static void Hold(string runId, Activity span)
        {
            ArgumentNullException.ThrowIfNull(runId);
            ArgumentNullException.ThrowIfNull(span);
            End(runId, "superseded");
            _Spans[runId] = span;
        }

        /// <summary>
        /// The span of a run that has not ended.
        /// </summary>
        /// <param name="runId">Turn or mission, or null.</param>
        /// <returns>The span, or null.</returns>
        public static Activity? Find(string? runId)
        {
            return runId != null && _Spans.TryGetValue(runId, out Activity? span) ? span : null;
        }

        /// <summary>
        /// End the span of a run.
        /// </summary>
        /// <param name="runId">Turn or mission.</param>
        /// <param name="outcome">How it ended, a code.</param>
        /// <param name="failed">Whether it failed.</param>
        /// <returns>True when a span was open.</returns>
        public static bool End(string runId, string outcome, bool failed = false)
        {
            ArgumentNullException.ThrowIfNull(runId);
            if (!_Spans.TryRemove(runId, out Activity? span)) return false;
            span.SetTag("outcome", outcome);
            if (failed) span.SetStatus(ActivityStatusCode.Error);
            Activity? ambient = Activity.Current;
            span.Stop();
            if (!ReferenceEquals(ambient, span)) Activity.Current = ambient;
            return true;
        }

        /// <summary>
        /// Close what has been open for too long. The health check calls it.
        /// </summary>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="age">Age, or null for <see cref="Longest"/>.</param>
        /// <returns>How many were closed.</returns>
        public static int CloseOlderThan(DateTime nowUtc, TimeSpan? age = null)
        {
            int closed = 0;
            foreach (KeyValuePair<string, Activity> held in _Spans)
                if (nowUtc - held.Value.StartTimeUtc > (age ?? Longest) && End(held.Key, TooLong)) closed++;
            return closed;
        }

        /// <summary>
        /// Close every span, when the Admiral stops.
        /// </summary>
        public static void CloseAll()
        {
            foreach (string runId in _Spans.Keys) End(runId, "admiral_stopped");
        }
    }
}
