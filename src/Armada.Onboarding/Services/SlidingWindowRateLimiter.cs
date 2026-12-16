namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using Armada.Onboarding.Settings;

    /// <summary>
    /// In-memory sliding-window rate limiter keyed by text (for example "signin:ip:1.2.3.4"). Counters are per
    /// process: with several replicas each one counts separately. Thread-safe.
    /// </summary>
    public class SlidingWindowRateLimiter
    {
        private readonly ConcurrentDictionary<string, Queue<DateTime>> _Hits = new ConcurrentDictionary<string, Queue<DateTime>>(StringComparer.Ordinal);
        private readonly TimeProvider _Time;
        private int _Calls = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="time">Clock.</param>
        /// <exception cref="ArgumentNullException">The clock is null.</exception>
        public SlidingWindowRateLimiter(TimeProvider time)
        {
            _Time = time ?? throw new ArgumentNullException(nameof(time));
        }

        /// <summary>
        /// Count a hit for every key and refuse when any key is over its limit (the hit is still counted).
        /// </summary>
        /// <param name="rule">Limit.</param>
        /// <param name="keys">Keys (null or empty keys are skipped).</param>
        /// <exception cref="OnboardingException">429 when a key is over the limit.</exception>
        public void Hit(RateLimitRule rule, params string?[] keys)
        {
            ArgumentNullException.ThrowIfNull(rule);
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            TimeSpan window = TimeSpan.FromSeconds(rule.WindowSeconds);
            int retryAfter = 0;
            foreach (string? key in keys)
            {
                if (String.IsNullOrEmpty(key)) continue;
                Queue<DateTime> queue = _Hits.GetOrAdd(key, _ => new Queue<DateTime>());
                lock (queue)
                {
                    while (queue.Count > 0 && queue.Peek() <= now - window) queue.Dequeue();
                    queue.Enqueue(now);
                    if (queue.Count > rule.MaxRequests)
                    {
                        int wait = (int)Math.Ceiling((queue.Peek() + window - now).TotalSeconds);
                        retryAfter = Math.Max(retryAfter, Math.Max(1, wait));
                    }
                }
            }

            if (System.Threading.Interlocked.Increment(ref _Calls) % 1000 == 0) Prune(now);
            if (retryAfter > 0) throw OnboardingException.TooMany(retryAfter);
        }

        /// <summary>
        /// Forget every counter (tests).
        /// </summary>
        public void Clear()
        {
            _Hits.Clear();
        }

        private void Prune(DateTime now)
        {
            foreach (KeyValuePair<string, Queue<DateTime>> pair in _Hits)
            {
                lock (pair.Value)
                {
                    while (pair.Value.Count > 0 && pair.Value.Peek() < now.AddDays(-1)) pair.Value.Dequeue();
                    if (pair.Value.Count == 0) _Hits.TryRemove(pair.Key, out _);
                }
            }
        }
    }
}
