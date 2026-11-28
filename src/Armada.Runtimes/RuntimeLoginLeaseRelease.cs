namespace Armada.Runtimes
{
    using System;
    using System.Threading;

    /// <summary>
    /// Disposable handle that releases one lease from <see cref="RuntimeLoginLeases"/> exactly once. Thread safe.
    /// </summary>
    internal sealed class RuntimeLoginLeaseRelease : IDisposable
    {
        private readonly Action _Release;
        private int _Disposed = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="release">Action that releases the lease.</param>
        /// <exception cref="ArgumentNullException">release is null.</exception>
        public RuntimeLoginLeaseRelease(Action release)
        {
            _Release = release ?? throw new ArgumentNullException(nameof(release));
        }

        /// <summary>
        /// Release the lease. Later calls do nothing.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _Disposed, 1) == 0) _Release();
        }
    }
}
