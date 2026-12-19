namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using Armada.Core.Models;

    /// <summary>
    /// Trace context across A2A (AG-4.32): a request's W3C <c>traceparent</c> becomes the parent of what Armada does for it, and
    /// tasks and push notifications that Armada sends carry its own. Ids go on spans and never on metrics. Thread safe.
    /// </summary>
    public static class A2ATrace
    {
        /// <summary>
        /// Name of the span of an inbound A2A request.
        /// </summary>
        public const string RequestSpan = "armada.a2a.request";

        /// <summary>
        /// Name of the span of a task sent to a remote employee.
        /// </summary>
        public const string RemoteTaskSpan = "armada.a2a.remote_task";

        private const int _MaxRemembered = 10000;
        private static readonly ActivitySource _Source = new ActivitySource(ArmadaMetrics.MeterName);
        private static readonly ConcurrentDictionary<string, string> _Tasks = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private static readonly ConcurrentQueue<string> _Order = new ConcurrentQueue<string>();

        /// <summary>
        /// Start the span of an inbound request. Dispose it when the request was answered.
        /// </summary>
        /// <param name="traceParent">The traceparent header, or null.</param>
        /// <param name="traceState">The tracestate header, or null.</param>
        /// <returns>The span; null when the caller sent no context and no one listens to traces.</returns>
        public static Activity? Accept(string? traceParent, string? traceState)
        {
            bool known = ActivityContext.TryParse(traceParent, traceState, true, out ActivityContext parent);
            Activity? span = _Source.StartActivity(RequestSpan, ActivityKind.Server, parent);
            if (span != null || !known) return span;
            // No one collects traces here, and the caller's is still passed on.
            return new Activity(RequestSpan).SetParentId(parent.TraceId, parent.SpanId, parent.TraceFlags).Start();
        }

        /// <summary>
        /// Start the span of a task sent to a remote employee, under the span that is current.
        /// </summary>
        /// <param name="task">The task.</param>
        /// <returns>The span, or null when no one listens to traces.</returns>
        /// <exception cref="ArgumentNullException">Thrown when task is null.</exception>
        public static Activity? StartRemoteTask(AgentTask task)
        {
            ArgumentNullException.ThrowIfNull(task);
            Activity? span = _Source.StartActivity(RemoteTaskSpan, ActivityKind.Client);
            span?.SetTag("armada.agent_task.id", task.Id);
            span?.SetTag("armada.employee.id", task.EmployeeId);
            span?.SetTag("armada.lineage.id", task.LineageId);
            return span;
        }

        /// <summary>
        /// Run something under the span of a run, for work that a run asked for over MCP.
        /// </summary>
        /// <param name="runId">Turn or mission, or null.</param>
        /// <param name="act">What to run.</param>
        /// <exception cref="ArgumentNullException">Thrown when act is null.</exception>
        public static void Under(string? runId, Action act)
        {
            ArgumentNullException.ThrowIfNull(act);
            Activity? run = HeldSpans.Find(runId);
            Activity? ambient = Activity.Current;
            try
            {
                // The call of the tool has a span of its own under the run, which is the better parent.
                if (run != null && ambient?.TraceId != run.TraceId) Activity.Current = run;
                act();
            }
            finally
            {
                Activity.Current = ambient;
            }
        }

        /// <summary>
        /// Remember the current context for a protocol task, whose push notifications are sent long after its request.
        /// </summary>
        /// <param name="protocolTaskId">The task's id in the protocol.</param>
        /// <exception cref="ArgumentNullException">Thrown when the id is null or empty.</exception>
        public static void Remember(string protocolTaskId)
        {
            if (String.IsNullOrEmpty(protocolTaskId)) throw new ArgumentNullException(nameof(protocolTaskId));
            Activity? current = Activity.Current;
            if (current?.Id == null || current.IdFormat != ActivityIdFormat.W3C || !_Tasks.TryAdd(protocolTaskId, current.Id)) return;
            _Order.Enqueue(protocolTaskId);
            while (_Tasks.Count > _MaxRemembered && _Order.TryDequeue(out string? oldest)) _Tasks.TryRemove(oldest, out string? _);
        }

        /// <summary>
        /// The traceparent to send with a push notification of a task.
        /// </summary>
        /// <param name="protocolTaskId">The task's id in the protocol, or null.</param>
        /// <returns>The header value, or null.</returns>
        public static string? TraceParentOf(string? protocolTaskId)
        {
            if (protocolTaskId != null && _Tasks.TryGetValue(protocolTaskId, out string? remembered)) return remembered;
            Activity? current = Activity.Current;
            return current != null && current.IdFormat == ActivityIdFormat.W3C ? current.Id : null;
        }
    }
}
