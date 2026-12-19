namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;

    /// <summary>
    /// A span of a lineage together with the scope of its log lines. Dispose it on the flow that entered it.
    /// </summary>
    public sealed class LineageSpan : IDisposable
    {
        /// <summary>
        /// The span, or null when no one listens to traces or the work has no lineage.
        /// </summary>
        public Activity? Activity { get; }

        private readonly IDisposable _Scope;

        internal LineageSpan(IDisposable scope, Activity? activity)
        {
            _Scope = scope;
            Activity = activity;
        }

        /// <summary>
        /// Say how the work ended.
        /// </summary>
        /// <param name="outcome">Code of the outcome.</param>
        /// <param name="failed">Whether the work failed.</param>
        public void End(string outcome, bool failed = false)
        {
            Activity?.SetTag("outcome", outcome);
            if (failed) Activity?.SetStatus(ActivityStatusCode.Error);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Activity?.Dispose();
            _Scope.Dispose();
        }
    }
}
