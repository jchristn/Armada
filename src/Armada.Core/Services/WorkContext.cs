namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using Armada.Core.Models;

    /// <summary>
    /// The attribution of the work in progress, carried along the asynchronous flow. Whoever starts work pushes it: the
    /// request pipeline for a caller, and a turn for its employee. Thread safe.
    /// </summary>
    public static class WorkContext
    {
        private static readonly AsyncLocal<WorkAttribution?> _Current = new AsyncLocal<WorkAttribution?>();

        /// <summary>
        /// Attribution of the current flow, or null when nothing pushed one.
        /// </summary>
        public static WorkAttribution? Current
        {
            get { return _Current.Value; }
        }

        /// <summary>
        /// Make an attribution current until the returned scope is disposed. Null hides the outer one, for work that must
        /// not count as its starter's.
        /// </summary>
        /// <param name="attribution">Attribution, or null.</param>
        /// <returns>The scope that restores the previous attribution.</returns>
        public static IDisposable Push(WorkAttribution? attribution)
        {
            WorkAttribution? previous = _Current.Value;
            _Current.Value = attribution;
            return new AmbientScope(() => _Current.Value = previous);
        }
    }
}
