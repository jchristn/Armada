namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Restores an ambient value when disposed, once.
    /// </summary>
    internal sealed class AmbientScope : IDisposable
    {
        private Action? _Restore;

        internal AmbientScope(Action restore)
        {
            _Restore = restore ?? throw new ArgumentNullException(nameof(restore));
        }

        /// <summary>
        /// Restore the previous value.
        /// </summary>
        public void Dispose()
        {
            Action? restore = _Restore;
            _Restore = null;
            restore?.Invoke();
        }
    }
}
