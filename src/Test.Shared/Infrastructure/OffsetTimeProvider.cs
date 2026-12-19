namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;

    /// <summary>
    /// The system clock, moved forward by what a test adds. Timers use the system clock.
    /// </summary>
    public sealed class OffsetTimeProvider : TimeProvider
    {
        private long _Ticks = 0;

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow()
        {
            return DateTimeOffset.UtcNow.AddTicks(Interlocked.Read(ref _Ticks));
        }

        /// <summary>
        /// Move the clock forward.
        /// </summary>
        /// <param name="by">Amount.</param>
        public void Advance(TimeSpan by)
        {
            Interlocked.Add(ref _Ticks, by.Ticks);
        }
    }
}
