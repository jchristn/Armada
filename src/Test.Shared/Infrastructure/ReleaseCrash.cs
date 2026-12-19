namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using Armada.Core.Services;

    /// <summary>
    /// Freezes the flow that reaches a chosen point, as if the process ended there. The point can be chosen while the Admiral runs.
    /// </summary>
    public sealed class ReleaseCrash : ICrashPointInjector
    {
        /// <summary>
        /// Where to freeze, or null for nowhere. It is null again once a flow froze.
        /// </summary>
        public string? Point { get => Volatile.Read(ref _Point); set => Volatile.Write(ref _Point, value); }

        /// <summary>
        /// How many flows froze.
        /// </summary>
        public int Fired => Volatile.Read(ref _Fired);

        private static readonly ManualResetEventSlim _Never = new ManualResetEventSlim(false);
        private string? _Point = null;
        private int _Fired = 0;

        /// <inheritdoc />
        public void OnHit(string name)
        {
            string? point = Point;
            if (point == null || !String.Equals(name, point, StringComparison.Ordinal) || Interlocked.CompareExchange(ref _Point, null, point) != point) return;
            Interlocked.Increment(ref _Fired);
            _Never.Wait();
        }
    }
}
