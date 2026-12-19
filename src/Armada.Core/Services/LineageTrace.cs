namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One trace per lineage (AG-9.7). The root span is written and closed when the lineage opens, its context is stored on the
    /// lineage, and later spans attach to it, also after a restart, so work that takes days holds no span open. Spans carry ids,
    /// names and codes, and never what was said or a value. Nothing happens while no one listens to traces. Thread safe.
    /// </summary>
    public static class LineageTrace
    {
        #region Public-Members

        /// <summary>
        /// Name of the root span.
        /// </summary>
        public const string RootSpan = "armada.lineage";

        /// <summary>
        /// Span of a call an employee's run makes to a tool.
        /// </summary>
        public const string ToolCallSpan = "armada.tool.call";

        /// <summary>
        /// Span of an answer of the authority check.
        /// </summary>
        public const string AuthoritySpan = "armada.authority.decision";

        /// <summary>
        /// Span of a mission from the start of its admission to its launch.
        /// </summary>
        public const string DispatchSpan = "armada.mission.dispatch";

        /// <summary>
        /// Span of a decision about who runs a mission.
        /// </summary>
        public const string SelectionSpan = "armada.mission.selection";

        /// <summary>
        /// Span of one attempt at a stage, from the launch of its captain to its exit.
        /// </summary>
        public const string StageSpan = "armada.mission.stage";

        /// <summary>
        /// Span of the check of a stage's work.
        /// </summary>
        public const string StageCheckSpan = "armada.stage.check";

        /// <summary>
        /// Span of a consult, from the question to its end.
        /// </summary>
        public const string ConsultSpan = "armada.consult";

        /// <summary>
        /// Span of a message, from sending it to the turn that took it up.
        /// </summary>
        public const string MessageSpan = "armada.message.delivery";

        /// <summary>
        /// Span of an escalation, from the question to its answer.
        /// </summary>
        public const string EscalationSpan = "armada.escalation.wait";

        /// <summary>
        /// Span of bringing a mission's work into its target branch.
        /// </summary>
        public const string LandingSpan = "armada.landing";

        /// <summary>
        /// Span of a delivery to a notification endpoint.
        /// </summary>
        public const string NotificationSpan = "armada.notification.send";

        /// <summary>
        /// Environment variable that gives a process the span it runs under (W3C trace context).
        /// </summary>
        public const string TraceParentVariable = "TRACEPARENT";

        /// <summary>
        /// HTTP header that carries the same.
        /// </summary>
        public const string TraceParentHeader = "traceparent";

        /// <summary>
        /// Whether anything collects the traces of this process.
        /// </summary>
        internal static bool IsListening => _Source.HasListeners();

        #endregion

        #region Private-Members

        private const int _MaxRemembered = 20000;
        private const int _MaxLinks = 32;
        private static readonly ActivitySource _Source = new ActivitySource(ArmadaMetrics.MeterName);
        private static readonly ConcurrentDictionary<string, string> _Roots = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private static readonly ConcurrentQueue<string> _Order = new ConcurrentQueue<string>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write the root span of a lineage that is about to be stored, and put its context on the lineage. A lineage that work of
        /// another one caused stays in the trace of that one. What a schedule or a trigger starts has a trace of its own, with a link
        /// to the cause, because it goes on for as long as the order stands. The task of a peer, or of a caller that sent its trace
        /// context, stays in the caller's trace.
        /// </summary>
        /// <param name="lineage">The lineage.</param>
        /// <param name="cause">The lineage whose work caused it, or null.</param>
        /// <param name="callerTraceParent">Trace context the request came with (W3C traceparent), or null.</param>
        /// <param name="work">Trace contexts of the work it carries on, or null. Work of one trace is joined, of several linked.</param>
        /// <exception cref="ArgumentNullException">Thrown when lineage is null.</exception>
        public static void Open(Lineage lineage, Lineage? cause = null, string? callerTraceParent = null, IReadOnlyCollection<string>? work = null)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            Activity? ambient = Activity.Current;
            if (callerTraceParent == null && ambient != null && ambient.OperationName == A2ATrace.RequestSpan) callerTraceParent = ambient.Id;
            bool recurring = lineage.RootKind == LineageRootKindEnum.Schedule || lineage.RootKind == LineageRootKindEnum.Trigger;
            ActivityContext? caused = Parse(cause?.TraceParent);
            List<ActivityContext> carried = (work ?? Array.Empty<string>()).Select(Parse).OfType<ActivityContext>().DistinctBy(c => c.TraceId).Take(_MaxLinks).ToList();
            ActivityContext parent = caused.HasValue && !recurring ? caused.Value : Parse(callerTraceParent) ?? (carried.Count == 1 ? carried[0] : default);
            List<ActivityLink> links = carried.Where(c => c.TraceId != parent.TraceId).Select(c => new ActivityLink(c)).ToList();
            if (caused.HasValue && recurring) links.Add(new ActivityLink(caused.Value));
            try
            {
                // The request that opens the lineage has a span of its own, which is not the parent.
                Activity.Current = null;
                using Activity? root = _Source.StartActivity(RootSpan, ActivityKind.Internal, parent, null, links);
                root?.SetTag("armada.lineage.id", lineage.Id);
                root?.SetTag("armada.lineage.root", TelemetryLabel.Of<LineageRootKindEnum>(lineage.RootKind));
                root?.SetTag("armada.lineage.root_id", lineage.RootLineageId);
                if (cause != null) root?.SetTag("armada.lineage.caused_by_id", cause.Id);
                if (lineage.RootEmployeeId != null) root?.SetTag("armada.employee.id", lineage.RootEmployeeId);
                // Without a listener here, a caller's trace is still passed on to what this lineage starts.
                lineage.TraceParent = root?.Id ?? (parent == default ? null : Format(parent));
            }
            finally
            {
                Activity.Current = ambient;
            }

            Remember(lineage);
        }

        /// <summary>
        /// Make sure the spans of a lineage find its trace: read it when this process has not seen it, and open one for a lineage that
        /// began while no one listened. Call it before <see cref="Start"/>, <see cref="Enter"/> or <see cref="Record"/>.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task EnsureAsync(DatabaseDriver database, string? lineageId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            if (String.IsNullOrEmpty(lineageId) || _Roots.TryGetValue(lineageId, out string? known) && (known.Length > 0 || !_Source.HasListeners())) return;
            try
            {
                Lineage? lineage = await database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
                if (lineage == null) return;
                if (lineage.TraceParent == null && _Source.HasListeners())
                {
                    Lineage? cause = lineage.CausedByLineageId == null ? null : await database.Lineages.ReadAsync(lineage.CausedByLineageId, token).ConfigureAwait(false);
                    Open(lineage, cause);
                    // Another process may have opened it meanwhile; the first one stored wins.
                    if (lineage.TraceParent != null) lineage.TraceParent = await database.Lineages.SetTraceParentAsync(lineageId, lineage.TraceParent, token).ConfigureAwait(false);
                    _Roots.TryRemove(lineageId, out _);
                }

                Remember(lineage);
            }
            catch (System.Data.Common.DbException)
            {
                // The work matters more than its trace. The next span asks again.
            }
        }

        /// <summary>
        /// Start a span of a lineage. It is a child of the current span when that belongs to the same trace, and of the root span
        /// otherwise. Dispose it on the flow that started it.
        /// </summary>
        /// <param name="name">Name of the span.</param>
        /// <param name="work">What runs.</param>
        /// <param name="kind">Kind of the span.</param>
        /// <param name="startUtc">When it began, or null for now.</param>
        /// <param name="under">The run it belongs to, or null to take the current span.</param>
        /// <returns>The span, or null when the work has no lineage or no one listens.</returns>
        /// <exception cref="ArgumentNullException">Thrown when work is null.</exception>
        public static Activity? Start(string name, RunWork work, ActivityKind kind = ActivityKind.Internal, DateTime? startUtc = null, Activity? under = null)
        {
            ArgumentNullException.ThrowIfNull(work);
            if (!_Source.HasListeners()) return null;
            ActivityContext? root = Parse(TraceParentOf(work.LineageId));
            if (!root.HasValue && !String.IsNullOrEmpty(work.LineageId)) return null;
            Activity? parent = under ?? Activity.Current;
            // Work of no lineage has no trace to join, so it goes under what runs now, or starts a trace of its own.
            ActivityContext context = !root.HasValue ? parent?.Context ?? default : parent != null && parent.TraceId == root.Value.TraceId ? parent.Context : root.Value;
            Activity? span = _Source.StartActivity(name, kind, context, null, null, startUtc.HasValue ? new DateTimeOffset(UtcClock.ToUtc(startUtc.Value)) : default);
            Tag(span, work);
            return span;
        }

        /// <summary>
        /// Start a span of a lineage and name its work for the log lines written meanwhile.
        /// </summary>
        /// <param name="name">Name of the span.</param>
        /// <param name="work">What runs.</param>
        /// <returns>Dispose it when the work is done.</returns>
        /// <exception cref="ArgumentNullException">Thrown when work is null.</exception>
        public static LineageSpan Enter(string name, RunWork work)
        {
            ArgumentNullException.ThrowIfNull(work);
            return new LineageSpan(RunLogScope.Push(work), Start(name, work));
        }

        /// <summary>
        /// Write the span of something that is over, such as a wait. Nothing was held open for it.
        /// </summary>
        /// <param name="name">Name of the span.</param>
        /// <param name="work">What it was about.</param>
        /// <param name="startUtc">When it began.</param>
        /// <param name="endUtc">When it ended.</param>
        /// <param name="outcome">How it ended, a code, or null.</param>
        /// <param name="id">Name of a further tag, or null.</param>
        /// <param name="value">Its value, an id or a code.</param>
        /// <exception cref="ArgumentNullException">Thrown when work is null.</exception>
        public static void Record(string name, RunWork work, DateTime startUtc, DateTime endUtc, string? outcome = null, string? id = null, string? value = null)
        {
            Activity? ambient = Activity.Current;
            Activity? span = Start(name, work, ActivityKind.Internal, startUtc);
            if (span == null) return;
            if (outcome != null) span.SetTag("outcome", outcome);
            if (id != null && value != null) span.SetTag(id, value);
            DateTime start = span.StartTimeUtc;
            DateTime end = UtcClock.ToUtc(endUtc);
            span.SetEndTime(end > start ? end : start.AddTicks(1));
            span.Stop();
            Activity.Current = ambient;
        }

        /// <summary>
        /// The context of a lineage's root span, to pass on to what it starts.
        /// </summary>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <returns>The W3C traceparent, or null.</returns>
        public static string? TraceParentOf(string? lineageId)
        {
            return lineageId != null && _Roots.TryGetValue(lineageId, out string? context) && context.Length > 0 ? context : null;
        }

        /// <summary>
        /// The context to pass on from this flow: the current span, or the trace of the work that runs.
        /// </summary>
        /// <returns>The W3C traceparent, or null.</returns>
        public static string? Current()
        {
            Activity? current = Activity.Current;
            string? root = TraceParentOf(RunLogScope.LineageId);
            if (current?.Id == null || current.IdFormat != ActivityIdFormat.W3C) return root;
            // A span of something else, such as a web request, is not the one to pass on for a lineage.
            return root != null && Parse(root)!.Value.TraceId != current.TraceId ? root : current.Id;
        }

        /// <summary>
        /// Read a W3C traceparent.
        /// </summary>
        /// <param name="traceParent">Value, or null.</param>
        /// <returns>The context, or null when it is none.</returns>
        public static ActivityContext? Parse(string? traceParent)
        {
            return !String.IsNullOrEmpty(traceParent) && ActivityContext.TryParse(traceParent, null, true, out ActivityContext context) ? context : null;
        }

        /// <summary>
        /// A traceparent as it may be stored or passed on.
        /// </summary>
        /// <param name="traceParent">Value from outside, or null.</param>
        /// <returns>The same, or null when it is not a valid W3C traceparent.</returns>
        public static string? Accept(string? traceParent)
        {
            ActivityContext? context = Parse(traceParent);
            return context.HasValue ? Format(context.Value) : null;
        }

        #endregion

        #region Private-Methods

        internal static void Tag(Activity? span, RunWork work)
        {
            if (span == null) return;
            if (!String.IsNullOrEmpty(work.LineageId)) span.SetTag("armada.lineage.id", work.LineageId);
            if (!String.IsNullOrEmpty(work.EmployeeId)) span.SetTag("armada.employee.id", work.EmployeeId);
            if (!String.IsNullOrEmpty(work.MissionId)) span.SetTag("armada.mission.id", work.MissionId);
            if (!String.IsNullOrEmpty(work.TurnId)) span.SetTag("armada.turn.id", work.TurnId);
            if (work.Duty.HasValue) span.SetTag("armada.duty", TelemetryLabel.Name(work.Duty.Value));
        }

        internal static void Remember(Lineage lineage)
        {
            // A lineage without a context is not remembered while someone listens, so that the next span opens one.
            if (lineage.TraceParent == null && _Source.HasListeners()) return;
            string context = lineage.TraceParent ?? String.Empty;
            if (!_Roots.TryAdd(lineage.Id, context))
            {
                if (context.Length > 0) _Roots[lineage.Id] = context;
                return;
            }

            _Order.Enqueue(lineage.Id);
            while (_Order.Count > _MaxRemembered && _Order.TryDequeue(out string? oldest)) _Roots.TryRemove(oldest, out _);
        }

        private static string Format(ActivityContext context)
        {
            return "00-" + context.TraceId.ToHexString() + "-" + context.SpanId.ToHexString() + "-" + ((context.TraceFlags & ActivityTraceFlags.Recorded) != 0 ? "01" : "00");
        }

        #endregion
    }
}
