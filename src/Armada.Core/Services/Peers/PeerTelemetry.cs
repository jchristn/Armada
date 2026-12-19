namespace Armada.Core.Services.Peers
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;

    /// <summary>
    /// <c>armada.a2a.*</c> on the Armada meter for peers and remote employees (AG-4.32). No id becomes a label.
    /// </summary>
    public static class PeerTelemetry
    {
        /// <summary>
        /// A peer credential that matched no active peer.
        /// </summary>
        public const string Unknown = "unknown";

        /// <summary>
        /// A task a peer may send.
        /// </summary>
        public const string Admitted = "admitted";

        /// <summary>
        /// A task outside the peer's scope.
        /// </summary>
        public const string OutOfScope = "out_of_scope";

        /// <summary>
        /// A task over a rate.
        /// </summary>
        public const string RateLimited = "rate_limited";

        /// <summary>Asked of this Armada.</summary>
        public const string Inbound = "inbound";

        /// <summary>Asked by this Armada of another agent.</summary>
        public const string Outbound = "outbound";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _PeerTasks = _Meter.CreateCounter<long>("armada.a2a.peer_tasks.total", null, "Tasks peers asked to send, by outcome");
        private static readonly Counter<long> _AuthFailures = _Meter.CreateCounter<long>("armada.a2a.auth.failures.total", null, "Credentials that were refused, by direction and reason");
        private static readonly Counter<long> _RemoteTasks = _Meter.CreateCounter<long>("armada.a2a.remote_tasks.total", null, "Tasks sent to remote employees, by protocol and outcome");
        private static readonly Histogram<double> _RemoteSeconds = _Meter.CreateHistogram<double>("armada.a2a.remote_task.duration", "s", "How long a task sent to a remote employee took", null, TelemetryBuckets.Work);
        private static readonly Counter<long> _Cards = _Meter.CreateCounter<long>("armada.a2a.cards.fetches.total", null, "Reads of Agent Cards, by direction and what came of them");
        private static readonly Counter<long> _Requests = _Meter.CreateCounter<long>("armada.a2a.requests.total", null, "A2A requests, by direction, binding, method and outcome");
        private static readonly Histogram<double> _RequestSeconds = _Meter.CreateHistogram<double>("armada.a2a.request.duration", "s", "Time an A2A request took, or a stream took to its first event", null, TelemetryBuckets.Call);
        private static readonly Counter<long> _Tasks = _Meter.CreateCounter<long>("armada.a2a.tasks.total", null, "A2A tasks that reached a state, by direction");
        private static readonly string[] _Bindings = { "JSONRPC", "HTTP+JSON", "GRPC", "ArmadaHttp" };
        private static readonly string[] _Methods = { "SendMessage", "SendStreamingMessage", "GetTask", "ListTasks", "CancelTask", "SubscribeToTask", "PushNotificationConfig", "Card", "ExtendedCard", "Directory", "KeySet" };
        private static readonly string[] _States = { "accepted", "submitted", "working", "input_required", "auth_required", "completed", "failed", "canceled", "rejected" };
        private static readonly string[] _CardReasons = { "public", "tenant", "unchanged", "changed", "refused", "failed" };

        /// <summary>
        /// Count a task a peer asked to send.
        /// </summary>
        /// <param name="outcome">Admitted, OutOfScope or RateLimited.</param>
        public static void PeerTask(string outcome)
        {
            string label = outcome == Admitted || outcome == OutOfScope || outcome == RateLimited ? outcome : TelemetryLabel.Other;
            _PeerTasks.Add(1, new TagList { { "outcome", label } });
        }

        /// <summary>
        /// Count a refused peer credential.
        /// </summary>
        public static void AuthFailure()
        {
            _AuthFailures.Add(1, new TagList { { "direction", Inbound }, { "reason", Unknown } });
        }

        /// <summary>
        /// Count a task sent to a remote employee and how long it took.
        /// </summary>
        /// <param name="protocol">A2A or Mcp.</param>
        /// <param name="state">The state it ended in.</param>
        /// <param name="seconds">Seconds it took.</param>
        public static void RemoteTask(string protocol, string state, double seconds)
        {
            TagList tags = new TagList { { "protocol", TelemetryLabel.Known(protocol, "A2A", "ArmadaHttp") }, { "state", TelemetryLabel.Known(state, "Completed", "Failed", "Canceled", "Rejected", "InputRequired", "AuthRequired") } };
            _RemoteTasks.Add(1, tags);
            _RemoteSeconds.Record(seconds, tags);
        }

        /// <summary>
        /// Count a card fetch.
        /// </summary>
        /// <param name="outcome">unchanged, changed, refused or failed.</param>
        public static void CardFetch(string outcome)
        {
            CardRead(Outbound, outcome);
        }

        /// <summary>
        /// Count a read of an Agent Card.
        /// </summary>
        /// <param name="direction"><see cref="Inbound"/> for a card of this Armada, <see cref="Outbound"/> for another agent's.</param>
        /// <param name="reason">public or tenant for who read a card here; unchanged, changed, refused or failed for a read there.</param>
        public static void CardRead(string direction, string reason)
        {
            _Cards.Add(1, new TagList { { "direction", Direction(direction) }, { "reason", TelemetryLabel.Known(reason, _CardReasons) } });
        }

        /// <summary>
        /// Count a request and how long it took.
        /// </summary>
        /// <param name="direction"><see cref="Inbound"/> or <see cref="Outbound"/>.</param>
        /// <param name="binding">Protocol binding.</param>
        /// <param name="method">Method of the protocol.</param>
        /// <param name="outcome">ok, refused or failed.</param>
        /// <param name="seconds">Seconds.</param>
        public static void Request(string direction, string binding, string method, string outcome, double seconds)
        {
            string name = method.Contains("PushNotificationConfig", System.StringComparison.Ordinal) ? "PushNotificationConfig" : method;
            TagList tags = new TagList { { "direction", Direction(direction) }, { "binding", TelemetryLabel.Known(binding, _Bindings) }, { "method", TelemetryLabel.Known(name, _Methods) }, { "outcome", TelemetryLabel.Known(outcome, "ok", "refused", "failed") } };
            _Requests.Add(1, tags);
            _RequestSeconds.Record(seconds, tags);
        }

        /// <summary>
        /// Count a task that reached a state.
        /// </summary>
        /// <param name="direction"><see cref="Inbound"/> for a task sent here, <see cref="Outbound"/> for one sent to a remote employee.</param>
        /// <param name="state">The state, in lower case with underscores.</param>
        public static void Task(string direction, string state)
        {
            _Tasks.Add(1, new TagList { { "direction", Direction(direction) }, { "state", TelemetryLabel.Known(state, _States) } });
        }

        private static string Direction(string direction)
        {
            return TelemetryLabel.Known(direction, Inbound, Outbound);
        }
    }
}
